import { api } from './client.js';

// Student: focus events from the exam page (US-06).
export const sendAttemptEvent = (attemptId, eventType) =>
  api(`/api/attempts/${attemptId}/events`, { method: 'POST', body: { eventType } });

// Instructor: monitor page (US-14) and report (US-15).
export const getExamActivity = (examId) => api(`/api/exams/${examId}/activity`);
export const getExamReport = (examId) => api(`/api/exams/${examId}/report`);

// Administrator: system monitoring (US-20).
export const getSystemSummary = () => api('/api/admin/summary');

function query(params) {
  const q = new URLSearchParams();
  Object.entries(params).forEach(([k, v]) => { if (v !== '' && v != null) q.set(k, v); });
  return q.toString();
}
export const listActivityLog = (params) => api(`/api/admin/activity-log?${query(params)}`);
export const listErrorLog = (params) => api(`/api/admin/error-log?${query(params)}`);
export const getErrorDetail = (id) => api(`/api/admin/error-log/${id}`);
