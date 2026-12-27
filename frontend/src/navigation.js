// Sidebar items per role. Icon names are drawn in components/Icon.jsx.
// To add a page: add an item here and a <Route> in App.jsx.
export const NAV = {
  Student: [
    { to: '/student/exams', label: 'My exams', icon: 'file' },
    { to: '/student/results', label: 'My results', icon: 'chart' },
  ],
  Instructor: [
    { to: '/instructor/exams', label: 'My exams', icon: 'file' },
    { to: '/instructor/monitor', label: 'Monitor activity', icon: 'eye' },
    { to: '/instructor/results', label: 'Results and reports', icon: 'chart' },
  ],
  Administrator: [
    { to: '/admin/users', label: 'User accounts', icon: 'users' },
    { to: '/admin/monitoring', label: 'System monitoring', icon: 'pulse' },
  ],
};
