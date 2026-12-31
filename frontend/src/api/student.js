import { api } from './client.js';

// Student side of an exam (StudentExamsController). Submitting is workstream 5.
export const listMyExams = () => api('/api/student/exams');
export const getMyExam = (examId) => api(`/api/student/exams/${examId}`);
export const startAttempt = (examId) => api(`/api/exams/${examId}/attempts`, { method: 'POST' });
export const getAttempt = (attemptId) => api(`/api/attempts/${attemptId}`);
export const saveAnswer = (attemptId, questionId, selectedOptionId) =>
  api(`/api/attempts/${attemptId}/answers/${questionId}`, { method: 'PUT', body: { selectedOptionId } });

// Submission (workstream 5) and results.
export const submitAttempt = (attemptId) => api(`/api/attempts/${attemptId}/submit`, { method: 'POST' });
export const autoSubmitAttempt = (attemptId) => api(`/api/attempts/${attemptId}/auto-submit`, { method: 'POST' });
export const getSubmission = (attemptId) => api(`/api/attempts/${attemptId}/submission`);
export const listMyResults = () => api('/api/student/results');
