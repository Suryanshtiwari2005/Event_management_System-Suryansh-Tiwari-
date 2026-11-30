import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { bookingsApi } from '../api/endpoints';
import { extractErrorMessage } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';

export function MyBookingsPage() {
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [error, setError] = useState('');
  const queryClient = useQueryClient();

  const { data, isLoading } = useQuery({
    queryKey: ['myBookings', statusFilter],
    queryFn: () => bookingsApi.myBookings({ status: statusFilter || undefined }),
  });

  const cancelMut = useMutation({
    mutationFn: (bookingId: string) => bookingsApi.cancel(bookingId),
    onSuccess: () => {
      setError('');
      queryClient.invalidateQueries({ queryKey: ['myBookings'] });
      queryClient.invalidateQueries({ queryKey: ['events'] });
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
    },
    onError: (err) => setError(extractErrorMessage(err)),
  });

  const tabs = [
    { label: 'All', value: '' },
    { label: 'Confirmed', value: 'Confirmed' },
    { label: 'Waitlisted', value: 'Waitlisted' },
    { label: 'Cancelled', value: 'Cancelled' },
  ];

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">My Booking History</h1>
          <p className="text-sm text-slate-600">Track your confirmed seats, waitlist positions, and past events</p>
        </div>
        <div className="flex gap-1 bg-slate-100 p-1 rounded-lg">
          {tabs.map((t) => (
            <button
              key={t.label}
              onClick={() => setStatusFilter(t.value)}
              className={`px-3 py-1.5 rounded-md text-xs font-medium transition-colors ${
                statusFilter === t.value ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              {t.label}
            </button>
          ))}
        </div>
      </div>

      {error && <div className="mb-4 p-3 rounded-lg bg-rose-50 text-rose-700 text-sm">{error}</div>}

      <div className="bg-white rounded-xl border border-slate-200 overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-slate-500 text-sm">Loading bookings...</div>
        ) : !data?.items.length ? (
          <div className="p-12 text-center">
            <p className="text-slate-600 mb-3">No bookings found.</p>
            <Link to="/events" className="px-4 py-2 rounded-lg bg-indigo-600 text-white text-sm font-medium">
              Browse Events
            </Link>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-slate-50 text-slate-600 border-b border-slate-200">
                <tr>
                  <th className="px-4 py-3 font-medium">Event</th>
                  <th className="px-4 py-3 font-medium">Schedule</th>
                  <th className="px-4 py-3 font-medium">Location</th>
                  <th className="px-4 py-3 font-medium">Booking Status</th>
                  <th className="px-4 py-3 font-medium">Booked On</th>
                  <th className="px-4 py-3 font-medium text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.items.map((b) => (
                  <tr key={b.bookingId} className="hover:bg-slate-50">
                    <td className="px-4 py-3">
                      <Link to={`/events/${b.eventId}`} className="font-medium text-indigo-600 hover:underline">
                        {b.eventTitle}
                      </Link>
                      <div className="text-xs text-slate-500">{b.categoryName}</div>
                    </td>
                    <td className="px-4 py-3 text-slate-600">{new Date(b.startDateTime).toLocaleString()}</td>
                    <td className="px-4 py-3 text-slate-600">{b.location}</td>
                    <td className="px-4 py-3">
                      <StatusBadge status={b.status} />
                      {b.waitlistPosition && (
                        <span className="ml-1.5 text-xs text-amber-700 font-medium">#{b.waitlistPosition}</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-slate-500 text-xs">{new Date(b.bookedAt).toLocaleDateString()}</td>
                    <td className="px-4 py-3 text-right">
                      {b.status !== 'Cancelled' && (
                        <button
                          disabled={cancelMut.isPending}
                          onClick={() => cancelMut.mutate(b.bookingId)}
                          className="text-xs px-3 py-1 rounded-md border border-rose-200 text-rose-700 hover:bg-rose-50"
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
