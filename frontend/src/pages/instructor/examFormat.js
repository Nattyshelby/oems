// Small helpers for showing exam dates and phases. The API sends UTC; the browser shows local time.
export const PHASE_COLOR = { Draft: 'grey', Scheduled: 'blue', Open: 'green', Closed: 'gold' };

export const formatDateTime = (iso) =>
  new Date(iso).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' });

// <input type="datetime-local"> works with local time without a zone: "2027-01-05T08:00".
export function toInputValue(iso) {
  const d = new Date(iso);
  const pad = (n) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

// The local value from the input becomes a UTC timestamp for the API.
export const fromInputValue = (value) => (value ? new Date(value).toISOString() : null);
