import { useEffect, useState } from 'react';
import { getExamReport } from '../../api/monitoring.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import ExamPicker from './ExamPicker.jsx';
import { formatDateTime } from './examFormat.js';

// A cell that starts with = + - @ could be run as a formula when the CSV is opened in Excel: prefix it with '.
const csvCell = (v) => {
  let s = String(v ?? '');
  if (/^[=+\-@]/.test(s)) s = `'${s}`;
  return `"${s.replace(/"/g, '""')}"`;
};

function downloadCsv(report) {
  const head = ['Student ID', 'Name', 'Obtained marks', 'Total marks', 'Percentage', 'Result', 'Submitted at', 'Submission'];
  const lines = report.rows.map((r) => [
    r.userCode, r.fullName, r.obtainedMarks, r.totalMarks, r.percentage, r.isPassed ? 'Passed' : 'Failed',
    r.submittedAt ? new Date(r.submittedAt).toISOString() : '', r.submissionType ?? '',
  ]);
  const text = [head, ...lines].map((row) => row.map(csvCell).join(',')).join('\r\n');
  const blob = new Blob([`\uFEFF${text}`], { type: 'text/csv;charset=utf-8' }); // BOM so Excel reads UTF-8 names correctly
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `${report.title.replace(/[^A-Za-z0-9 _-]/g, '').trim() || 'exam'} results.csv`;
  a.click();
  URL.revokeObjectURL(url);
}

/** Results and report (US-15). Figma: I5 Results and report, I6 Results empty. */
export default function ResultsReports() {
  const [examId, setExamId] = useState('');
  const [report, setReport] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (!examId) return;
    setReport(null);
    setError(null);
    getExamReport(examId).then(setReport).catch((err) => setError(err.message));
  }, [examId]);

  const s = report?.summary;
  return (
    <>
      <PageHeader eyebrow="Instructor" title="Results and reports" subtitle="Scores, pass rate and a report you can download or print." />
      <div className="row no-print" style={{ alignItems: 'flex-end' }}>
        <ExamPicker value={examId} onChange={setExamId} />
        {report?.hasResults && (
          <>
            <button className="btn ghost" onClick={() => downloadCsv(report)}>Download CSV</button>
            <button className="btn ghost" onClick={() => window.print()}>Print report</button>
          </>
        )}
      </div>

      {error && <Alert kind="error" title="The report could not be loaded">{error}</Alert>}
      {!report && !error && examId && <p className="hint">Loading report...</p>}

      {report && !report.hasResults && (
        <section className="card"><p className="hint">{report.message}</p></section>
      )}

      {report?.hasResults && (
        <>
          <div>
            <h2 style={{ fontSize: 18 }}>{report.title}</h2>
            <p className="hint">Generated {formatDateTime(report.generatedAt)}. Passing mark {report.passingMark}. Results are {report.isResultsPublished ? 'visible' : 'not yet visible'} to students.</p>
          </div>
          <div className="grid g4">
            <div className="stat"><b>{s.submittedCount} / {s.assignedCount}</b><span>Submitted</span></div>
            <div className="stat"><b>{s.averageMarks} / {s.totalMarks}</b><span>Average marks</span></div>
            <div className="stat"><b>{s.highestMarks} and {s.lowestMarks}</b><span>Highest and lowest</span></div>
            <div className="stat"><b>{s.passRate}%</b><span>Pass rate ({s.passedCount} passed, {s.failedCount} failed)</span></div>
          </div>
          {s.notSubmittedCount > 0 && <Alert kind="info" title={`${s.notSubmittedCount} student${s.notSubmittedCount === 1 ? ' has' : 's have'} not submitted`}>They are not included in the statistics.</Alert>}

          <section className="card" style={{ overflowX: 'auto' }}>
            <table className="table">
              <thead><tr><th>ID</th><th>Student</th><th>Marks</th><th>Percentage</th><th>Result</th><th>Submitted</th></tr></thead>
              <tbody>
                {report.rows.map((r) => (
                  <tr key={r.userId}>
                    <td>{r.userCode}</td>
                    <td><b>{r.fullName}</b></td>
                    <td>{r.obtainedMarks} / {r.totalMarks}</td>
                    <td>{r.percentage}%</td>
                    <td><Badge color={r.isPassed ? 'green' : 'red'}>{r.isPassed ? 'Passed' : 'Failed'}</Badge></td>
                    <td>{r.submittedAt ? formatDateTime(r.submittedAt) : ''}{r.submissionType === 'Automatic' && ' (automatic)'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        </>
      )}
    </>
  );
}
