import { useState } from 'react';
import Alert from '../../components/Alert.jsx';
import Field from '../../components/Field.jsx';

const blankOptions = (type) => (type === 'TrueFalse'
  ? [{ optionText: 'True', isCorrect: true }, { optionText: 'False', isCorrect: false }]
  : [{ optionText: '', isCorrect: true }, { optionText: '', isCorrect: false }, { optionText: '', isCorrect: false }, { optionText: '', isCorrect: false }]);

export const emptyQuestion = () => ({ questionText: '', questionType: 'MCQ', marks: 1, options: blankOptions('MCQ') });

export const fromQuestion = (q) => ({
  questionText: q.questionText, questionType: q.questionType, marks: q.marks,
  options: q.options.map((o) => ({ optionText: o.optionText, isCorrect: o.isCorrect })),
});

/** Add or edit one question. `onSave(body)` must return a promise; it throws an ApiError on server errors. */
export default function QuestionEditor({ initial, onSave, onCancel }) {
  const [form, setForm] = useState(initial);
  const [errors, setErrors] = useState({});
  const [formError, setFormError] = useState(null);
  const [saving, setSaving] = useState(false);

  const setType = (type) => setForm((f) => ({ ...f, questionType: type, options: blankOptions(type) }));
  const setOption = (i, patch) => setForm((f) => ({ ...f, options: f.options.map((o, j) => (j === i ? { ...o, ...patch } : o)) }));
  const pickCorrect = (i) => setForm((f) => ({ ...f, options: f.options.map((o, j) => ({ ...o, isCorrect: j === i })) }));
  const addOption = () => setForm((f) => ({ ...f, options: [...f.options, { optionText: '', isCorrect: false }] }));
  const removeOption = (i) => setForm((f) => {
    const options = f.options.filter((_, j) => j !== i);
    if (!options.some((o) => o.isCorrect) && options.length) options[0] = { ...options[0], isCorrect: true };
    return { ...f, options };
  });

  const validate = () => {
    const e = {};
    if (!form.questionText.trim()) e.questionText = 'Enter the question.';
    const marks = Number(form.marks);
    if (!(marks > 0) || marks > 100) e.marks = 'Marks must be above 0 and at most 100.';
    const texts = form.options.map((o) => o.optionText.trim().toLowerCase());
    if (form.options.length < 2) e.options = 'Add at least two options.';
    else if (texts.some((t) => !t)) e.options = 'Fill in every option, or remove the empty ones.';
    else if (new Set(texts).size !== texts.length) e.options = 'Options must be different from each other.';
    else if (form.options.filter((o) => o.isCorrect).length !== 1) e.options = 'Mark exactly one option as the correct answer.';
    return e;
  };

  const submit = async (ev) => {
    ev.preventDefault();
    setFormError(null);
    const found = validate();
    setErrors(found);
    if (Object.keys(found).length) return;
    setSaving(true);
    try {
      await onSave({
        questionText: form.questionText.trim(), questionType: form.questionType, marks: Number(form.marks),
        options: form.options.map((o) => ({ optionText: o.optionText.trim(), isCorrect: o.isCorrect })),
      });
    } catch (err) {
      setFormError({ message: err.message, details: err.details ?? [] });
      setSaving(false);
    }
  };

  const mcq = form.questionType === 'MCQ';
  return (
    <form className="card" onSubmit={submit} noValidate>
      {formError && (
        <Alert kind="error" title="The question was not saved">
          {formError.details.length ? <ul style={{ margin: '6px 0 0 18px' }}>{formError.details.map((d) => <li key={d}>{d}</li>)}</ul> : formError.message}
        </Alert>
      )}
      <div className="grid g2">
        <Field id="questionText" label="Question" error={errors.questionText} wide>
          <textarea id="questionText" className={`input${errors.questionText ? ' err' : ''}`} rows={3} maxLength={1000}
                    value={form.questionText} onChange={(e) => setForm({ ...form, questionText: e.target.value })} />
        </Field>
        <Field id="questionType" label="Type">
          <select id="questionType" className="input" value={form.questionType} onChange={(e) => setType(e.target.value)}>
            <option value="MCQ">Multiple choice</option>
            <option value="TrueFalse">True / false</option>
          </select>
        </Field>
        <Field id="marks" label="Marks" error={errors.marks}>
          <input id="marks" className={`input${errors.marks ? ' err' : ''}`} type="number" min="0.5" step="0.5"
                 value={form.marks} onChange={(e) => setForm({ ...form, marks: e.target.value })} />
        </Field>
      </div>

      <fieldset style={{ border: 0, padding: 0, margin: '20px 0 0' }}>
        <legend style={{ fontWeight: 600, marginBottom: 8 }}>Answer options (select the correct one)</legend>
        <div className="col" style={{ gap: 8 }}>
          {form.options.map((o, i) => (
            <div className="row" style={{ gap: 10, flexWrap: 'nowrap' }} key={i}>
              <input type="radio" name="correct" className="chk" checked={o.isCorrect} onChange={() => pickCorrect(i)} aria-label={`Option ${i + 1} is correct`} />
              <input className="input" style={{ flex: 1 }} value={o.optionText} maxLength={500} readOnly={!mcq}
                     onChange={(e) => setOption(i, { optionText: e.target.value })} aria-label={`Option ${i + 1} text`} placeholder={`Option ${i + 1}`} />
              {mcq && form.options.length > 2 && <button type="button" className="btn ghost" onClick={() => removeOption(i)} aria-label={`Remove option ${i + 1}`}>Remove</button>}
            </div>
          ))}
        </div>
        {errors.options && <span className="errtxt" role="alert" style={{ display: 'block', marginTop: 8 }}>{errors.options}</span>}
        {mcq && form.options.length < 6 && <button type="button" className="btn ghost" style={{ marginTop: 10 }} onClick={addOption}>Add option</button>}
      </fieldset>

      <div className="row" style={{ justifyContent: 'flex-end', marginTop: 24 }}>
        <button type="button" className="btn ghost" onClick={onCancel} disabled={saving}>Cancel</button>
        <button type="submit" className="btn primary" disabled={saving}>{saving ? 'Saving...' : 'Save question'}</button>
      </div>
    </form>
  );
}
