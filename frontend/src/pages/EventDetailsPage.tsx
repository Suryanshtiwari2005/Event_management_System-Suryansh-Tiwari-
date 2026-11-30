import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Calendar, MapPin, User, Users } from 'lucide-react';
import { bookingsApi, eventsApi } from '../api/endpoints';
import { extractErrorMessage } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';

export function EventDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const { data: ev, isLoading, isError } = useQuery({
    queryKey: ['event', id],
    queryFn: () => eventsApi.getById(id!),
    enabled: !!id,
  });

  const bookMut = useMutation({
    mutationFn: () => bookingsApi.book(id!),
    onSuccess: (res) => {
      setFeedback({
        type: 'success',
        text:
          res.status === 'Confirmed'
            ? 'Your seat is confirmed!'
            : `Event is full. You have been added to the waitlist (#${res.waitlistPosition}).`,
      });
      queryClient.invalidateQueries({ queryKey: ['event', id] });
      queryClient.invalidateQueries({ queryKey: ['events'] });
      queryClient.invalidateQueries({ queryKey: ['myBookings'] });
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
    },
    onError: (err) => setFeedback({ type: 'error', text: extractErrorMessage(err) }),
  });

  const cancelMut = useMutation({
    mutationFn: (bookingId: string) => bookingsApi.cancel(bookingId),
    onSuccess: () => {
      setFeedback({ type: 'success', text: 'Your booking has been cancelled.' });
      queryClient.invalidateQueries({ queryKey: ['event', id] });
      queryClient.invalidateQueries({ queryKey: ['events'] });
      queryClient.invalidateQueries({ queryKey: ['myBookings'] });
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
    },
    onError: (err) => setFeedback({ type: 'error', text: extractErrorMessage(err) }),
  });

  if (isLoading) {
    return (
      <div className="max-w-4xl mx-auto px-4 py-8">
        <div className="h-80 bg-white rounded-2xl border border-slate-200 animate-pulse" />
      </div>
    );
  }

  if (isError || !ev) {
    return (
      <div className="max-w-4xl mx-auto px-4 py-8">
        <div className="p-6 bg-rose-50 border border-rose-200 rounded-xl text-rose-700">
          Event not found or unavailable.
        </div>
      </div>
    );
  }

  const pct = Math.min(100, Math.round((ev.confirmedCount / ev.capacity) * 100));
  const isPast = new Date(ev.endDateTime) <= new Date();

  return (
    <div className="max-w-4xl mx-auto px-4 py-8">
      <button
        onClick={() => navigate(-1)}
        className="inline-flex items-center gap-1.5 text-sm text-slate-600 hover:text-slate-900 mb-4"
      >
        <ArrowLeft className="h-4 w-4" /> Back
      </button>

      {feedback && (
        <div
          className={`mb-4 p-4 rounded-xl border text-sm ${
            feedback.type === 'success'
              ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
              : 'bg-rose-50 border-rose-200 text-rose-700'
          }`}
        >
          {feedback.text}
        </div>
      )}

      <div className="bg-white rounded-2xl border border-slate-200 p-6 sm:p-8 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
          <span className="text-xs font-semibold px-3 py-1 rounded-full bg-indigo-50 text-indigo-700">
            {ev.categoryName}
          </span>
          <StatusBadge status={ev.status} />
        </div>

        <h1 className="text-2xl sm:text-3xl font-bold text-slate-900">{ev.title}</h1>

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 my-6 p-4 bg-slate-50 rounded-xl border border-slate-100">
          <div className="flex items-start gap-2.5">
            <Calendar className="h-5 w-5 text-indigo-600 shrink-0 mt-0.5" />
            <div className="text-sm">
              <p className="font-medium text-slate-800">Schedule</p>
              <p className="text-slate-600">{new Date(ev.startDateTime).toLocaleString()}</p>
              <p className="text-slate-500 text-xs">to {new Date(ev.endDateTime).toLocaleString()}</p>
            </div>
          </div>

          <div className="flex items-start gap-2.5">
            <MapPin className="h-5 w-5 text-indigo-600 shrink-0 mt-0.5" />
            <div className="text-sm">
              <p className="font-medium text-slate-800">Location</p>
              <p className="text-slate-600">{ev.location}</p>
            </div>
          </div>

          <div className="flex items-start gap-2.5">
            <User className="h-5 w-5 text-indigo-600 shrink-0 mt-0.5" />
            <div className="text-sm">
              <p className="font-medium text-slate-800">Organiser</p>
              <p className="text-slate-600">{ev.organiserName}</p>
            </div>
          </div>
        </div>

        <div className="prose prose-slate max-w-none mb-8">
          <h3 className="text-base font-semibold text-slate-900 mb-2">About this event</h3>
          <p className="text-slate-700 whitespace-pre-line">{ev.description}</p>
        </div>

        <div className="border-t border-slate-200 pt-6 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div className="flex-1 max-w-sm">
            <div className="flex items-center justify-between text-sm mb-1.5">
              <span className="flex items-center gap-1.5 font-medium text-slate-700">
                <Users className="h-4 w-4 text-slate-400" />
                {ev.confirmedCount} / {ev.capacity} Confirmed
              </span>
              <span className="text-xs text-slate-500">
                {ev.remainingSeats > 0 ? `${ev.remainingSeats} seats left` : `${ev.waitlistCount} on waitlist`}
              </span>
            </div>
            <div className="w-full h-2 bg-slate-100 rounded-full overflow-hidden">
              <div
                className={`h-full rounded-full ${ev.remainingSeats === 0 ? 'bg-amber-500' : 'bg-indigo-600'}`}
                style={{ width: `${pct}%` }}
              />
            </div>
          </div>

          <div className="flex items-center gap-3">
            {ev.myBookingId && ev.myBookingStatus !== 'Cancelled' ? (
              <div className="flex items-center gap-3">
                <span className="text-sm font-medium text-slate-700">
                  Status: <StatusBadge status={ev.myBookingStatus!} />
                  {ev.myWaitlistPosition ? ` (#${ev.myWaitlistPosition})` : ''}
                </span>
                <button
                  disabled={cancelMut.isPending}
                  onClick={() => cancelMut.mutate(ev.myBookingId!)}
                  className="px-4 py-2 rounded-lg border border-rose-300 text-rose-700 hover:bg-rose-50 text-sm font-medium disabled:opacity-50"
                >
                  {cancelMut.isPending ? 'Cancelling...' : 'Cancel Booking'}
                </button>
              </div>
            ) : (
              <button
                disabled={ev.status !== 'Published' || isPast || bookMut.isPending}
                onClick={() => bookMut.mutate()}
                className={`px-6 py-2.5 rounded-lg text-white text-sm font-medium disabled:opacity-50 transition-colors ${
                  ev.remainingSeats === 0
                    ? 'bg-amber-600 hover:bg-amber-700'
                    : 'bg-indigo-600 hover:bg-indigo-700'
                }`}
              >
                {bookMut.isPending
                  ? 'Processing...'
                  : ev.status !== 'Published'
                  ? 'Not Open'
                  : isPast
                  ? 'Event Ended'
                  : ev.remainingSeats === 0
                  ? 'Join Waitlist'
                  : 'Register / Book Seat'}
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
