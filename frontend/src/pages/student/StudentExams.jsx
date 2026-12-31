import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { listMyExams } from '../../api/student.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import { STATUS_COLOR, STATUS_LABEL, formatDateTime } from './examStatus.js';

const ACTION = { Open: 'Start', InProgress: 'Continue', Scheduled: 'View', Submitted: 'View', Closed: 'View' };

/** My exams (US-02). Figma: S1 My exams, E2 empty dashboard. */
export default function StudentExams() {
  const [exams, setExams] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    listMyExams().then(setExams).catch((err) => setError(err.message));
  }, []);

  return (
    <>
      <PageHeader eyebrow="Student" title="My exams" subtitle="Exams your instructors have assigned to you." />
      {error && <Alert kind="error" title="The exams could not be loaded">{error}</Alert>}
      {!exams && !error && <p className="hint">Loading exams...</p>}

      {exams && exams.length === 0 && (
        <section className="card"><p className="hint">No exams have been assigned to you yet. They will appear here when an instructor assigns one.</p></section>
      )}

      {exams && exams.length > 0 && (
        <div className="grid g2">
          {exams.map((e) => (
            <section className="card" key={e.examId}>
              <div className="row spread" style={{ alignItems: 'flex-start' }}>
                <h2 style={{ fontSize: 17 }}>{e.title}</h2>
                <Badge color={STATUS_COLOR[e.status]}>{STATUS_LABEL[e.status]}</Badge>
              </div>
              <p className="sub" style={{ margin: '8px 0 4px' }}>
                {e.status === 'Scheduled' ? `Opens ${formatDateTime(e.startTime)}` : `Deadline ${formatDateTime(e.deadline)}`}
              </p>
              <p className="sub">{e.durationMinutes} minutes, {e.questionCount} questions, {e.totalMarks} marks</p>
              <div className="row" style={{ marginTop: 16 }}>
                <Link className={`btn ${e.status === 'Open' || e.status === 'InProgress' ? 'primary' : 'ghost'}`} to={`/student/exams/${e.examId}`}>
                  {ACTION[e.status]}
                </Link>
                {e.status === 'Scheduled' && <span className="hint">Not open yet</span>}
                {e.status === 'Closed' && <span className="hint">The deadline has passed</span>}
              </div>
            </section>
          ))}
        </div>
      )}
    </>
  );
}
