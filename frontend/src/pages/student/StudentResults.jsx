import { useEffect, useState } from 'react';
import { listMyResults } from '../../api/student.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import { formatDateTime } from './examStatus.js';

/** My results (US-09). Figma: S6 My results, E2 empty. Only published results of the student's own exams arrive here. */
export default function StudentResults() {
  const [results, setResults] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    listMyResults().then(setResults).catch((err) => setError(err.message));
  }, []);

  return (
    <>
      <PageHeader eyebrow="Student" title="My results" subtitle="Results appear here after your instructor publishes them." />
      {error && <Alert kind="error" title="The results could not be loaded">{error}</Alert>}
      {!results && !error && <p className="hint">Loading results...</p>}
      {results && results.length === 0 && (
        <section className="card"><p className="hint">You have no published results yet.</p></section>
      )}
      {results && results.length > 0 && (
        <section className="card" style={{ overflowX: 'auto' }}>
          <table className="table">
            <thead><tr><th>Exam</th><th>Marks</th><th>Percentage</th><th>Result</th><th>Submitted</th></tr></thead>
            <tbody>
              {results.map((r) => (
                <tr key={r.examId}>
                  <td><b>{r.title}</b></td>
                  <td>{r.obtainedMarks} / {r.totalMarks}</td>
                  <td>{Math.round((r.obtainedMarks / r.totalMarks) * 100)}%</td>
                  <td><Badge color={r.isPassed ? 'green' : 'red'}>{r.isPassed ? 'Passed' : 'Failed'}</Badge> <span className="hint">pass mark {r.passingMark}</span></td>
                  <td>{r.submittedAt ? formatDateTime(r.submittedAt) : ''}{r.submissionType === 'Automatic' && ' (automatic)'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      )}
    </>
  );
}
