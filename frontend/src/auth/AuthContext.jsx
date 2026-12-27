import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { api, setUnauthorizedHandler, tokenStore } from '../api/client.js';

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);

// Where each role lands after signing in.
export const ROLE_HOME = {
  Student: '/student/exams',
  Instructor: '/instructor/exams',
  Administrator: '/admin/users',
};

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(Boolean(tokenStore.get())); // true while restoring a session

  const logout = useCallback(() => {
    tokenStore.clear();
    setUser(null);
  }, []);

  // Restore the session after a page refresh: ask the API who the token belongs to.
  useEffect(() => {
    setUnauthorizedHandler(logout);
    if (!tokenStore.get()) return;
    api('/api/auth/me')
      .then((me) => setUser({ id: me.userId, fullName: me.fullName, username: me.username, role: me.role }))
      .catch(() => tokenStore.clear())
      .finally(() => setLoading(false));
  }, [logout]);

  const login = useCallback(async (username, password) => {
    const res = await api('/api/auth/login', { method: 'POST', body: { username, password }, auth: false });
    tokenStore.set(res.token);
    const next = { id: res.userId, fullName: res.fullName, username, role: res.role };
    setUser(next);
    return next;
  }, []);

  const value = useMemo(() => ({ user, loading, login, logout }), [user, loading, login, logout]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
