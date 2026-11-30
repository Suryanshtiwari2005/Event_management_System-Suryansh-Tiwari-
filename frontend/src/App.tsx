import { BrowserRouter, Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { AuthProvider } from './context/AuthContext';
import { RoleGuard } from './components/RoleGuard';
import { Navbar } from './components/Navbar';
import { LoginPage, RegisterPage, ForgotPasswordPage, UnauthorizedPage } from './pages/AuthPages';
import { BrowseEventsPage } from './pages/BrowseEventsPage';
import { EventDetailsPage } from './pages/EventDetailsPage';
import { MyBookingsPage } from './pages/MyBookingsPage';
import { ProfilePage } from './pages/ProfilePage';
import { DashboardPage } from './pages/DashboardPage';
import { ManageEventsPage } from './pages/ManageEventsPage';
import { EventParticipantsPage } from './pages/EventParticipantsPage';
import { AdminUsersPage } from './pages/AdminUsersPage';
import { AdminSettingsPage } from './pages/AdminSettingsPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 15000,
      retry: 1,
    },
  },
});

function AppLayout() {
  return (
    <div className="min-h-screen flex flex-col bg-slate-50">
      <Navbar />
      <main className="flex-1">
        <Outlet />
      </main>
    </div>
  );
}

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/forgot-password" element={<ForgotPasswordPage />} />
            <Route path="/unauthorized" element={<UnauthorizedPage />} />

            <Route element={<RoleGuard />}>
              <Route element={<AppLayout />}>
                <Route path="/events" element={<BrowseEventsPage />} />
                <Route path="/events/:id" element={<EventDetailsPage />} />
                <Route path="/my-bookings" element={<MyBookingsPage />} />
                <Route path="/profile" element={<ProfilePage />} />

                <Route element={<RoleGuard allowedRoles={['EventOrganiser', 'SuperAdmin']} />}>
                  <Route path="/organiser/dashboard" element={<DashboardPage isAdmin={false} />} />
                  <Route path="/organiser/events" element={<ManageEventsPage />} />
                  <Route path="/organiser/events/:id/bookings" element={<EventParticipantsPage />} />
                </Route>

                <Route element={<RoleGuard allowedRoles={['SuperAdmin']} />}>
                  <Route path="/admin/dashboard" element={<DashboardPage isAdmin={true} />} />
                  <Route path="/admin/users" element={<AdminUsersPage />} />
                  <Route path="/admin/settings" element={<AdminSettingsPage />} />
                </Route>
              </Route>
            </Route>

            <Route path="*" element={<Navigate to="/events" replace />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  );
}

export default App;
