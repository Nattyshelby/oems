import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getExam } from '../../api/exams.js';
import { addQuestion, deleteQuestion, listQuestions, reorderQuestions, updateQuestion } from '../../api/questions.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import QuestionEditor, { emptyQuestion, fromQuestion } from './QuestionEditor.jsx';

/** Questions of one exam: add, edit, delete, reorder (US-12). Figma: I3 Questions. */
export default function ExamQuestions() {
  const { id } = useParams();
  const [exam, setExam] = useState(null);
  const [questions, setQuestions] = useState(null);
  const [error, setError] = useState(null);
  const [notice, setNotice] = useState(null);
  const [editing, setEditing] = useState(null); // null | 'new' | question
  const [toDelete, setToDelete] = useState(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setError(null);
    try {
      const [e, q] = await Promise.all([getExam(id), listQuestions(id)]);
      setExam(e);
      setQuestions(q);
    } catch (err) {
      setError(err.message);
    }
  }, [id]);
  useEffect(() => { load(); }, [load]);

  // The server enforces this too; the screen only explains it and hides the buttons.
  const locked = Boolean(exam && (exam.hasAttempts || exam.phase === 'Open' || exam.phase === 'Closed'));
  const totalMarks = (questions ?? []).reduce((s, q) => s + q.marks, 0);

  const save = async (body) => {
    if (editing === 'new') await addQuestion(id, body);
    else await updateQuestion(id, editing.questionId, body);
    setNotice({ title: editing === 'new' ? 'Question added' : 'Question updated' });
    setEditing(null);
    await load();
  };

  const confirmDelete = async () => {
    setBusy(true);
    try {
      await deleteQuestion(id, toDelete.questionId);
      setNotice({ title: 'Question deleted' });
      await load();
    } catch (err) {
      setError(err.message);
    } finally {
      setToDelete(null);
      setBusy(false);
    }
  };

  const move = async (index, delta) => {
    const ids = questions.map((q) => q.questionId);
    [ids[index], ids[index + delta]] = [ids[index + delta], ids[index]];
    setError(null);
    try {
      setQuestions(await reorderQuestions(id, ids));
    } catch (err) {
      setError(err.message);
    }
  };

  if (error && !exam) return (<><Link to="/instructor/exams">Back to my exams</Link><Alert kind="error" title="The questions could not be loaded">{error}</Alert></>);
  if (!exam || !questions) return <p className="hint">Loading questions...</p>;

  return (
    <>
      <div>
        <Link to={`/instructor/exams/${id}`}>Back to exam details</Link>
        <PageHeader eyebrow={exam.title} title="Questions"
          subtitle={`${questions.length} question${questions.length === 1 ? '' : 's'}, ${totalMarks} marks in total. An exam needs at least 5 to be published.`}>
          {!locked && !editing && <button className="btn primary" onClick={() => { setNotice(null); setEditing('new'); }}>Add question</button>}
        </PageHeader>
      </div>

      {locked && <Alert kind="warn" title="Questions are locked">This exam is already open or has been taken, so its questions and answers can no longer be changed.</Alert>}
      {notice && <Alert kind="ok" title={notice.title} />}
      {error && <Alert kind="error" title="Something went wrong">{error}</Alert>}

      {editing && (
        <QuestionEditor initial={editing === 'new' ? emptyQuestion() : fromQuestion(editing)} onSave={save} onCancel={() => setEditing(null)} />
      )}

      {questions.length === 0 && !editing && <section className="card"><p className="hint">This exam has no questions yet.{!locked && ' Choose "Add question" to create the first one.'}</p></section>}

      {questions.map((q, i) => (
        <section className="card" key={q.questionId}>
          <div className="row spread" style={{ alignItems: 'flex-start' }}>
            <div style={{ minWidth: 0 }}>
              <div className="row" style={{ gap: 8, marginBottom: 6 }}>
                <b>Question {i + 1}</b>
                <Badge color="blue">{q.questionType === 'MCQ' ? 'Multiple choice' : 'True / false'}</Badge>
                <Badge color="gold">{q.marks} mark{q.marks === 1 ? '' : 's'}</Badge>
              </div>
              <p style={{ margin: '0 0 10px' }}>{q.questionText}</p>
              <ul style={{ margin: 0, paddingLeft: 20 }}>
                {q.options.map((o) => <li key={o.optionId} style={o.isCorrect ? { fontWeight: 700, color: 'var(--g700)' } : undefined}>{o.optionText}{o.isCorrect && ' (correct)'}</li>)}
              </ul>
            </div>
            {!locked && (
              <div className="row" style={{ gap: 8, flexShrink: 0 }}>
                <button className="btn ghost" disabled={i === 0} onClick={() => move(i, -1)} aria-label={`Move question ${i + 1} up`}>Up</button>
                <button className="btn ghost" disabled={i === questions.length - 1} onClick={() => move(i, 1)} aria-label={`Move question ${i + 1} down`}>Down</button>
                <button className="btn ghost" onClick={() => { setNotice(null); setEditing(q); window.scrollTo({ top: 0, behavior: 'smooth' }); }}>Edit</button>
                <button className="btn ghost" onClick={() => setToDelete(q)}>Delete</button>
              </div>
            )}
          </div>
        </section>
      ))}

      {toDelete && (
        <ConfirmDialog title="Delete this question?" confirmLabel="Delete question" busy={busy} onConfirm={confirmDelete} onCancel={() => setToDelete(null)}>
          "{toDelete.questionText.slice(0, 120)}" and its options will be removed from the exam.
        </ConfirmDialog>
      )}
    </>
  );
}
