import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { createExam, getAssignments, getExam, publishExam, publishResults, searchStudents, setAssignments, unpublishResults, updateExam } from '../../api/exams.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import Field from '../../components/Field.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import { PHASE_COLOR, formatDateTime, fromInputValue, toInputValue } from './examFormat.js';

const EMPTY = { title: '', description: '', durationMinutes: 60, startTime: '', deadline: '', passingMark: 0 };

// The API sends messages such as "The deadline must be later than the start time." Match them to the field.
function fieldFor(message) {
  const m = message.toLowerCase();
  if (m.includes('title')) return 'title';
  if (m.includes('description')) return 'description';
  if (m.includes('duration')) return 'durationMinutes';
  if (m.includes('deadline')) return 'deadline';
  if (m.includes('start time')) return 'startTime';
  if (m.includes('passing mark')) return 'passingMark';
  return null;
}

/** Create or edit an exam, schedule it, assign students and publish it. Figma: I2 Exam details. Covers US-11 and US-13. */
export default function ExamForm() {
  const { id } = useParams();
  const editing = Boolean(id);
  const navigate = useNavigate();

  const [exam, setExam] = useState(null); // what the server has
  const [form, setForm] = useState(EMPTY);
  const [errors, setErrors] = useState({});
  const [formError, setFormError] = useState(null);
  const [notice, setNotice] = useState(null);
  const [loading, setLoading] = useState(editing);
  const [loadError, setLoadError] = useState(null);
  const [saving, setSaving] = useState(false);
  const [confirmPublish, setConfirmPublish] = useState(false);
  const [publishing, setPublishing] = useState(false);
  const [publishProblems, setPublishProblems] = useState(null);
  const [resultsBusy, setResultsBusy] = useState(false);
  const [resultsError, setResultsError] = useState(null);

  const fill = (e) => {
    setExam(e);
    setForm({
      title: e.title, description: e.description ?? '', durationMinutes: e.durationMinutes,
      startTime: toInputValue(e.startTime), deadline: toInputValue(e.deadline), passingMark: e.passingMark,
    });
  };

  useEffect(() => {
    if (!editing) return;
    getExam(id).then(fill).catch((err) => setLoadError(err.message)).finally(() => setLoading(false));
  }, [editing, id]);

  const locked = Boolean(exam?.hasAttempts); // students already started: details cannot change
  const set = (name) => (e) => setForm((f) => ({ ...f, [name]: e.target.value }));
  const inputProps = (name) => ({
    id: name, className: `input${errors[name] ? ' err' : ''}`, value: form[name], onChange: set(name), disabled: locked,
    'aria-invalid': Boolean(errors[name]), 'aria-describedby': errors[name] ? `${name}-error` : undefined,
  });

  const validate = () => {
    const e = {};
    if (!form.title.trim()) e.title = 'Enter the exam title.';
    const dur = Number(form.durationMinutes);
    if (!Number.isInteger(dur) || dur < 1 || dur > 600) e.durationMinutes = 'Enter a duration between 1 and 600 minutes.';
    if (!form.startTime) e.startTime = 'Choose when the exam opens.';
    if (!form.deadline) e.deadline = 'Choose the deadline.';
    if (form.startTime && form.deadline) {
      const start = new Date(form.startTime), end = new Date(form.deadline);
      if (end <= start) e.deadline = 'The deadline must be later than the start time.';
      else if (!e.durationMinutes && dur > (end - start) / 60000) e.durationMinutes = 'The duration is longer than the time between the start and the deadline.';
    }
    if (form.passingMark === '' || Number(form.passingMark) < 0) e.passingMark = 'The passing mark cannot be negative.';
    return e;
  };

  const showServerError = (err, title) => {
    const next = {};
    (err.details ?? []).forEach((d) => { const f = fieldFor(d); if (f && !next[f]) next[f] = d; });
    setErrors(next);
    const rest = (err.details ?? []).filter((d) => !fieldFor(d));
    setFormError({ title, message: [Object.keys(next).length ? 'Fix the highlighted fields and save again.' : err.message, ...rest].join(' ') });
  };

  const save = async (ev) => {
    ev.preventDefault();
    setFormError(null);
    setNotice(null);
    const found = validate();
    setErrors(found);
    if (Object.keys(found).length) {
      setFormError({ title: 'The exam was not saved', message: `Fix the ${Object.keys(found).length} highlighted field${Object.keys(found).length > 1 ? 's' : ''} and save again.` });
      return;
    }
    const body = {
      title: form.title.trim(), description: form.description.trim() || null, durationMinutes: Number(form.durationMinutes),
      startTime: fromInputValue(form.startTime), deadline: fromInputValue(form.deadline), passingMark: Number(form.passingMark),
    };
    setSaving(true);
    try {
      if (editing) {
        fill(await updateExam(id, body));
        setNotice({ title: 'Changes saved', message: 'The exam details were updated.' });
      } else {
        const created = await createExam(body);
        navigate(`/instructor/exams/${created.examId}`, { state: { flash: true }, replace: true });
      }
    } catch (err) {
      showServerError(err, 'The exam was not saved');
    } finally {
      setSaving(false);
    }
  };

  const publish = async () => {
    setPublishing(true);
    setPublishProblems(null);
    try {
      fill(await publishExam(id));
      setConfirmPublish(false);
      setNotice({ title: 'Exam published', message: 'Assigned students can start it from the opening time until the deadline.' });
    } catch (err) {
      setConfirmPublish(false);
      setPublishProblems({ message: err.message, details: err.details ?? [] });
    } finally {
      setPublishing(false);
    }
  };

  // Show or hide the students' results (US-09). The API refuses while someone is still taking the exam.
  const toggleResults = async () => {
    setResultsBusy(true);
    setResultsError(null);
    try {
      await (exam.isResultsPublished ? unpublishResults(id) : publishResults(id));
      fill(await getExam(id));
      setNotice({ title: exam.isResultsPublished ? 'Results hidden' : 'Results published', message: exam.isResultsPublished ? 'Students can no longer see their results.' : 'Students can now see their results under My results.' });
    } catch (err) {
      setResultsError(err.message);
    } finally {
      setResultsBusy(false);
    }
  };

  if (loading) return <p className="hint">Loading exam...</p>;
  if (loadError) {
    return (<><Link to="/instructor/exams">Back to my exams</Link><Alert kind="error" title="The exam could not be loaded">{loadError}</Alert></>);
  }

  const published = exam?.status === 'Published';

  return (
    <>
      <div>
        <Link to="/instructor/exams">Back to my exams</Link>
        <PageHeader eyebrow="Instructor" title={editing ? exam.title : 'New exam'}
          subtitle={editing ? undefined : 'Enter the basic details. You can add questions and students after saving.'}>
          {editing && <Badge color={PHASE_COLOR[exam.phase]}>{exam.phase}</Badge>}
        </PageHeader>
      </div>

      {notice && <Alert kind="ok" title={notice.title}>{notice.message}</Alert>}
      {formError && <Alert kind="error" title={formError.title}>{formError.message}</Alert>}
      {locked && <Alert kind="warn" title="Students have started this exam">Its details can no longer be changed.</Alert>}

      <div className="split">
        <form className="card" style={{ flex: '2 1 520px', minWidth: 0 }} onSubmit={save} noValidate>
          <div className="grid g2">
            <Field id="title" label="Exam title" error={errors.title} wide><input {...inputProps('title')} maxLength={150} autoComplete="off" /></Field>
            <Field id="description" label="Description (optional)" error={errors.description} wide>
              <textarea {...inputProps('description')} rows={3} maxLength={1000} />
            </Field>
            <Field id="startTime" label="Opens at" error={errors.startTime}><input {...inputProps('startTime')} type="datetime-local" /></Field>
            <Field id="deadline" label="Deadline" error={errors.deadline} hint="Students cannot start after this time."><input {...inputProps('deadline')} type="datetime-local" /></Field>
            <Field id="durationMinutes" label="Duration (minutes)" error={errors.durationMinutes}><input {...inputProps('durationMinutes')} type="number" min="1" max="600" /></Field>
            <Field id="passingMark" label="Passing mark" error={errors.passingMark}
                   hint={exam ? `Total marks of the questions: ${exam.totalMarks}` : 'Must not exceed the total marks of the questions.'}>
              <input {...inputProps('passingMark')} type="number" min="0" step="0.5" />
            </Field>
          </div>
          <div className="row" style={{ justifyContent: 'flex-end', marginTop: 24 }}>
            <Link className="btn ghost" to="/instructor/exams">{editing ? 'Back' : 'Cancel'}</Link>
            {!locked && <button type="submit" className="btn primary" disabled={saving}>{saving ? 'Saving...' : editing ? 'Save changes' : 'Create exam'}</button>}
          </div>
        </form>

        {editing && (
          <section className="card" style={{ flex: '1 1 300px', minWidth: 0 }}>
            <h2 style={{ fontSize: 16, marginBottom: 12 }}>Publishing</h2>
            <p className="sub">{exam.questionCount} question{exam.questionCount === 1 ? '' : 's'}, {exam.totalMarks} marks in total, {exam.assignedCount} student{exam.assignedCount === 1 ? '' : 's'} assigned.</p>
            <p className="sub" style={{ marginTop: 8 }}>{formatDateTime(exam.startTime)} to {formatDateTime(exam.deadline)}</p>
            <Link className="btn ghost" style={{ marginTop: 12 }} to={`/instructor/exams/${exam.examId}/questions`}>Manage questions</Link>
            {publishProblems && (
              <div style={{ marginTop: 12 }}>
                <Alert kind="error" title={publishProblems.message}>
                  <ul style={{ margin: '6px 0 0 18px' }}>{publishProblems.details.map((d) => <li key={d}>{d}</li>)}</ul>
                </Alert>
              </div>
            )}
            {published
              ? <div style={{ marginTop: 12 }}><Alert kind="ok" title="Published">Students assigned below can take this exam.</Alert></div>
              : <button className="btn primary" style={{ marginTop: 16 }} onClick={() => setConfirmPublish(true)}>Publish exam</button>}
            {published && (
              <div style={{ marginTop: 16 }}>
                <h3 style={{ fontSize: 14, marginBottom: 6 }}>Results</h3>
                {resultsError && <Alert kind="error" title="Results were not changed">{resultsError}</Alert>}
                <p className="sub" style={{ marginBottom: 8 }}>{exam.isResultsPublished ? 'Students can see their results.' : 'Students cannot see their results yet.'}</p>
                <button className="btn ghost" disabled={resultsBusy} onClick={toggleResults}>
                  {resultsBusy ? 'Please wait...' : exam.isResultsPublished ? 'Hide results' : 'Publish results'}
                </button>
              </div>
            )}
          </section>
        )}
      </div>

      {editing && <AssignStudents examId={exam.examId} />}

      {confirmPublish && (
        <ConfirmDialog title="Publish this exam?" confirmLabel="Publish" busy={publishing} onConfirm={publish} onCancel={() => setConfirmPublish(false)}>
          Assigned students will be able to start it between the opening time and the deadline. Needs at least five valid questions.
        </ConfirmDialog>
      )}
    </>
  );
}

