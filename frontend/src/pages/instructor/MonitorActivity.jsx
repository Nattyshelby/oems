import { useCallback, useEffect, useState } from 'react';
import { getExamActivity } from '../../api/monitoring.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import ExamPicker from './ExamPicker.jsx';
import { formatDateTime } from './examFormat.js';

const STATUS = { NotStarted: ['grey', 'Not started'], InProgress: ['gold', 'In progress'], Submitted: ['green', 'Submitted'] };
const EVENT = { ExamStarted: 'Started the exam', ExamSubmitted: 'Submitted the exam', FocusLost: 'Left the exam page', FocusRegained: 'Returned to the exam page' };
const REFRESH_MS = 15000;

/** Monitor activity (US-14, US-06). Figma: I4 Monitor activity. Refreshes itself every 15 seconds. */
export default function MonitorActivity() {
  const [examId, setExamId] = useState('');
  const [data, setData] = useState(null);
  const [error, setError] = useState(null);
  const [updated, setUpdated] = useState(null);

  const load = useCallback(async () => {
    if (!examId) return;
    try {
      setData(await getExamActivity(examId));
      setError(null);
      setUpdated(new Date());
    } catch (err) {
      setError(err.message);
    }
  }, [examId]);

  useEffect(() => {
    setData(null);
    load();
    const timer = setInterval(load, REFRESH_MS);
    return () => clearInterval(timer);
  }, [load]);

  const counts = data && {
    started: data.students.filter((s) => s.status !== 'NotStarted').length,
    inProgress: data.students.filter((s) => s.status === 'InProgress').length,
    submitted: data.students.filter((s) => s.status === 'Submitted').length,
    focus: data.students.reduce((n, s) => n + s.focusLostCount, 0),
  };

  return (
    <>
      <PageHeader eyebrow="Instructor" title="Monitor activity" subtitle="See who has started, who has submitted and how often students left the exam page." />
      <div className="row" style={{ alignItems: 'flex-end' }}>
        <ExamPicker value={examId} onChange={setExamId} />
        <button className="btn ghost" onClick={load} disabled={!examId}>Refresh</button>
        {updated && <span className="hint">Updated {updated.toLocaleTimeString()}</span>}
      </div>

      {error && <Alert kind="error" title="The activity could not be loaded">{error}</Alert>}

      {data && (
        <>
          <div className="grid g4">
            <div className="stat"><b>{data.students.length}</b><span>Assigned students</span></div>
            <div className="stat"><b>{counts.inProgress}</b><span>In progress now</span></div>
            <div className="stat"><b>{counts.submitted}</b><span>Submitted</span></div>
            <div className="stat"><b>{counts.focus}</b><span>Times students left the page</span></div>
          </div>

          <section className="card" style={{ overflowX: 'auto' }}>
            <h2 style={{ fontSize: 16, marginBottom: 12 }}>Students</h2>
            {data.students.length === 0 ? <p className="hint">No students are assigned to this exam.</p> : (
              <table className="table">
                <thead><tr><th>Student</th><th>ID</th><th>Status</th><th>Answered</th><th>Left the page</th><th>Started</th><th>Submitted</th></tr></thead>
                <tbody>
                  {data.students.map((s) => (
                    <tr key={s.userId}>
                      <td><b>{s.fullName}</b></td>
                      <td>{s.userCode}</td>
                      <td><Badge color={STATUS[s.status][0]}>{STATUS[s.status][1]}</Badge></td>
                      <td>{s.status === 'NotStarted' ? '' : `${s.answeredCount} of ${data.questionCount}`}</td>
                      <td>{s.status === 'NotStarted' ? '' : <Badge color={s.focusLostCount > 0 ? 'red' : 'grey'}>{s.focusLostCount}</Badge>}</td>
                      <td>{s.startedAt ? formatDateTime(s.startedAt) : ''}</td>
                      <td>{s.submittedAt ? `${formatDateTime(s.submittedAt)}${s.submissionType === 'Automatic' ? ' (automatic)' : ''}` : ''}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>

          <section className="card" style={{ overflowX: 'auto' }}>
            <h2 style={{ fontSize: 16, marginBottom: 12 }}>Latest events</h2>
            {data.events.length === 0 ? <p className="hint">No activity has been recorded for this exam yet.</p> : (
              <table className="table">
                <thead><tr><th>Time</th><th>Student</th><th>Event</th></tr></thead>
                <tbody>
                  {data.events.map((e, i) => (
                    <tr key={`${e.occurredAt}-${i}`}>
                      <td>{new Date(e.occurredAt).toLocaleString()}</td>
                      <td>{e.studentName}</td>
                      <td>{EVENT[e.activityType] ?? e.activityType}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>
        </>
      )}
    </>
  );
}
