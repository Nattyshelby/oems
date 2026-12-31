// Status of an exam for a student, as computed by GET /api/student/exams.
export const STATUS_LABEL = { Scheduled: 'Scheduled', Open: 'Open', InProgress: 'In progress', Submitted: 'Submitted', Closed: 'Closed' };
export const STATUS_COLOR = { Scheduled: 'blue', Open: 'green', InProgress: 'gold', Submitted: 'grey', Closed: 'red' };

export const formatDateTime = (iso) => new Date(iso).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' });

// 3725 seconds -> "1:02:05"
export function formatRemaining(totalSeconds) {
  const s = Math.max(0, Math.floor(totalSeconds));
  const h = Math.floor(s / 3600), m = Math.floor((s % 3600) / 60), sec = s % 60;
  const pad = (n) => String(n).padStart(2, '0');
  return h > 0 ? `${h}:${pad(m)}:${pad(sec)}` : `${pad(m)}:${pad(sec)}`;
}
