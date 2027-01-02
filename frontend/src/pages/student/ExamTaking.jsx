import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom';
import { api } from '../../api/client.js';
import { sendAttemptEvent } from '../../api/monitoring.js';
import { autoSubmitAttempt, getAttempt, saveAnswer, submitAttempt } from '../../api/student.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import Alert from '../../components/Alert.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import Icon from '../../components/Icon.jsx';
import { formatRemaining } from './examStatus.js';
import '../../styles/exam.css';

const timeOfDay = (d) => d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit', hour12: false });

// Flags are a private reminder for the student ("come back to this one"). They are kept in this browser only.
const flagKey = (attemptId) => `oems.flags.${attemptId}`;
function loadFlags(attemptId) {
  try { return new Set(JSON.parse(localStorage.getItem(flagKey(attemptId)) ?? '[]')); } catch { return new Set(); }
}
function storeFlags(attemptId, flags) {
  try { localStorage.setItem(flagKey(attemptId), JSON.stringify([...flags])); } catch { /* storage may be unavailable */ }
}

/**
 * Taking the exam (US-03 to US-05, US-06, US-07, US-08). Figma: S3 Taking the exam (S3m on small screens).
 * One question at a time, a question navigator with "flag for review", automatic saving and the countdown.
 */
export default function ExamTaking() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { user } = useAuth();
  const [userCode, setUserCode] = useState('');
  const [attempt, setAttempt] = useState(null);
  const [error, setError] = useState(null);
  const [current, setCurrent] = useState(0);
  const [selected, setSelected] = useState({});   // questionId -> optionId
  const [saveState, setSaveState] = useState({}); // questionId -> 'saving' | 'saved' | 'error'
  const [lastSaved, setLastSaved] = useState(null);
  const [flags, setFlags] = useState(() => loadFlags(id)); // Set of questionIds
  const [remaining, setRemaining] = useState(null);
  const [timeUp, setTimeUp] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState(null);
  const [leftNotice, setLeftNotice] = useState(null); // time the student left the page, shown after returning
  const offset = useRef(0); // server clock minus browser clock, in ms

  useEffect(() => {
    getAttempt(id).then((a) => {
      offset.current = new Date(a.serverTime).getTime() - Date.now();
      setAttempt(a);
      setSelected(Object.fromEntries(a.answers.map((x) => [x.questionId, x.selectedOptionId])));
      setSaveState(Object.fromEntries(a.answers.map((x) => [x.questionId, 'saved'])));
      if (a.answers.length) setLastSaved(new Date(Math.max(...a.answers.map((x) => new Date(x.savedAt).getTime()))));
    }).catch((err) => setError(err.message));
    api('/api/auth/me').then((me) => setUserCode(me.userCode ?? '')).catch(() => {});
  }, [id]);

  useEffect(() => { setFlags(loadFlags(id)); }, [id]);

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

  // US-06: tell the server when the student leaves or returns to this page. The timer keeps running, because it is
  // based on the server's end time. A failed call is ignored on purpose. After returning, the student is told it was recorded.
  const away = useRef(null); // Date the student left, or null
  useEffect(() => {
    if (!attempt || attempt.isSubmitted || locked) return undefined;
    const lost = () => {
      if (away.current) return;
      away.current = new Date();
      sendAttemptEvent(id, 'FocusLost').catch(() => {});
    };
    const regained = () => {
      if (!away.current) return;
      setLeftNotice(timeOfDay(away.current));
      away.current = null;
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
      setLastSaved(new Date());
    } catch (err) {
      setSaveState((s) => ({ ...s, [questionId]: 'error' }));
      if (err.status === 409) setTimeUp(true); // time is over or already submitted
    }
  };

  const toggleFlag = (questionId) => {
    setFlags((prev) => {
      const next = new Set(prev);
      if (next.has(questionId)) next.delete(questionId); else next.add(questionId);
      storeFlags(id, next);
      return next;
    });
  };

  if (error) return (<div className="exam-body"><div><Link to="/student/exams">Back to my exams</Link><Alert kind="error" title="The exam could not be opened">{error}</Alert></div></div>);
  if (!attempt) return <div className="exam-body"><p className="hint">Loading exam...</p></div>;
  if (attempt.isSubmitted) return <Navigate to={`/student/attempts/${id}/submitted`} replace />;

  const questions = attempt.questions;
  const total = questions.length;
  const q = questions[Math.min(current, total - 1)];
  const answered = questions.filter((x) => selected[x.questionId]).length;
  const flaggedIdx = questions.map((x, i) => (flags.has(x.questionId) ? i : -1)).filter((i) => i >= 0);
  const states = Object.values(saveState);
  const saving = states.includes('saving');
  const failed = states.includes('error');
  const low = remaining !== null && remaining <= 300;

  const goToNextFlagged = () => {
    const next = flaggedIdx.find((i) => i > current) ?? flaggedIdx[0];
    if (next !== undefined) setCurrent(next);
  };

  return (
    <div className="exam-page">
      <header className="exam-top">
        <div>
          <h1>{attempt.title}</h1>
          <div className="who">{user?.fullName}{userCode && ` · ${userCode}`}</div>
        </div>
        <div className="exam-top-right">
          <span className={`save-state${failed ? ' err' : saving ? ' busy' : ''}`} aria-live="polite">
            {failed ? <><Icon name="alert" /> Some answers are not saved</>
              : saving ? 'Saving...'
              : lastSaved ? <><Icon name="check" /> All answers saved · {timeOfDay(lastSaved)}</>
              : 'Answers are saved automatically'}
          </span>
          <span className={`timer${low ? ' low' : ''}`} role="timer" aria-live="off">
            <Icon name="clock" />{remaining === null ? '--:--' : formatRemaining(remaining)}
          </span>
        </div>
      </header>

      <div className="exam-body">
        <div className="exam-main">
          <div className="exam-notes">
            {leftNotice && !locked && (
              <Alert kind="info" title={`You left the exam page at ${leftNotice}`}>
                This was recorded and will be visible to your instructor. Your timer kept running and your answers are safe.{' '}
                <button type="button" className="link-btn" onClick={() => setLeftNotice(null)}>Dismiss</button>
              </Alert>
            )}
            {timeUp && <Alert kind="warn" title="Time is over">Answers can no longer be changed. Your exam is being submitted.</Alert>}
            {submitError && <Alert kind="error" title="Submission problem">{submitError}</Alert>}
            {failed && !timeUp && <Alert kind="error" title="Some answers are not saved">Check your connection, then select those answers again.</Alert>}
          </div>

          <section className="q-card" aria-labelledby="q-title">
            <div className="q-head">
              <span className="q-count" id="q-title">Question {current + 1} of {total}</span>
              <div className="q-meta">
                <button type="button" className="flag-btn" aria-pressed={flags.has(q.questionId)} onClick={() => toggleFlag(q.questionId)}>
                  <Icon name="flag" />{flags.has(q.questionId) ? 'Flagged for review' : 'Flag question'}
                </button>
                <span className="pill">{q.marks} mark{q.marks === 1 ? '' : 's'} · {q.questionType === 'MCQ' ? 'Multiple choice' : 'True / false'}</span>
              </div>
            </div>

            <h2 className="q-text">{q.questionText}</h2>

            <div className="opts" role="radiogroup" aria-labelledby="q-title">
              {q.options.map((o, i) => {
                const on = selected[q.questionId] === o.optionId;
                return (
                  <label key={o.optionId} className={`opt${on ? ' on' : ''}${locked ? ' lock' : ''}`}>
                    <input type="radio" className="opt-input" name={`q${q.questionId}`} checked={on} disabled={locked}
                           onChange={() => choose(q.questionId, o.optionId)} />
                    <span className="opt-radio" aria-hidden="true" />
                    <span className="opt-letter" aria-hidden="true">{String.fromCharCode(65 + i)}</span>
                    <span>{o.optionText}</span>
                  </label>
                );
              })}
            </div>
            {saveState[q.questionId] === 'error' && <p className="errtxt" role="alert" style={{ marginTop: 12 }}>Not saved. Select the answer again to retry.</p>}

            <div className="q-nav">
              <button type="button" className="btn ghost" disabled={current === 0} onClick={() => setCurrent(current - 1)}>Previous</button>
              <button type="button" className="btn primary" disabled={current >= total - 1} onClick={() => setCurrent(current + 1)}>Next question</button>
            </div>
          </section>
        </div>

        <aside className="exam-aside">
          <div className="nav-panel">
            <h2>Questions</h2>
            <div className="qgrid">
              {questions.map((x, i) => {
                const done = Boolean(selected[x.questionId]);
                const flagged = flags.has(x.questionId);
                return (
                  <button key={x.questionId} type="button" onClick={() => setCurrent(i)}
                          className={`qbtn${done ? ' done' : ''}${i === current ? ' cur' : ''}`}
                          aria-current={i === current ? 'true' : undefined}
                          aria-label={`Question ${i + 1}, ${done ? 'answered' : 'not answered'}${flagged ? ', flagged for review' : ''}`}>
                    {i + 1}
                    {flagged && <span className="fl" aria-hidden="true"><Icon name="flag" /></span>}
                  </button>
                );
              })}
            </div>
            <p className="legend">
              Green: answered · Gold outline: current · White: not answered · <span className="fl-key" aria-hidden="true" />Red flag: marked for review
            </p>
            <p className="nav-count">{answered} of {total} answered</p>
            {flaggedIdx.length > 0 && (
              <p className="nav-flagged">{flaggedIdx.length} flagged for review · <button type="button" onClick={goToNextFlagged}>Go to next flagged</button></p>
            )}
          </div>
          <button type="button" className="submit-big" disabled={locked} onClick={() => setConfirming(true)}>Submit exam</button>
        </aside>
      </div>

      {confirming && (
        <ConfirmDialog title="Submit your exam?" confirmLabel="Submit exam" busy={submitting} onConfirm={confirmSubmit} onCancel={() => setConfirming(false)}>
          {answered < total ? `You have answered ${answered} of ${total} questions. Unanswered questions earn no marks. ` : 'You have answered every question. '}
          {flaggedIdx.length > 0 && `${flaggedIdx.length} question${flaggedIdx.length === 1 ? ' is' : 's are'} still flagged for review. `}
          After you submit, you cannot change your answers.
        </ConfirmDialog>
      )}
    </div>
  );
}