/** Student picker (US-13): tick the students who may take this exam, then save. */
function AssignStudents({ examId }) {
  const [students, setStudents] = useState([]);
  const [selected, setSelected] = useState(null); // Set of user ids; null while loading
  const [attempted, setAttempted] = useState(new Set());
  const [names, setNames] = useState({});
  const [search, setSearch] = useState('');
  const [message, setMessage] = useState(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    getAssignments(examId).then((rows) => {
      setSelected(new Set(rows.map((r) => r.userId)));
      setAttempted(new Set(rows.filter((r) => r.hasAttempt).map((r) => r.userId)));
      setNames(Object.fromEntries(rows.map((r) => [r.userId, r])));
    }).catch((err) => setMessage({ kind: 'error', text: err.message }));
  }, [examId]);

  useEffect(() => {
    const t = setTimeout(() => {
      searchStudents(search.trim()).then(setStudents).catch((err) => setMessage({ kind: 'error', text: err.message }));
    }, 300);
    return () => clearTimeout(t);
  }, [search]);

  const toggle = (sid) => {
    if (attempted.has(sid)) return;
    setMessage(null);
    setSelected((s) => { const n = new Set(s); n.has(sid) ? n.delete(sid) : n.add(sid); return n; });
  };

  const save = async () => {
    setSaving(true);
    setMessage(null);
    try {
      const rows = await setAssignments(examId, [...selected]);
      setSelected(new Set(rows.map((r) => r.userId)));
      setAttempted(new Set(rows.filter((r) => r.hasAttempt).map((r) => r.userId)));
      setNames(Object.fromEntries(rows.map((r) => [r.userId, r])));
      setMessage({ kind: 'ok', text: `${rows.length} student${rows.length === 1 ? '' : 's'} can now take this exam.` });
    } catch (err) {
      setMessage({ kind: 'error', text: err.message });
    } finally {
      setSaving(false);
    }
  };

  // Students already assigned stay visible even if the search hides them.
  const list = students;
  return (
    <section className="card">
      <div className="row spread" style={{ marginBottom: 12 }}>
        <h2 style={{ fontSize: 16 }}>Assigned students {selected && <Badge color="green">{selected.size}</Badge>}</h2>
        <input className="input" style={{ width: 260 }} placeholder="Search by name or ID" value={search} onChange={(e) => setSearch(e.target.value)} aria-label="Search students" />
      </div>
      {message && <Alert kind={message.kind} title={message.kind === 'ok' ? 'Saved' : 'Could not save'}>{message.text}</Alert>}
      {!selected ? <p className="hint">Loading students...</p> : list.length === 0 ? <p className="hint">No students found.</p> : (
        <div style={{ overflowX: 'auto' }}>
          <table className="table">
            <thead><tr><th style={{ width: 48 }} /><th>Name</th><th>ID</th><th /></tr></thead>
            <tbody>
              {list.map((s) => (
                <tr key={s.userId}>
                  <td><input className="chk" type="checkbox" checked={selected.has(s.userId)} disabled={attempted.has(s.userId)} onChange={() => toggle(s.userId)} aria-label={`Assign ${s.fullName}`} /></td>
                  <td>{s.fullName}</td>
                  <td>{s.userCode}</td>
                  <td>{attempted.has(s.userId) && <Badge color="gold">Started</Badge>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <div className="row" style={{ justifyContent: 'space-between', marginTop: 16 }}>
        <div className="row" style={{ gap: 8 }}>
          <button type="button" className="btn ghost" disabled={!selected} onClick={() => setSelected((s) => new Set([...s, ...students.map((x) => x.userId)]))}>Select all shown</button>
          <button type="button" className="btn ghost" disabled={!selected} onClick={() => setSelected((s) => new Set([...s].filter((x) => attempted.has(x))))}>Clear</button>
        </div>
        <button type="button" className="btn primary" disabled={saving || !selected} onClick={save}>{saving ? 'Saving...' : 'Save students'}</button>
      </div>
    </section>
  );
}
