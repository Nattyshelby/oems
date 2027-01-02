import { useEffect, useState } from 'react';
import { listExams } from '../../api/exams.js';

/** Dropdown of the instructor's published exams. Calls onChange(examId) with the first exam once loaded. */
export default function ExamPicker({ value, onChange, label = 'Exam' }) {
  const [exams, setExams] = useState(null);
  const [error, setError] = useState(null);

  useEffect(() => {
    listExams()
      .then((all) => {
        const published = all.filter((e) => e.status === 'Published');
        setExams(published);
        if (!value && published.length) onChange(String(published[0].examId));
      })
      .catch((err) => setError(err.message));
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  if (error) return <span className="errtxt">{error}</span>;
  if (!exams) return <span className="hint">Loading exams...</span>;
  if (exams.length === 0) return <span className="hint">You have no published exams yet.</span>;
  return (
    <div className="field" style={{ minWidth: 280 }}>
      <label htmlFor="exam-picker">{label}</label>
      <select id="exam-picker" className="input" value={value} onChange={(e) => onChange(e.target.value)}>
        {exams.map((e) => <option key={e.examId} value={e.examId}>{e.title}</option>)}
      </select>
    </div>
  );
}
