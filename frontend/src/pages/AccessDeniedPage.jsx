import { Link, useNavigate } from 'react-router-dom';
import { ROLE_HOME, useAuth } from '../auth/AuthContext.jsx';
import Icon from '../components/Icon.jsx';

/** Figma E1: shown when a signed-in user opens a page their role may not use. */
export default function AccessDeniedPage() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  return (
    <div className="center-screen">
      <div className="card" style={{ maxWidth: 520, width: '100%', margin: '48px 24px' }}>
        <div className="empty" style={{ padding: 24 }}>
          <div className="ring" style={{ background: 'var(--red100)', color: 'var(--red)' }}><Icon name="lock" /></div>
          <span className="eyebrow">Error 403</span>
          <h1 className="title" style={{ margin: 0 }}>You do not have access to this page</h1>
          <p className="sub" style={{ margin: '0 0 8px' }}>
            Your account role does not allow this action. For example, students cannot open instructor pages, and an
            exam can only be opened by the students it is assigned to. If you think this is a mistake, contact the
            administrator.
          </p>
          <div className="row" style={{ justifyContent: 'center' }}>
            <Link className="btn primary" to={user ? ROLE_HOME[user.role] : '/login'}>Go to my dashboard</Link>
            {user && (
              <button type="button" className="btn ghost" onClick={() => { logout(); navigate('/login', { replace: true }); }}>
                Sign out
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
