import { Navigate, Route, Routes } from 'react-router-dom';
import { ROLE_HOME, useAuth } from './auth/AuthContext.jsx';
import ProtectedRoute from './auth/ProtectedRoute.jsx';
import AppLayout from './components/AppLayout.jsx';
import AccessDeniedPage from './pages/AccessDeniedPage.jsx';
import LoginPage from './pages/LoginPage.jsx';
import NotFoundPage from './pages/NotFoundPage.jsx';
import StudentExams from './pages/student/StudentExams.jsx';
import ExamInstructions from './pages/student/ExamInstructions.jsx';
import ExamTaking from './pages/student/ExamTaking.jsx';
import ExamSubmitted from './pages/student/ExamSubmitted.jsx';
import StudentResults from './pages/student/StudentResults.jsx';
import InstructorExams from './pages/instructor/InstructorExams.jsx';
import ExamForm from './pages/instructor/ExamForm.jsx';
import ExamQuestions from './pages/instructor/ExamQuestions.jsx';
import MonitorActivity from './pages/instructor/MonitorActivity.jsx';
import ResultsReports from './pages/instructor/ResultsReports.jsx';
import UserAccounts from './pages/admin/UserAccounts.jsx';
import UserForm from './pages/admin/UserForm.jsx';
import SystemMonitoring from './pages/admin/SystemMonitoring.jsx';

// "/" sends each visitor to the right place: login, or the home page of their role.
function Home() {
  const { user, loading } = useAuth();
  if (loading) return null;
  return <Navigate to={user ? ROLE_HOME[user.role] : '/login'} replace />;
}

/**
 * All routes live here. To add a page: create it under src/pages/<role>/, add a <Route> inside the
 * matching role block below, and add a sidebar item in src/navigation.js.
 */
export default function App() {
  return (
    <Routes>
      <Route path="/" element={<Home />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/access-denied" element={<AccessDeniedPage />} />

      <Route element={<ProtectedRoute roles={['Student']} />}>
        {/* Exam mode: the exam page has no sidebar, so it sits outside AppLayout. */}
        <Route path="/student/attempts/:id" element={<ExamTaking />} />
        <Route element={<AppLayout />}>
          <Route path="/student/exams" element={<StudentExams />} />
          <Route path="/student/exams/:id" element={<ExamInstructions />} />
          <Route path="/student/attempts/:id/submitted" element={<ExamSubmitted />} />
          <Route path="/student/results" element={<StudentResults />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute roles={['Instructor']} />}>
        <Route element={<AppLayout />}>
          <Route path="/instructor/exams" element={<InstructorExams />} />
          <Route path="/instructor/exams/new" element={<ExamForm />} />
          <Route path="/instructor/exams/:id" element={<ExamForm />} />
          <Route path="/instructor/exams/:id/questions" element={<ExamQuestions />} />
          <Route path="/instructor/monitor" element={<MonitorActivity />} />
          <Route path="/instructor/results" element={<ResultsReports />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute roles={['Administrator']} />}>
        <Route element={<AppLayout />}>
          <Route path="/admin/users" element={<UserAccounts />} />
          <Route path="/admin/users/new" element={<UserForm />} />
          <Route path="/admin/users/:id/edit" element={<UserForm />} />
          <Route path="/admin/monitoring" element={<SystemMonitoring />} />
        </Route>
      </Route>

      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  );
}
