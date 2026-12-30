import { api } from './client.js';

// One function per endpoint of ExamsController (instructor only).
export const listExams = () => api('/api/exams');
export const getExam = (id) => api(`/api/exams/${id}`);
export const createExam = (body) => api('/api/exams', { method: 'POST', body });
export const updateExam = (id, body) => api(`/api/exams/${id}`, { method: 'PUT', body });
export const deleteExam = (id) => api(`/api/exams/${id}`, { method: 'DELETE' });
export const publishExam = (id) => api(`/api/exams/${id}/publish`, { method: 'POST' });

export const searchStudents = (search = '') => api(`/api/exams/students?search=${encodeURIComponent(search)}`);
export const getAssignments = (id) => api(`/api/exams/${id}/assignments`);
export const setAssignments = (id, studentIds) => api(`/api/exams/${id}/assignments`, { method: 'PUT', body: { studentIds } });
