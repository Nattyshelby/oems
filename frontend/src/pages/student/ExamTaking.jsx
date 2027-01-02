import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom';
import { sendAttemptEvent } from '../../api/monitoring.js';
import { autoSubmitAttempt, getAttempt, saveAnswer, submitAttempt } from '../../api/student.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import { formatRemaining } from './examStatus.js';

/**
 * Taking the exam: questions, automatic answer saving (US-04) and the countdown (US-05).
 * Figma: S3 Taking the exam.
 *
 * Submitting (US-07, S4) and the automatic submission at zero (US-08) are at the bottom of this file.
 */
export default function ExamTaking() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [attempt, setAttempt] = useState(null);
  const [error, setError] = useState(null);
  const [selected, setSelected] = useState({});   // questionId -> optionId
  const [saveState, setSaveState] = useState({}); // questionId -> 'saving' | 'saved' | 'error'
  const [remaining, setRemaining] = useState(null);
  const [timeUp, setTimeUp] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState(null);
  const offset = useRef(0); // server clock minus browser clock, in ms

  useEffect(() => {
    getAttempt(id).then((a) => {
      offset.current = new Date(a.serverTime).getTime() - Date.now();
      setAttempt(a);
      setSelected(Object.fromEntries(a.answers.map((x) => [x.questionId, x.selectedOptionId])));
      setSaveState(Object.fromEntries(a.answers.map((x) => [x.questionId, 'saved'])));
    }).catch((err) => setError(err.message));
  }, [id]);

  // Called when the countdown reaches zero: lock the answers. The automatic submission starts below.
  const onTimeUp = useCallback(() => setTimeUp(true), []);

  // US-08: when time is over, ask the server to submit. It waits a moment for answers that are still being saved.
  // If this fails (for example the connection is lost), the server submits the attempt by itself shortly afterwards.
  useEffect(() => {
    if (!timeUp) return undefined;
    let cancelled = false;
    (async () => {
      for (let i = 0; i < 4 && !cancelled; i += 1) {
        await new Promise((r) => setTimeout(r, i === 0 ? 1500 : 2000));
        try {
          await autoSubmitAttempt(id);
          if (!cancelled) navigate(`/student/attempts/${id}/submitted`, { replace: true });
          return;
        } catch (err) {
          if (i === 3 && !cancelled) setSubmitError('Your exam could not be submitted from this page. Your saved answers are kept and the system will submit them automatically.');
        }
      }
    })();
    return () => { cancelled = true; };
  }, [timeUp, id, navigate]);

  // US-07: manual submission after the student confirms.
  const confirmSubmit = async () => {
    setSubmitting(true);
    setSubmitError(null);
    try {
      await submitAttempt(id);
      navigate(`/student/attempts/${id}/submitted`, { replace: true });
    } catch (err) {
      setConfirming(false);
      setSubmitError(err.message);
      setSubmitting(false);
    }
  };

  // The countdown is based on the server's end time, corrected for the browser's clock.
  useEffect(() => {
    if (!attempt || attempt.isSubmitted) return undefined;
    const endsAt = new Date(attempt.endsAt).getTime();
    const tick = () => {
      const left = (endsAt - (Date.now() + offset.current)) / 1000;
      setRemaining(Math.max(0, left));
      if (left <= 0) { clearInterval(timer); onTimeUp(); }
    };
    const timer = setInterval(tick, 1000);
    tick();
    return () => clearInterval(timer);
  }, [attempt, onTimeUp]);

  const locked = timeUp || Boolean(attempt?.isSubmitted);

  // US-06: tell the server when the student leaves or returns to this page. Nothing changes on screen and the
  // timer keeps running, because it is based on the server's end time. A failed call is ignored on purpose.
  const away = useRef(false);
  useEffect(() => {
    if (!attempt || attempt.isSubmitted || locked) return undefined;
    const lost = () => {
      if (away.current) return;
      away.current = true;
      sendAttemptEvent(id, 'FocusLost').catch(() => {});
    };
    const regained = () => {
      if (!away.current) return;
      away.current = false;
      sendAttemptEvent(id, 'FocusRegained').catch(() => {});
    };
    const onVisibility = () => (document.hidden ? lost() : regained());
    window.addEventListener('blur', lost);
    window.addEventListener('focus', regained);
    document.addEventListener('visibilitychange', onVisibility);
    return () => {
      window.removeEventListener('blur', lost);
      window.removeEventListener('focus', regained);
      document.removeEventListener('visibilitychange', onVisibility);
    };
  }, [attempt, locked, id]);

  const choose = async (questionId, optionId) => {
    if (locked) return;
    setSelected((s) => ({ ...s, [questionId]: optionId }));
    setSaveState((s) => ({ ...s, [questionId]: 'saving' }));
    try {
      await saveAnswer(id, questionId, optionId);
      setSaveState((s) => ({ ...s, [questionId]: 'saved' }));
    } catch (err) {
      setSaveState((s) => ({ ...s, [questionId]: 'error' }));
      if (err.status === 409) setTimeUp(true); // time is over or already submitted
    }
  };

  if (error) return (<><Link to="/student/exams">Back to my exams</Link><Alert kind="error" title="The exam could not be opened">{error}</Alert></>);
  if (!attempt) return <p className="hint">Loading exam...</p>;
  if (attempt.isSubmitted) return <Navigate to={`/student/attempts/${id}/submitted`} replace />;

  const answered = attempt.questions.filter((q) => selected[q.questionId]).length;
  const failed = Object.values(saveState).filter((s) => s === 'error').length;
  const low = remaining !== null && remaining <= 300;

  return (
    <>
      <div className="row spread" style={{ position: 'sticky', top: 0, zIndex: 5, background: 'var(--bg, #fff)', padding: '8px 0' }}>
        <div>
          <span className="eyebrow">Exam in progress</span>
          <h1 className="title" style={{ fontSize: 22 }}>{attempt.title}</h1>
        </div>
        <div className="row" style={{ gap: 12 }}>
          <Badge color="grey">{answered} of {attempt.questions.length} answered</Badge>
          <span role="timer" aria-live="off" style={{ fontSize: 24, fontWeight: 700, fontVariantNumeric: 'tabular-nums', color: low ? 'var(--red, #B3261E)' : 'inherit' }}>
            {remaining === null ? '--:--' : formatRemaining(remaining)}
          </span>
        </div>
      </div>

      {timeUp && <Alert kind="warn" title="Time is over">Answers can no longer be changed.</Alert>}
      {submitError && <Alert kind="error" title="Submission problem">{submitError}</Alert>}
      {failed > 0 && !timeUp && <Alert kind="error" title="Some answers are not saved">Check your connection, then select those answers again.</Alert>}

      {attempt.questions.map((q, i) => (
        <section className="card" key={q.questionId}>
          <div className="row spread" style={{ alignItems: 'flex-start' }}>
            <b>Question {i + 1}</b>
            <span className="hint" aria-live="polite">
              {saveState[q.questionId] === 'saving' && 'Saving...'}
              {saveState[q.questionId] === 'saved' && 'Saved'}
              {saveState[q.questionId] === 'error' && <span className="errtxt">Not saved. Select again to retry.</span>}
            </span>
          </div>
          <p style={{ margin: '8px 0 12px' }}>{q.questionText} <span className="hint">({q.marks} mark{q.marks === 1 ? '' : 's'})</span></p>
          <div className="col" style={{ gap: 8 }} role="radiogroup" aria-label={`Question ${i + 1}`}>
            {q.options.map((o) => (
              <label key={o.optionId} className="toggle" style={{ cursor: locked ? 'default' : 'pointer' }}>
                <input type="radio" className="chk" name={`q${q.questionId}`} checked={selected[q.questionId] === o.optionId}
                       disabled={locked} onChange={() => choose(q.questionId, o.optionId)} />
                <span>{o.optionText}</span>
              </label>
            ))}
          </div>
        </section>
      ))}

      <div className="row" style={{ justifyContent: 'flex-end' }}>
        <button className="btn primary" disabled={locked} onClick={() => setConfirming(true)}>Submit exam</button>
      </div>

      {confirming && (
        <ConfirmDialog title="Submit your exam?" confirmLabel="Submit exam" busy={submitting} onConfirm={confirmSubmit} onCancel={() => setConfirming(false)}>
          {answered < attempt.questions.length
            ? `You have answered ${answered} of ${attempt.questions.length} questions. Unanswered questions earn no marks. `
            : 'You have answered every question. '}
          After you submit, you cannot change your answers.
        </ConfirmDialog>
      )}
    </>
  );
}
