import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { getMyExam, startAttempt } from '../../api/student.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import { STATUS_COLOR, STATUS_LABEL, formatDateTime } from './examStatus.js';

const MESSAGE = {
  Scheduled: 'This exam has not started yet. You can start it from the opening time.',
  Closed: 'The deadline for this exam has passed, so it can no longer be started.',
  Submitted: 'You have already submitted this exam. An exam can be taken only once.',
};

/** Instructions before the exam (US-03). Figma: S2 Exam instructions. */
export default function ExamInstructions() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [exam, setExam] = useState(null);
  const [error, setError] = useState(null);
  const [starting, setStarting] = useState(false);

  useEffect(() => {
    getMyExam(id).then(setExam).catch((err) => setError(err.message));
  }, [id]);

  const start = async () => {
    setStarting(true);
    setError(null);
    try {
      const attempt = await startAttempt(id);
      navigate(`/student/attempts/${attempt.attemptId}`, { replace: true });
    } catch (err) {
      setError(err.message);
      setStarting(false);
    }
  };

  if (error && !exam) return (<><Link to="/student/exams">Back to my exams</Link><Alert kind="error" title="This exam cannot be opened">{error}</Alert></>);
  if (!exam) return <p className="hint">Loading exam...</p>;

  const canStart = exam.status === 'Open';
  return (
    <>
      <div>
        <Link to="/student/exams">Back to my exams</Link>
        <PageHeader eyebrow="Exam instructions" title={exam.title} subtitle={exam.description || undefined}>
          <Badge color={STATUS_COLOR[exam.status]}>{STATUS_LABEL[exam.status]}</Badge>
        </PageHeader>
      </div>

      {error && <Alert kind="error" title="The exam could not be started">{error}</Alert>}
      {MESSAGE[exam.status] && <Alert kind="warn" title="You cannot start this exam">{MESSAGE[exam.status]}</Alert>}

      <section className="card">
        <div className="grid g2" style={{ marginBottom: 20 }}>
          <div><span className="hint">Duration</span><p><b>{exam.durationMinutes} minutes</b></p></div>
          <div><span className="hint">Questions and marks</span><p><b>{exam.questionCount} questions, {exam.totalMarks} marks</b></p></div>
          <div><span className="hint">Opens</span><p><b>{formatDateTime(exam.startTime)}</b></p></div>
          <div><span className="hint">Deadline</span><p><b>{formatDateTime(exam.deadline)}</b></p></div>
        </div>
        <h2 style={{ fontSize: 16, marginBottom: 8 }}>Before you begin</h2>
        <ul style={{ margin: '0 0 20px 20px', lineHeight: 1.7 }}>
          <li>You can take this exam only once. Starting it begins the countdown.</li>
          <li>Each answer is saved as soon as you select it, and you can change it until time ends.</li>
          <li>The timer keeps running if you close the page or lose your connection.</li>
          <li>Stay on the exam page. Leaving it is recorded for your instructor.</li>
        </ul>
        <div className="row" style={{ justifyContent: 'flex-end' }}>
          <Link className="btn ghost" to="/student/exams">Back</Link>
          {exam.status === 'InProgress' && <Link className="btn primary" to={`/student/attempts/${exam.attemptId}`}>Continue exam</Link>}
          {exam.status !== 'InProgress' && <button className="btn primary" disabled={!canStart || starting} onClick={start}>{starting ? 'Starting...' : 'Start exam'}</button>}
        </div>
      </section>
    </>
  );
}
