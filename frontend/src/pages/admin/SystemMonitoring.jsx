import { useCallback, useEffect, useState } from 'react';
import { getErrorDetail, getSystemSummary, listActivityLog, listErrorLog } from '../../api/monitoring.js';
import Alert from '../../components/Alert.jsx';
import Badge from '../../components/Badge.jsx';
import PageHeader from '../../components/PageHeader.jsx';

const PAGE_SIZE = 15;
const TYPES = ['Login', 'Logout', 'ExamStarted', 'ExamSubmitted', 'FocusLost', 'FocusRegained', 'AccountCreated', 'AccountUpdated', 'AccountDeactivated', 'RoleChanged'];
const TYPE_COLOR = { Login: 'green', ExamStarted: 'blue', ExamSubmitted: 'gold', FocusLost: 'red', AccountDeactivated: 'red' };

function useDebounced(value, ms) {
  const [v, setV] = useState(value);
  useEffect(() => { const t = setTimeout(() => setV(value), ms); return () => clearTimeout(t); }, [value, ms]);
  return v;
}

// A date picked in the filter is local time: start of the day, or the end of the day for "to".
const dayStart = (d) => (d ? new Date(`${d}T00:00:00`).toISOString() : '');
const dayEnd = (d) => (d ? new Date(`${d}T23:59:59`).toISOString() : '');

/** System monitoring (US-20). Figma: A3 System monitoring. Administrator only (enforced by the API and the route). */
export default function SystemMonitoring() {
  const [summary, setSummary] = useState(null);
  const [tab, setTab] = useState('activity');
  const [error, setError] = useState(null);

  useEffect(() => {
    getSystemSummary().then(setSummary).catch((err) => setError(err.message));
  }, []);

  return (
    <>
      <PageHeader eyebrow="Administrator" title="System monitoring" subtitle="Summary of the system, and its activity and error logs." />
      {error && <Alert kind="error" title="The summary could not be loaded">{error}</Alert>}
      {summary && (
        <div className="grid g4">
          <div className="stat"><b>{summary.activeUsers} / {summary.totalUsers}</b><span>Active users</span></div>
          <div className="stat"><b>{summary.publishedExams} / {summary.totalExams}</b><span>Published exams</span></div>
          <div className="stat"><b>{summary.attemptsInProgress}</b><span>Attempts in progress ({summary.attemptsSubmitted} submitted)</span></div>
          <div className="stat"><b>{summary.loginsLast24Hours}</b><span>Logins in 24 hours</span></div>
          <div className="stat"><b>{summary.focusLostLast24Hours}</b><span>Focus losses in 24 hours</span></div>
          <div className="stat"><b>{summary.errorsLast24Hours}</b><span>Errors in 24 hours</span></div>
        </div>
      )}

      <div className="tabs" role="tablist">
        <button role="tab" aria-selected={tab === 'activity'} className={`tab${tab === 'activity' ? ' on' : ''}`} style={{ background: 'none', border: 0, cursor: 'pointer', fontFamily: 'inherit', fontSize: 'inherit' }} onClick={() => setTab('activity')}>Activity log</button>
        <button role="tab" aria-selected={tab === 'errors'} className={`tab${tab === 'errors' ? ' on' : ''}`} style={{ background: 'none', border: 0, cursor: 'pointer', fontFamily: 'inherit', fontSize: 'inherit' }} onClick={() => setTab('errors')}>Error log</button>
      </div>

      {tab === 'activity' ? <ActivityLogTab /> : <ErrorLogTab />}
    </>
  );
}

function Pager({ page, total, onPage }) {
  const last = Math.max(1, Math.ceil(total / PAGE_SIZE));
  const from = total === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const to = Math.min(page * PAGE_SIZE, total);
  return (
    <div className="pager">
      <p className="hint" role="status">{total > 0 ? `Showing ${from}-${to} of ${total}` : 'Nothing to show'}</p>
      <div className="row" style={{ gap: 8 }}>
        <button type="button" className="btn ghost sm" disabled={page <= 1} onClick={() => onPage(page - 1)}>Previous</button>
        <span className="hint">Page {page} of {last}</span>
        <button type="button" className="btn ghost sm" disabled={page >= last} onClick={() => onPage(page + 1)}>Next</button>
      </div>
    </div>
  );
}

function Filters({ search, setSearch, from, setFrom, to, setTo, children }) {
  return (
    <div className="row" style={{ alignItems: 'flex-end', marginBottom: 16 }}>
      <div className="field"><label htmlFor="f-search">Search</label><input id="f-search" className="input" value={search} onChange={(e) => setSearch(e.target.value)} /></div>
      {children}
      <div className="field"><label htmlFor="f-from">From</label><input id="f-from" className="input" type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></div>
      <div className="field"><label htmlFor="f-to">To</label><input id="f-to" className="input" type="date" value={to} onChange={(e) => setTo(e.target.value)} /></div>
    </div>
  );
}

