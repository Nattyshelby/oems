import { Outlet } from 'react-router-dom';
import Sidebar from './Sidebar.jsx';

/** Shell for every signed-in page: role sidebar on the left, the page on the right. */
export default function AppLayout() {
  return (
    <div className="app">
      <Sidebar />
      <main className="main" id="content">
        <Outlet />
      </main>
    </div>
  );
}
