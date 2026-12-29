import { api } from './client.js';

// One function per endpoint of UsersController (admin only).
export function listUsers({ search = '', role = '', isActive = '', page = 1, pageSize = 10 } = {}) {
  const q = new URLSearchParams({ page, pageSize });
  if (search) q.set('search', search);
  if (role) q.set('role', role);
  if (isActive !== '') q.set('isActive', isActive);
  return api(`/api/users?${q}`);
}

export const getUser = (id) => api(`/api/users/${id}`);
export const createUser = (body) => api('/api/users', { method: 'POST', body });
export const updateUser = (id, body) => api(`/api/users/${id}`, { method: 'PUT', body });
export const changeRole = (id, role) => api(`/api/users/${id}/role`, { method: 'PUT', body: { role } });
export const deactivateUser = (id) => api(`/api/users/${id}/deactivate`, { method: 'PUT' });
export const activateUser = (id) => api(`/api/users/${id}/activate`, { method: 'PUT' });