function ActivityLogTab() {
  const [type, setType] = useState('');
  const [search, setSearch] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [page, setPage] = useState(1);
  const [data, setData] = useState(null);
  const [error, setError] = useState(null);
  const debounced = useDebounced(search, 300);

  const load = useCallback(() => {
    listActivityLog({ type, search: debounced.trim(), from: dayStart(from), to: dayEnd(to), page, pageSize: PAGE_SIZE })
      .then((d) => { setData(d); setError(null); })
      .catch((err) => setError(err.message));
  }, [type, debounced, from, to, page]);
  useEffect(() => { load(); }, [load]);
  useEffect(() => { setPage(1); }, [type, debounced, from, to]);

  return (
    <section className="card" style={{ overflowX: 'auto' }}>
      <Filters search={search} setSearch={setSearch} from={from} setFrom={setFrom} to={to} setTo={setTo}>
        <div className="field"><label htmlFor="f-type">Event type</label>
          <select id="f-type" className="input" value={type} onChange={(e) => setType(e.target.value)}>
            <option value="">All events</option>
            {TYPES.map((t) => <option key={t}>{t}</option>)}
          </select>
        </div>
      </Filters>
      {error && <Alert kind="error" title="The activity log could not be loaded">{error}</Alert>}
      {data && (
        <>
          <table className="table">
            <thead><tr><th>Time</th><th>User</th><th>Event</th><th>Attempt</th><th>Details</th></tr></thead>
            <tbody>
              {data.items.map((l) => (
                <tr key={l.activityLogId}>
                  <td>{new Date(l.occurredAt).toLocaleString()}</td>
                  <td><b>{l.fullName}</b> <span className="hint">{l.username}</span></td>
                  <td><Badge color={TYPE_COLOR[l.activityType] ?? 'grey'}>{l.activityType}</Badge></td>
                  <td>{l.attemptId ?? ''}</td>
                  <td>{l.details ?? ''}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pager page={page} total={data.total} onPage={setPage} />
        </>
      )}
    </section>
  );
}

function ErrorLogTab() {
  const [search, setSearch] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [page, setPage] = useState(1);
  const [data, setData] = useState(null);
  const [error, setError] = useState(null);
  const [detail, setDetail] = useState(null);
  const debounced = useDebounced(search, 300);

  const load = useCallback(() => {
    listErrorLog({ search: debounced.trim(), from: dayStart(from), to: dayEnd(to), page, pageSize: PAGE_SIZE })
      .then((d) => { setData(d); setError(null); })
      .catch((err) => setError(err.message));
  }, [debounced, from, to, page]);
  useEffect(() => { load(); }, [load]);
  useEffect(() => { setPage(1); }, [debounced, from, to]);

  const open = (id) => getErrorDetail(id).then(setDetail).catch((err) => setError(err.message));

  // Esc closes the details dialog.
  useEffect(() => {
    if (!detail) return undefined;
    const onKey = (e) => e.key === 'Escape' && setDetail(null);
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [detail]);

  return (
    <section className="card" style={{ overflowX: 'auto' }}>
      <Filters search={search} setSearch={setSearch} from={from} setFrom={setFrom} to={to} setTo={setTo} />
      {error && <Alert kind="error" title="The error log could not be loaded">{error}</Alert>}
      {data && (
        <>
          {data.total === 0 && <p className="hint">No errors have been recorded.</p>}
          {data.total > 0 && (
            <table className="table">
              <thead><tr><th>Time</th><th>Source</th><th>Message</th><th /></tr></thead>
              <tbody>
                {data.items.map((e) => (
                  <tr key={e.errorLogId}>
                    <td>{new Date(e.occurredAt).toLocaleString()}</td>
                    <td>{e.source}</td>
                    <td>{e.errorMessage.length > 120 ? `${e.errorMessage.slice(0, 120)}...` : e.errorMessage}</td>
                    <td><button className="btn ghost sm" onClick={() => open(e.errorLogId)}>Details</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          <Pager page={page} total={data.total} onPage={setPage} />
        </>
      )}
      {detail && (
        <div className="overlay fixed" role="presentation" onClick={() => setDetail(null)}>
          <div className="modal" role="dialog" aria-modal="true" aria-labelledby="err-title" style={{ maxWidth: 760 }} onClick={(e) => e.stopPropagation()}>
            <div className="row spread" style={{ alignItems: 'flex-start', flexWrap: 'nowrap' }}>
              <h2 id="err-title" className="h2" style={{ marginBottom: 8 }}>Error {detail.errorLogId}</h2>
              <button type="button" className="btn ghost sm" onClick={() => setDetail(null)} autoFocus>Close</button>
            </div>
            <p className="sub">{new Date(detail.occurredAt).toLocaleString()} in {detail.source}</p>
            <p style={{ margin: '12px 0' }}>{detail.errorMessage}</p>
            <pre style={{ maxHeight: '35vh', overflow: 'auto', background: 'var(--bg)', padding: 12, borderRadius: 8, fontSize: 12, whiteSpace: 'pre-wrap' }}>{detail.stackTrace || 'No stack trace was recorded.'}</pre>
            <div className="row" style={{ justifyContent: 'flex-end', marginTop: 16 }}>
              <button type="button" className="btn primary" onClick={() => setDetail(null)}>Close</button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
