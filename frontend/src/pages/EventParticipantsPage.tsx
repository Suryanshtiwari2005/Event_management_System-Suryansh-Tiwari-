import { useParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft } from 'lucide-react';
import { bookingsApi, eventsApi } from '../api/endpoints';
import { StatusBadge } from '../components/StatusBadge';

export function EventParticipantsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const { data: ev } = useQuery({
    queryKey: ['event', id],
    queryFn: () => eventsApi.getById(id!),
    enabled: !!id,
  });

  const { data, isLoading } = useQuery({
    queryKey: ['eventBookings', id],
    queryFn: () => bookingsApi.eventBookings(id!),
    enabled: !!id,
  });

  const attendanceMut = useMutation({
    mutationFn: ({ bookingId, attended }: { bookingId: string; attended: boolean }) =>
      bookingsApi.markAttendance(bookingId, attended),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['eventBookings', id] }),
  });

  const cancelMut = useMutation({
    mutationFn: (bookingId: string) => bookingsApi.cancel(bookingId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['eventBookings', id] });
      queryClient.invalidateQueries({ queryKey: ['event', id] });
    },
  });

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <button onClick={() => navigate(-1)} className="inline-flex items-center gap-1.5 text-sm text-slate-600 mb-4">
        <ArrowLeft className="h-4 w-4" /> Back to Events
      </button>

      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2 mb-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">{ev?.title ?? 'Event Participants'}</h1>
          <p className="text-sm text-slate-600">
            Confirmed: {data?.confirmedCount ?? 0} / {data?.capacity ?? 0} • Waitlisted: {data?.waitlistCount ?? 0}
          </p>
        </div>
      </div>

      <div className="bg-white rounded-xl border border-slate-200 overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-sm text-slate-500">Loading participants...</div>
        ) : !data?.items.length ? (
          <div className="p-10 text-center text-sm text-slate-500">No participants registered yet.</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-slate-50 text-slate-600 border-b border-slate-200">
                <tr>
                  <th className="px-4 py-3 font-medium">Participant</th>
                  <th className="px-4 py-3 font-medium">Department</th>
                  <th className="px-4 py-3 font-medium">Status</th>
                  <th className="px-4 py-3 font-medium">Booked At</th>
                  <th className="px-4 py-3 font-medium text-center">Attended</th>
                  <th className="px-4 py-3 font-medium text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.items.map((p) => (
                  <tr key={p.bookingId} className="hover:bg-slate-50">
                    <td className="px-4 py-3">
                      <div className="font-medium text-slate-900">{p.fullName}</div>
                      <div className="text-xs text-slate-500">{p.email}</div>
                    </td>
                    <td className="px-4 py-3 text-slate-600">{p.department || '—'}</td>
                    <td className="px-4 py-3">
                      <StatusBadge status={p.status} />
                      {p.waitlistPosition && (
                        <span className="ml-1.5 text-xs text-amber-700 font-medium">#{p.waitlistPosition}</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-xs text-slate-500">{new Date(p.bookedAt).toLocaleString()}</td>
                    <td className="px-4 py-3 text-center">
                      {p.status === 'Confirmed' && (
                        <input
                          type="checkbox"
                          checked={p.attended}
                          onChange={(e) =>
                            attendanceMut.mutate({ bookingId: p.bookingId, attended: e.target.checked })
                          }
                          className="h-4 w-4 rounded border-slate-300 text-indigo-600"
                        />
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">
                      {p.status !== 'Cancelled' && (
                        <button
                          onClick={() => cancelMut.mutate(p.bookingId)}
                          className="text-xs px-2.5 py-1 rounded border border-rose-200 text-rose-700 hover:bg-rose-50"
                        >
                          Cancel
                        </button>
                      )}
                    </td>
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
