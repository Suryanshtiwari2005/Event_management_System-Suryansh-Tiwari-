import { useQuery } from '@tanstack/react-query';
import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, Legend } from 'recharts';
import { Calendar, CheckCircle2, Clock, Download, Users } from 'lucide-react';
import { reportsApi } from '../api/endpoints';
import { StatusBadge } from '../components/StatusBadge';

export function DashboardPage({ isAdmin = false }: { isAdmin?: boolean }) {
  const { data: stats, isLoading: statsLoading } = useQuery({
    queryKey: ['dashboardStats', isAdmin],
    queryFn: reportsApi.dashboard,
  });

  const { data: rows, isLoading: rowsLoading } = useQuery({
    queryKey: ['attendanceReport', isAdmin],
    queryFn: () => reportsApi.attendance(),
  });

  const exportCsv = () => {
    if (!rows?.length) return;
    const headers = ['Title', 'Category', 'StartDate', 'Status', 'Capacity', 'Confirmed', 'Waitlisted', 'Cancelled', 'Attended', 'Occupancy%'];
    const csvRows = [
      headers.join(','),
      ...rows.map((r) =>
        [
          `"${r.title.replace(/"/g, '""')}"`,
          `"${r.categoryName}"`,
          r.startDateTime,
          r.status,
          r.capacity,
          r.confirmedCount,
          r.waitlistCount,
          r.cancelledCount,
          r.attendedCount,
          r.occupancyPercent,
        ].join(',')
      ),
    ];
    const blob = new Blob([csvRows.join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `xyz-events-report-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">
            {isAdmin ? 'Super Admin Analytics Dashboard' : 'Organiser Dashboard'}
          </h1>
          <p className="text-sm text-slate-600">
            {isAdmin ? 'Organization-wide event performance, capacity, and attendance' : 'Overview of your events, bookings, and occupancy'}
          </p>
        </div>
        <button
          onClick={exportCsv}
          disabled={!rows?.length}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-white border border-slate-300 text-slate-700 text-sm font-medium hover:bg-slate-50 disabled:opacity-50"
        >
          <Download className="h-4 w-4" /> Export CSV
        </button>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <KpiCard
          title="Total Events"
          value={statsLoading ? '...' : String(stats?.totalEvents ?? 0)}
          sub={`${stats?.publishedEvents ?? 0} published • ${stats?.upcomingEvents ?? 0} upcoming`}
          icon={<Calendar className="h-5 w-5 text-indigo-600" />}
        />
        <KpiCard
          title="Confirmed Bookings"
          value={statsLoading ? '...' : String(stats?.totalConfirmedBookings ?? 0)}
          sub={`${stats?.totalWaitlisted ?? 0} currently waitlisted`}
          icon={<CheckCircle2 className="h-5 w-5 text-emerald-600" />}
        />
        <KpiCard
          title="Avg. Occupancy"
          value={statsLoading ? '...' : `${stats?.averageOccupancyPercent ?? 0}%`}
          sub="Across published events"
          icon={<Clock className="h-5 w-5 text-amber-600" />}
        />
        <KpiCard
          title={isAdmin ? 'Total Users' : 'Unique Participants'}
          value={statsLoading ? '...' : String(stats?.totalParticipants ?? 0)}
          sub={isAdmin ? 'Registered accounts' : 'Confirmed across your events'}
          icon={<Users className="h-5 w-5 text-blue-600" />}
        />
      </div>

      {/* Chart */}
      {rows && rows.length > 0 && (
        <div className="bg-white rounded-xl border border-slate-200 p-6">
          <h2 className="text-base font-semibold text-slate-900 mb-4">Capacity vs Confirmed vs Attended</h2>
          <div className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={rows.slice(0, 8)}>
                <XAxis dataKey="title" tick={{ fontSize: 11 }} />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="capacity" name="Capacity" fill="#cbd5e1" radius={[4, 4, 0, 0]} />
                <Bar dataKey="confirmedCount" name="Confirmed" fill="#4f46e5" radius={[4, 4, 0, 0]} />
                <Bar dataKey="attendedCount" name="Attended" fill="#10b981" radius={[4, 4, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>
      )}

      {/* Attendance Report Table */}
      <div className="bg-white rounded-xl border border-slate-200 overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200">
          <h2 className="text-base font-semibold text-slate-900">Event Attendance & Capacity Report</h2>
        </div>
        {rowsLoading ? (
          <div className="p-8 text-center text-sm text-slate-500">Loading report...</div>
        ) : !rows?.length ? (
          <div className="p-8 text-center text-sm text-slate-500">No events found for reporting.</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-slate-50 text-slate-600 border-b border-slate-200">
                <tr>
                  <th className="px-4 py-3 font-medium">Event</th>
                  <th className="px-4 py-3 font-medium">Category</th>
                  <th className="px-4 py-3 font-medium">Status</th>
                  <th className="px-4 py-3 font-medium text-right">Capacity</th>
                  <th className="px-4 py-3 font-medium text-right">Confirmed</th>
                  <th className="px-4 py-3 font-medium text-right">Waitlist</th>
                  <th className="px-4 py-3 font-medium text-right">Attended</th>
                  <th className="px-4 py-3 font-medium text-right">Occupancy</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {rows.map((r) => (
                  <tr key={r.eventId} className="hover:bg-slate-50">
                    <td className="px-4 py-3 font-medium text-slate-900">{r.title}</td>
                    <td className="px-4 py-3 text-slate-600">{r.categoryName}</td>
                    <td className="px-4 py-3"><StatusBadge status={r.status} /></td>
                    <td className="px-4 py-3 text-right">{r.capacity}</td>
                    <td className="px-4 py-3 text-right font-medium text-indigo-600">{r.confirmedCount}</td>
                    <td className="px-4 py-3 text-right text-amber-600">{r.waitlistCount}</td>
                    <td className="px-4 py-3 text-right text-emerald-600">{r.attendedCount}</td>
                    <td className="px-4 py-3 text-right font-medium">{r.occupancyPercent}%</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

function KpiCard({ title, value, sub, icon }: { title: string; value: string; sub: string; icon: React.ReactNode }) {
  return (
    <div className="bg-white rounded-xl border border-slate-200 p-5">
      <div className="flex items-center justify-between mb-2">
        <span className="text-sm font-medium text-slate-600">{title}</span>
        {icon}
      </div>
      <div className="text-2xl font-bold text-slate-900">{value}</div>
      <div className="text-xs text-slate-500 mt-1">{sub}</div>
    </div>
  );
}
