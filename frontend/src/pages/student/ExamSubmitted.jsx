import { useEffect, useState } from 'react';
import { Link, Navigate, useParams } from 'react-router-dom';
import { getSubmission } from '../../api/student.js';
import Alert from '../../components/Alert.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import { formatDateTime } from './examStatus.js';

/** After submission (US-07, US-08). Figma: S5 Submitted, with the automatic variant. No score is shown here. */
export default function ExamSubmitted() {
  const { id } = useParams();
  const [info, setInfo] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    getSubmission(id).then(setInfo).catch((err) => setError(err.message));
  }, [id]);

  if (error) return (<><Link to="/student/exams">Back to my exams</Link><Alert kind="error" title="This page could not be loaded">{error}</Alert></>);
  if (!info) return <p className="hint">Loading...</p>;
  if (!info.isSubmitted) return <Navigate to={`/student/attempts/${id}`} replace />;

  const automatic = info.submissionType === 'Automatic';
  return (
    <>
      <PageHeader eyebrow="Exam" title={info.title} />
      {automatic
        ? <Alert kind="warn" title="Your exam was submitted automatically">The time ran out, so your saved answers were submitted for you. You cannot change them.</Alert>
        : <Alert kind="ok" title="Your exam was submitted">Your answers have been recorded. You cannot change them.</Alert>}
      <section className="card">
        <div className="grid g2" style={{ marginBottom: 16 }}>
          <div><span className="hint">Submitted at</span><p><b>{formatDateTime(info.submittedAt)}</b></p></div>
          <div><span className="hint">Questions answered</span><p><b>{info.answeredCount} of {info.questionCount}</b></p></div>
        </div>
        <p className="sub">Your result appears under My results after your instructor publishes it.</p>
        <div className="row" style={{ justifyContent: 'flex-end', marginTop: 16 }}>
          <Link className="btn ghost" to="/student/exams">Back to my exams</Link>
          <Link className="btn primary" to="/student/results">My results</Link>
        </div>
      </section>
    </>
  );
}
