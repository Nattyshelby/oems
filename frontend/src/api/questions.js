import { api } from './client.js';

// One function per endpoint of QuestionsController (instructor only).
export const listQuestions = (examId) => api(`/api/exams/${examId}/questions`);
export const addQuestion = (examId, body) => api(`/api/exams/${examId}/questions`, { method: 'POST', body });
export const updateQuestion = (examId, id, body) => api(`/api/exams/${examId}/questions/${id}`, { method: 'PUT', body });
export const deleteQuestion = (examId, id) => api(`/api/exams/${examId}/questions/${id}`, { method: 'DELETE' });
export const reorderQuestions = (examId, questionIds) => api(`/api/exams/${examId}/questions/order`, { method: 'PUT', body: { questionIds } });
