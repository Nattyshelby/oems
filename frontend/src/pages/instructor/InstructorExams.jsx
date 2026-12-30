import { useCallback, useEffect, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { deleteExam, listExams } from '../../api/exams.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import { PHASE_COLOR, formatDateTime } from './examFormat.js';

/** My exams list (US-11). Figma: I1 My exams. */
export default function InstructorExams() {
  const location = useLocation();
  const navigate = useNavigate();

  const [flash, setFlash] = useState(location.state?.flash ?? null);
  useEffect(() => {
    if (location.state?.flash) navigate(location.pathname, { replace: true, state: null });
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const [exams, setExams] = useState(null);
  const [filter, setFilter] = useState('');
  const [error, setError] = useState(null);
  const [toDelete, setToDelete] = useState(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setError(null);
    try {
      setExams(await listExams());
    } catch (err) {
      setError(err.message);
    }
  }, []);
  useEffect(() => { load(); }, [load]);

  const confirmDelete = async () => {
    setBusy(true);
    try {
      await deleteExam(toDelete.examId);
      setFlash({ title: 'Exam deleted', message: `"${toDelete.title}" was deleted.` });
      setToDelete(null);
      await load();
    } catch (err) {
      setToDelete(null);
      setError(err.message);
    } finally {
      setBusy(false);
    }
  };

  const shown = (exams ?? []).filter((e) => !filter || e.phase === filter);

  return (
    <>
      <PageHeader eyebrow="Instructor" title="My exams" subtitle="Create exams, set their schedule, assign students and publish them.">
        <Link className="btn primary" to="/instructor/exams/new">New exam</Link>
      </PageHeader>

      {flash && <Alert kind="ok" title={flash.title} onClose={() => setFlash(null)}>{flash.message}</Alert>}
      {error && <Alert kind="error" title="Something went wrong">{error}</Alert>}

      <section className="card">
        <div className="row spread" style={{ marginBottom: 16 }}>
          <h2 style={{ fontSize: 16 }}>{exams ? `${shown.length} exam${shown.length === 1 ? '' : 's'}` : 'Exams'}</h2>
          <select className="input" style={{ width: 180 }} value={filter} onChange={(e) => setFilter(e.target.value)} aria-label="Filter by status">
            <option value="">All statuses</option>
            <option>Draft</option>
            <option>Scheduled</option>
            <option>Open</option>
            <option>Closed</option>
          </select>
        </div>

        {!exams && !error && <p className="hint">Loading exams...</p>}
        {exams && shown.length === 0 && (
          <p className="hint">{exams.length === 0 ? 'You have no exams yet. Choose "New exam" to create one.' : 'No exam has this status.'}</p>
        )}

        {shown.length > 0 && (
          <div style={{ overflowX: 'auto' }}>
            <table className="table">
              <thead>
                <tr><th>Title</th><th>Status</th><th>Opens</th><th>Deadline</th><th>Questions</th><th>Students</th><th aria-label="Actions" /></tr>
              </thead>
              <tbody>
                {shown.map((e) => (
                  <tr key={e.examId}>
                    <td><Link to={`/instructor/exams/${e.examId}`} style={{ fontWeight: 600 }}>{e.title}</Link></td>
                    <td><Badge color={PHASE_COLOR[e.phase]}>{e.phase}</Badge></td>
                    <td>{formatDateTime(e.startTime)}</td>
                    <td>{formatDateTime(e.deadline)}</td>
                    <td>{e.questionCount}</td>
                    <td>{e.assignedCount}</td>
                    <td>
                      <div className="row" style={{ justifyContent: 'flex-end', gap: 8 }}>
                        <Link className="btn ghost" to={`/instructor/exams/${e.examId}`}>{e.hasAttempts ? 'View' : 'Open'}</Link>
                        {!e.hasAttempts && <button className="btn ghost" onClick={() => setToDelete(e)}>Delete</button>}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {toDelete && (
        <ConfirmDialog title="Delete this exam?" confirmLabel="Delete exam" busy={busy} onConfirm={confirmDelete} onCancel={() => setToDelete(null)}>
          "{toDelete.title}" and its questions will be removed permanently.
        </ConfirmDialog>
      )}
    </>
  );
}
