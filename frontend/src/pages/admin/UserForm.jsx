import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { activateUser, changeRole, createUser, deactivateUser, getUser, updateUser } from '../../api/users.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import Field from '../../components/Field.jsx';
import PageHeader from '../../components/PageHeader.jsx';

const EMPTY = { fullName: '', username: '', userCode: '', email: '', role: 'Student', password: '', isActive: true };
const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

// The API sends messages such as "This username is already taken." Match them to the right field.
function fieldFor(message) {
  const m = message.toLowerCase();
  if (m.includes('username')) return 'username';
  if (m.includes('user code')) return 'userCode';
  if (m.includes('full name')) return 'fullName';
  if (m.includes('email')) return 'email';
  if (m.includes('password')) return 'password';
  if (m.includes('role')) return 'role';
  return null;
}

/** Register a user (create) or edit one. Figma: A2 Register user. Covers US-18 and US-19. */
export default function UserForm() {
  const { id } = useParams();
  const editing = Boolean(id);
  const navigate = useNavigate();
  const { user: me } = useAuth();

  const [form, setForm] = useState(EMPTY);
  const [original, setOriginal] = useState(null); // loaded user, to see what changed
  const [errors, setErrors] = useState({});
  const [formError, setFormError] = useState(null);
  const [loading, setLoading] = useState(editing);
  const [loadError, setLoadError] = useState(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!editing) return;
    getUser(id)
      .then((u) => {
        setOriginal(u);
        setForm({ fullName: u.fullName, username: u.username, userCode: u.userCode, email: u.email, role: u.role, password: '', isActive: u.isActive });
      })
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, [editing, id]);

  const isSelf = editing && Number(id) === me.id;
  const set = (name) => (e) => setForm((f) => ({ ...f, [name]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }));
  const inputProps = (name) => ({
    id: name,
    className: `input${errors[name] ? ' err' : ''}`,
    value: form[name],
    onChange: set(name),
    'aria-invalid': Boolean(errors[name]),
    'aria-describedby': errors[name] ? `${name}-error` : undefined,
  });

  const validate = () => {
    const e = {};
    if (!form.fullName.trim()) e.fullName = 'Enter the full name.';
    if (!editing) {
      if (!form.username.trim()) e.username = 'Enter a username.';
      else if (!/^[A-Za-z0-9._-]{3,50}$/.test(form.username.trim())) e.username = 'Use 3 to 50 letters, digits, dots, dashes or underscores.';
    }
    if (!form.userCode.trim()) e.userCode = 'Enter the university ID or staff number.';
    if (!form.email.trim()) e.email = 'Enter an e-mail address.';
    else if (!EMAIL.test(form.email.trim())) e.email = 'Enter a valid e-mail address.';
    if (!editing && !form.password) e.password = 'Enter a temporary password (at least 8 characters).';
    if (form.password) {
      if (form.password.length < 8) e.password = 'The password must have at least 8 characters.';
      else if (!/[A-Za-z]/.test(form.password) || !/\d/.test(form.password)) e.password = 'The password needs at least one letter and one digit.';
    }
    return e;
  };

  const submit = async (ev) => {
    ev.preventDefault();
    setFormError(null);
    const found = validate();
    setErrors(found);
    if (Object.keys(found).length) {
      setFormError({ title: editing ? 'The changes were not saved' : 'The account was not created', message: `Fix the ${Object.keys(found).length} highlighted field${Object.keys(found).length > 1 ? 's' : ''} and submit again.` });
      return;
    }

    setSaving(true);
    try {
      if (editing) await saveChanges();
      else await createUser({ username: form.username.trim(), userCode: form.userCode.trim(), fullName: form.fullName.trim(), email: form.email.trim(), password: form.password, role: form.role });

      navigate('/admin/users', {
        state: { flash: { title: editing ? 'Changes saved' : 'Account created', message: editing ? `${form.fullName.trim()} was updated.` : `${form.fullName.trim()} can now sign in as ${form.role.toLowerCase()}.` } },
      });
    } catch (err) {
      showServerError(err);
    } finally {
      setSaving(false);
    }
  };

  // Edit = up to three API calls: details, role, active state. Only the parts that changed are sent.
  const saveChanges = async () => {
    await updateUser(id, { userCode: form.userCode.trim(), fullName: form.fullName.trim(), email: form.email.trim(), password: form.password || null });
    if (form.role !== original.role) await changeRole(id, form.role);
    if (!isSelf && form.isActive !== original.isActive) await (form.isActive ? activateUser(id) : deactivateUser(id));
  };

  const showServerError = (err) => {
    const next = {};
    (err.details ?? []).forEach((d) => {
      const f = fieldFor(d);
      if (f && !next[f]) next[f] = d;
    });
    setErrors(next);
    const unmatched = (err.details ?? []).filter((d) => !fieldFor(d));
    setFormError({
      title: editing ? 'The changes were not saved' : 'The account was not created',
      message: Object.keys(next).length
        ? `Fix the ${Object.keys(next).length} highlighted field${Object.keys(next).length > 1 ? 's' : ''} and submit again. ${unmatched.join(' ')}`
        : err.message,
    });
  };

  if (loading) return <p className="hint">Loading user...</p>;
  if (loadError) {
    return (
      <>
        <Link to="/admin/users">Back to user accounts</Link>
        <Alert kind="error" title="The user could not be loaded">{loadError}</Alert>
      </>
    );
  }

  return (
    <>
      <div>
        <Link to="/admin/users">Back to user accounts</Link>
        <PageHeader
          title={editing ? `Edit ${original.fullName}` : 'Register user'}
          subtitle={editing ? 'Change the details, role or status of this account.' : 'Create an account and choose what the user is allowed to do.'}
        />
      </div>

      {formError && <Alert kind="error" title={formError.title}>{formError.message}</Alert>}

      <div className="split">
        <form className="card" style={{ flex: '2 1 520px', minWidth: 0 }} onSubmit={submit} noValidate>
          <div className="grid g2">
            <Field id="fullName" label="Full name" error={errors.fullName} wide>
              <input {...inputProps('fullName')} autoComplete="off" />
            </Field>
            <Field id="username" label="Username" error={errors.username} hint={editing ? 'The username cannot be changed.' : undefined}>
              <input {...inputProps('username')} readOnly={editing} autoComplete="off" />
            </Field>
            <Field id="userCode" label="University ID or staff number" error={errors.userCode}>
              <input {...inputProps('userCode')} autoComplete="off" />
            </Field>
            <Field id="email" label="E-mail address" error={errors.email} wide>
              <input {...inputProps('email')} type="email" autoComplete="off" />
            </Field>
            <Field id="role" label="Role" error={errors.role} hint={isSelf ? 'You cannot change your own role.' : undefined}>
              <select {...inputProps('role')} disabled={isSelf}>
                <option>Student</option>
                <option>Instructor</option>
                <option>Administrator</option>
              </select>
            </Field>
            <Field id="password" label={editing ? 'New password (optional)' : 'Temporary password'} error={errors.password}
                   hint={editing ? 'Leave empty to keep the current password.' : 'At least 8 characters with a letter and a digit.'}>
              <input {...inputProps('password')} type="password" autoComplete="new-password" />
            </Field>
          </div>

          {editing && !isSelf && (
            <div className="toggle" style={{ marginTop: 20 }}>
              <input id="isActive" className="chk" type="checkbox" checked={form.isActive} onChange={set('isActive')} />
              <label htmlFor="isActive" style={{ fontWeight: 600 }}>Account is active</label>
            </div>
          )}

          <div className="row" style={{ justifyContent: 'flex-end', marginTop: 24 }}>
            <Link className="btn ghost" to="/admin/users">Cancel</Link>
            <button type="submit" className="btn primary" disabled={saving}>
              {saving ? 'Saving...' : editing ? 'Save changes' : 'Create account'}
            </button>
          </div>
        </form>

        <section className="card" style={{ flex: '1 1 300px', minWidth: 0 }}>
          <h2 style={{ fontSize: 16, marginBottom: 12 }}>What each role can do</h2>
          <div className="col" style={{ gap: 14, fontSize: 14 }}>
            <div><Badge color="blue">Student</Badge><p className="sub" style={{ marginTop: 6 }}>Sit assigned exams and view published results.</p></div>
            <div><Badge color="gold">Instructor</Badge><p className="sub" style={{ marginTop: 6 }}>Create exams, assign students, monitor activity and publish results.</p></div>
            <div><Badge color="green">Administrator</Badge><p className="sub" style={{ marginTop: 6 }}>Manage users and roles and review system logs.</p></div>
          </div>
          <div className="alert a-info" style={{ marginTop: 16 }}>
            <div><b>Role changes apply at once</b>The new role is used for every request the user makes after the change.</div>
          </div>
        </section>
      </div>
    </>
  );
}
