import { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Bell, Calendar, LogOut, User, CheckCheck } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { notificationsApi } from '../api/endpoints';
import { StatusBadge } from './StatusBadge';

export function Navbar() {
  const { user, logout, hasRole } = useAuth();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [notifOpen, setNotifOpen] = useState(false);

  const { data: notifData } = useQuery({
    queryKey: ['notifications'],
    queryFn: () => notificationsApi.list(false),
    enabled: !!user,
    refetchInterval: 30000,
  });

  const markReadMut = useMutation({
    mutationFn: (id: string) => notificationsApi.markRead(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const markAllMut = useMutation({
    mutationFn: () => notificationsApi.markAllRead(),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  if (!user) return null;

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    `px-3 py-2 rounded-lg text-sm font-medium transition-colors ${
      isActive ? 'bg-indigo-50 text-indigo-700' : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
    }`;

  return (
    <header className="sticky top-0 z-30 bg-white border-b border-slate-200">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between gap-4">
        <div className="flex items-center gap-6">
          <Link to="/events" className="flex items-center gap-2 font-bold text-lg text-indigo-600">
            <Calendar className="h-6 w-6" />
            <span>XYZ Events</span>
          </Link>

          <nav className="hidden md:flex items-center gap-1">
            <NavLink to="/events" className={navLinkClass}>
              Browse Events
            </NavLink>
            <NavLink to="/my-bookings" className={navLinkClass}>
              My Bookings
            </NavLink>
            {hasRole('EventOrganiser', 'SuperAdmin') && (
              <>
                <NavLink to="/organiser/dashboard" className={navLinkClass}>
                  Organiser Dashboard
                </NavLink>
                <NavLink to="/organiser/events" className={navLinkClass}>
                  Manage Events
                </NavLink>
              </>
            )}
            {hasRole('SuperAdmin') && (
              <>
                <NavLink to="/admin/dashboard" className={navLinkClass}>
                  Admin Dashboard
                </NavLink>
                <NavLink to="/admin/users" className={navLinkClass}>
                  Users
                </NavLink>
                <NavLink to="/admin/settings" className={navLinkClass}>
                  Settings
                </NavLink>
              </>
            )}
          </nav>
        </div>

        <div className="flex items-center gap-3">
          <StatusBadge status={user.role} />

          {/* Notification Bell */}
          <div className="relative">
            <button
              onClick={() => setNotifOpen((o) => !o)}
              className="relative p-2 rounded-lg text-slate-600 hover:bg-slate-100"
              aria-label="Notifications"
            >
              <Bell className="h-5 w-5" />
              {(notifData?.unreadCount ?? 0) > 0 && (
                <span className="absolute -top-0.5 -right-0.5 h-5 min-w-5 px-1 rounded-full bg-rose-600 text-white text-xs flex items-center justify-center font-semibold">
                  {notifData!.unreadCount}
                </span>
              )}
            </button>

            {notifOpen && (
              <div className="absolute right-0 mt-2 w-80 sm:w-96 bg-white rounded-xl shadow-lg border border-slate-200 overflow-hidden z-50">
                <div className="px-4 py-3 border-b border-slate-100 flex items-center justify-between">
                  <span className="font-semibold text-sm text-slate-800">Notifications</span>
                  {(notifData?.unreadCount ?? 0) > 0 && (
                    <button
                      onClick={() => markAllMut.mutate()}
                      className="text-xs text-indigo-600 hover:underline flex items-center gap-1"
                    >
                      <CheckCheck className="h-3.5 w-3.5" /> Mark all read
                    </button>
                  )}
                </div>
                <div className="max-h-80 overflow-y-auto divide-y divide-slate-100">
                  {!notifData?.items.length ? (
                    <p className="p-4 text-sm text-slate-500 text-center">No notifications yet.</p>
                  ) : (
                    notifData.items.slice(0, 15).map((n) => (
                      <div
                        key={n.id}
                        onClick={() => {
                          if (!n.isRead) markReadMut.mutate(n.id);
                          if (n.eventId) {
                            setNotifOpen(false);
                            navigate(`/events/${n.eventId}`);
                          }
                        }}
                        className={`p-3 cursor-pointer hover:bg-slate-50 transition-colors ${
                          !n.isRead ? 'bg-indigo-50/50' : ''
                        }`}
                      >
                        <div className="flex items-start justify-between gap-2">
                          <p className="text-sm font-medium text-slate-800">{n.title}</p>
                          {!n.isRead && <span className="h-2 w-2 rounded-full bg-indigo-600 mt-1.5 shrink-0" />}
                        </div>
                        <p className="text-xs text-slate-600 mt-0.5">{n.message}</p>
                        <p className="text-[11px] text-slate-400 mt-1">
                          {new Date(n.createdAt).toLocaleString()}
                        </p>
                      </div>
                    ))
                  )}
                </div>
              </div>
            )}
          </div>

          <Link
            to="/profile"
            className="flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-sm text-slate-700 hover:bg-slate-100"
          >
            <User className="h-4 w-4" />
            <span className="hidden sm:inline max-w-[120px] truncate">{user.fullName}</span>
          </Link>

          <button
            onClick={handleLogout}
            className="p-2 rounded-lg text-slate-500 hover:text-rose-600 hover:bg-rose-50"
            title="Logout"
          >
            <LogOut className="h-5 w-5" />
          </button>
        </div>
      </div>
    </header>
  );
}
