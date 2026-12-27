import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from './AuthContext.jsx';

/**
 * Wrap routes that need a signed-in user. Pass roles={['Instructor']} to also require a role.
 * Not signed in -> login page. Wrong role -> access denied page (E1).
 * The API enforces the same rules on the server; this only decides what the interface shows.
 */
export default function ProtectedRoute({ roles }) {
  const { user, loading } = useAuth();
  const location = useLocation();

  if (loading) return <div className="center-screen"><div className="spinner" style={{ borderColor: '#9CC8AB', borderTopColor: '#1B6540' }} aria-label="Loading" /></div>;
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  if (roles && !roles.includes(user.role)) return <Navigate to="/access-denied" replace />;
  return <Outlet />;
}
