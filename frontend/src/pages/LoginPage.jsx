import { useState } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router-dom';
import logo from '../assets/haramaya-logo.png';
import { ROLE_HOME, useAuth } from '../auth/AuthContext.jsx';
import Alert from '../components/Alert.jsx';

const ROLE_PREFIX = { Student: '/student', Instructor: '/instructor', Administrator: '/admin' };

/** Login screen for all roles (US-01, US-10, US-17). Figma: L1 Login, L2 Login errors. */
export default function LoginPage() {
  const { user, login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [fieldErrors, setFieldErrors] = useState({});
  const [formError, setFormError] = useState(null); // { kind, title, message }
  const [submitting, setSubmitting] = useState(false);

  if (user) return <Navigate to={ROLE_HOME[user.role] ?? '/'} replace />;

  const submit = async (e) => {
    e.preventDefault();
    setFormError(null);

    // Client-side check for empty fields. The API validates again on the server.
    const errors = {};
    if (!username.trim()) errors.username = 'Enter your username.';
    if (!password) errors.password = 'Enter your password.';
    setFieldErrors(errors);
    if (Object.keys(errors).length) return;

    setSubmitting(true);
    try {
      const signedIn = await login(username.trim(), password);
      // Go back to the page the user wanted, if it belongs to their role; otherwise to their home page.
      const wanted = location.state?.from;
      const allowed = wanted && wanted.startsWith(ROLE_PREFIX[signedIn.role]);
      navigate(allowed ? wanted : ROLE_HOME[signedIn.role], { replace: true });
    } catch (err) {
      setFormError(describeError(err));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="login">
      <section className="login-hero">
        <div className="row" style={{ gap: 14 }}>
          <img src={logo} alt="Haramaya University logo" style={{ width: 56, height: 56, borderRadius: '50%', background: '#fff' }} />
          <div>
            <b style={{ display: 'block', fontSize: 15 }}>Haramaya University</b>
            <span style={{ color: '#C6DCCD', fontSize: 13 }}>Department of Software Engineering</span>
          </div>
        </div>
        <div className="col" style={{ gap: 16 }}>
          <span className="eyebrow" style={{ color: '#E7C253' }}>Online Examination Management System</span>
          <h1>Take, set and manage exams in one place.</h1>
          <p style={{ color: '#C6DCCD', maxWidth: 420 }}>
            Students sit scheduled exams with automatic saving and a live timer. Instructors build exams and see
            results instantly. Administrators manage accounts.
          </p>
        </div>
        <span style={{ color: '#C6DCCD', fontSize: 13 }}>Event-Driven Programming course project</span>
      </section>

      <section className="login-form">
        <form className="login-card" onSubmit={submit} noValidate aria-label="Sign in">
          <div>
            <h2 className="h2" style={{ fontSize: 26 }}>Sign in</h2>
            <p className="sub">Use the username and password given to you by the administrator.</p>
          </div>

          {formError && (
            <Alert kind={formError.kind} title={formError.title}>{formError.message}</Alert>
          )}

          <div className="field">
            <label htmlFor="username">Username</label>
            <input
              id="username"
              className={`input${fieldErrors.username ? ' err' : ''}`}
              type="text"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              autoComplete="username"
              autoFocus
              aria-invalid={Boolean(fieldErrors.username)}
              aria-describedby={fieldErrors.username ? 'username-error' : undefined}
            />
            {fieldErrors.username && <span id="username-error" className="errtxt">{fieldErrors.username}</span>}
          </div>

          <div className="field">
            <label htmlFor="password">Password</label>
            <input
              id="password"
              className={`input${fieldErrors.password ? ' err' : ''}`}
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoComplete="current-password"
              aria-invalid={Boolean(fieldErrors.password)}
              aria-describedby={fieldErrors.password ? 'password-error' : undefined}
            />
            {fieldErrors.password && <span id="password-error" className="errtxt">{fieldErrors.password}</span>}
          </div>

          <button type="submit" className="btn primary block" disabled={submitting}>
            {submitting ? (<><span className="spinner" aria-hidden="true" /> Signing in...</>) : 'Sign in'}
          </button>
        </form>
      </section>
    </div>
  );
}

// Turns an API error into the message shown above the form.
function describeError(err) {
  if (err.status === 401) {
    return { kind: 'error', title: 'Sign-in failed', message: 'The username or password is incorrect. Check both and try again.' };
  }
  if (err.status === 403) {
    return { kind: 'warn', title: 'Account inactive', message: err.message };
  }
  if (err.status === 400) {
    return { kind: 'error', title: 'Check your details', message: err.details?.join(' ') || err.message };
  }
  if (err.status === 0) {
    return { kind: 'error', title: 'Cannot reach the server', message: err.message };
  }
  return { kind: 'error', title: 'Something went wrong', message: 'Please try again in a moment.' };
}
