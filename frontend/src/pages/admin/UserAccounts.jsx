import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { activateUser, deactivateUser, listUsers } from '../../api/users.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import Alert from '../../components/Alert.jsx';
import Badge, { roleColor } from '../../components/Badge.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import Icon from '../../components/Icon.jsx';
import PageHeader from '../../components/PageHeader.jsx';

const PAGE_SIZE = 10;

function useDebounced(value, ms) {
  const [v, setV] = useState(value);
  useEffect(() => {
    const t = setTimeout(() => setV(value), ms);
    return () => clearTimeout(t);
  }, [value, ms]);
  return v;
}

/** User accounts list: US-18 (accounts) and US-19 (roles). Figma: A1 User accounts. */
export default function UserAccounts() {
  const { user: me } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();

  // A message passed from the form page ("Account created ...") is shown once.
  const [flash, setFlash] = useState(location.state?.flash ?? null);
  useEffect(() => {
    if (location.state?.flash) navigate(location.pathname, { replace: true, state: null });
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const [search, setSearch] = useState('');
  const [role, setRole] = useState('');
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const debouncedSearch = useDebounced(search, 300);

  const [data, setData] = useState(null);
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [toDeactivate, setToDeactivate] = useState(null);
  const [busy, setBusy] = useState(false);
  const requestId = useRef(0);

  const load = useCallback(async () => {
    const id = ++requestId.current; // ignore answers of older, slower requests
    setLoading(true);
    setError(null);
    try {
      const result = await listUsers({ search: debouncedSearch.trim(), role, isActive: status, page, pageSize: PAGE_SIZE });
      if (id === requestId.current) setData(result);
    } catch (err) {
      if (id === requestId.current) setError(err.message);
    } finally {
      if (id === requestId.current) setLoading(false);
    }
  }, [debouncedSearch, role, status, page]);

  const loadStats = useCallback(async () => {
    try {
      const [all, students, instructors, admins] = await Promise.all(
        [undefined, 'Student', 'Instructor', 'Administrator'].map((r) => listUsers({ role: r ?? '', pageSize: 1 }))
      );
      setStats({ all: all.total, students: students.total, instructors: instructors.total, admins: admins.total });
    } catch {
      setStats(null); // the counters are optional; the table still works
    }
  }, []);

  useEffect(() => { load(); }, [load]);
  useEffect(() => { loadStats(); }, [loadStats]);

  const changeFilter = (setter) => (e) => { setter(e.target.value); setPage(1); };

  const refresh = () => { load(); loadStats(); };

  const confirmDeactivate = async () => {
    setBusy(true);
    try {
      await deactivateUser(toDeactivate.userId);
      setFlash({ title: 'Account deactivated', message: `${toDeactivate.fullName} can no longer sign in or open exams. You can reactivate the account at any time.` });
      setToDeactivate(null);
      refresh();
    } catch (err) {
      setToDeactivate(null);
      setFlash({ kind: 'error', title: 'Could not deactivate the account', message: err.message });
    } finally {
      setBusy(false);
    }
  };

  const reactivate = async (u) => {
    try {
      await activateUser(u.userId);
      setFlash({ title: 'Account reactivated', message: `${u.fullName} can sign in again.` });
      refresh();
    } catch (err) {
      setFlash({ kind: 'error', title: 'Could not reactivate the account', message: err.message });
    }
  };

  const total = data?.total ?? 0;
  const from = total === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const to = Math.min(page * PAGE_SIZE, total);
  const lastPage = Math.max(1, Math.ceil(total / PAGE_SIZE));

  return (
    <>
      <PageHeader eyebrow="Administrator" title="User accounts" subtitle="Register users, assign roles and deactivate accounts.">
        <Link className="btn gold" to="/admin/users/new"><Icon name="plus" />Register user</Link>
      </PageHeader>

      {flash && (
        <Alert kind={flash.kind ?? 'ok'} title={flash.title}>{flash.message}</Alert>
      )}

      {stats && (
        <div className="grid g4">
          <div className="stat"><b>{stats.all}</b><span>Total accounts</span></div>
          <div className="stat"><b>{stats.students}</b><span>Students</span></div>
          <div className="stat"><b>{stats.instructors}</b><span>Instructors</span></div>
          <div className="stat"><b>{stats.admins}</b><span>Administrators</span></div>
        </div>
      )}

      <div className="row">
        <div className="field" style={{ flex: '1 1 280px' }}>
          <label htmlFor="search">Search users</label>
          <input id="search" className="input" placeholder="Name, username, ID or e-mail" value={search}
                 onChange={changeFilter(setSearch)} />
        </div>
        <div className="field" style={{ width: 200 }}>
          <label htmlFor="role">Role</label>
          <select id="role" className="input" value={role} onChange={changeFilter(setRole)}>
            <option value="">All roles</option>
            <option>Student</option>
            <option>Instructor</option>
            <option>Administrator</option>
          </select>
        </div>
        <div className="field" style={{ width: 200 }}>
          <label htmlFor="status">Status</label>
          <select id="status" className="input" value={status} onChange={changeFilter(setStatus)}>
            <option value="">All</option>
            <option value="true">Active</option>
            <option value="false">Inactive</option>
          </select>
        </div>
      </div>

      {error && (
        <Alert kind="error" title="The user list could not be loaded">
          {error} <button type="button" className="btn ghost sm" style={{ marginLeft: 8 }} onClick={refresh}>Try again</button>
        </Alert>
      )}

      <div className="tablewrap" aria-busy={loading}>
        <table className="table">
          <thead>
            <tr><th>Name</th><th>Username</th><th>Role</th><th>Status</th><th>Actions</th></tr>
          </thead>
          <tbody>
            {data?.items.map((u) => (
              <tr key={u.userId}>
                <td><b>{u.fullName}</b><div className="hint">{u.userCode}</div></td>
                <td>{u.username}</td>
                <td><Badge color={roleColor(u.role)}>{u.role}</Badge></td>
                <td><Badge color={u.isActive ? 'green' : 'grey'}>{u.isActive ? 'Active' : 'Inactive'}</Badge></td>
                <td>
                  <div className="row" style={{ gap: 8 }}>
                    <Link className="btn ghost sm" to={`/admin/users/${u.userId}/edit`} aria-label={`Edit ${u.fullName}`}>Edit</Link>
                    {u.userId !== me.id && (u.isActive
                      ? <button type="button" className="btn danger sm" onClick={() => setToDeactivate(u)} aria-label={`Deactivate ${u.fullName}`}>Deactivate</button>
                      : <button type="button" className="btn ghost sm" onClick={() => reactivate(u)} aria-label={`Reactivate ${u.fullName}`}>Reactivate</button>)}
                  </div>
                </td>
              </tr>
            ))}
            {!loading && data && data.items.length === 0 && (
              <tr><td colSpan={5}>
                <div className="empty" style={{ padding: 32 }}>
                  <b>No users match your search</b>
                  <span className="sub">Try a different name or clear the filters.</span>
                </div>
              </td></tr>
            )}
            {loading && !data && (
              <tr><td colSpan={5} className="hint">Loading users...</td></tr>
            )}
          </tbody>
        </table>
      </div>

      <div className="pager">
        <p className="hint" role="status">{total > 0 ? `Showing ${from}-${to} of ${total} accounts` : loading ? '' : 'No accounts to show'}</p>
        <div className="row" style={{ gap: 8 }}>
          <button type="button" className="btn ghost sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Previous</button>
          <span className="hint">Page {page} of {lastPage}</span>
          <button type="button" className="btn ghost sm" disabled={page >= lastPage} onClick={() => setPage((p) => p + 1)}>Next</button>
        </div>
      </div>

      {toDeactivate && (
        <ConfirmDialog
          title={`Deactivate ${toDeactivate.fullName}?`}
          confirmLabel="Yes, deactivate"
          busy={busy}
          onConfirm={confirmDeactivate}
          onCancel={() => setToDeactivate(null)}
        >
          They will no longer be able to sign in or open exams. Their data is kept, and you can reactivate the account later.
        </ConfirmDialog>
      )}
    </>
  );
}
