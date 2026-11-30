import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Calendar, MapPin, Search, Users } from 'lucide-react';
import { categoriesApi, eventsApi } from '../api/endpoints';
import { StatusBadge } from '../components/StatusBadge';

export function BrowseEventsPage() {
  const [search, setSearch] = useState('');
  const [categoryId, setCategoryId] = useState<number | undefined>(undefined);
  const [page, setPage] = useState(1);

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: categoriesApi.list,
  });

  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['events', search, categoryId, page],
    queryFn: () => eventsApi.list({ search: search || undefined, categoryId, page, pageSize: 9 }),
  });

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Upcoming & Published Events</h1>
          <p className="text-sm text-slate-600 mt-0.5">Browse conferences, workshops, hackathons, and more</p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <div className="relative">
            <Search className="h-4 w-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPage(1);
              }}
              placeholder="Search events..."
              className="pl-9 pr-3 py-2 rounded-lg border border-slate-300 bg-white text-sm w-56 outline-none focus:ring-2 focus:ring-indigo-500"
            />
          </div>

          <select
            value={categoryId ?? ''}
            onChange={(e) => {
              setCategoryId(e.target.value ? Number(e.target.value) : undefined);
              setPage(1);
            }}
            className="px-3 py-2 rounded-lg border border-slate-300 bg-white text-sm outline-none focus:ring-2 focus:ring-indigo-500"
          >
            <option value="">All Categories</option>
            {categories?.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {isLoading && (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {[1, 2, 3].map((n) => (
            <div key={n} className="h-64 bg-white rounded-xl border border-slate-200 p-5 animate-pulse" />
          ))}
        </div>
      )}

      {isError && (
        <div className="p-6 bg-rose-50 border border-rose-200 rounded-xl text-rose-700 flex items-center justify-between">
          <span>Failed to load events.</span>
          <button onClick={() => refetch()} className="px-3 py-1.5 rounded-lg bg-rose-600 text-white text-sm">
            Retry
          </button>
        </div>
      )}

      {!isLoading && !isError && data?.items.length === 0 && (
        <div className="text-center py-16 bg-white rounded-xl border border-slate-200">
          <Calendar className="h-12 w-12 text-slate-300 mx-auto mb-3" />
          <p className="text-slate-600 font-medium">No events match your filters.</p>
        </div>
      )}

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
        {data?.items.map((ev) => {
          const pct = Math.min(100, Math.round((ev.confirmedCount / ev.capacity) * 100));
          return (
            <Link
              key={ev.id}
              to={`/events/${ev.id}`}
              className="group bg-white rounded-xl border border-slate-200 p-5 hover:shadow-md hover:border-indigo-200 transition-all flex flex-col justify-between"
            >
              <div>
                <div className="flex items-center justify-between gap-2 mb-3">
                  <span className="text-xs font-medium px-2.5 py-0.5 rounded-md bg-indigo-50 text-indigo-700">
                    {ev.categoryName}
                  </span>
                  {ev.myBookingStatus ? (
                    <StatusBadge status={ev.myBookingStatus} />
                  ) : (
                    <StatusBadge status={ev.status} />
                  )}
                </div>

                <h2 className="text-lg font-semibold text-slate-900 group-hover:text-indigo-600 transition-colors line-clamp-2">
                  {ev.title}
                </h2>
                <p className="text-sm text-slate-600 mt-1.5 line-clamp-2">{ev.description}</p>
              </div>

              <div className="mt-5 pt-4 border-t border-slate-100 space-y-2.5">
                <div className="flex items-center gap-2 text-xs text-slate-600">
                  <Calendar className="h-3.5 w-3.5 text-slate-400 shrink-0" />
                  <span>{new Date(ev.startDateTime).toLocaleString()}</span>
                </div>
                <div className="flex items-center gap-2 text-xs text-slate-600">
                  <MapPin className="h-3.5 w-3.5 text-slate-400 shrink-0" />
                  <span className="truncate">{ev.location}</span>
                </div>
                <div>
                  <div className="flex items-center justify-between text-xs mb-1">
                    <span className="flex items-center gap-1 text-slate-600">
                      <Users className="h-3.5 w-3.5 text-slate-400" />
                      {ev.confirmedCount} / {ev.capacity} booked
                    </span>
                    <span className={ev.remainingSeats === 0 ? 'text-amber-600 font-medium' : 'text-emerald-600 font-medium'}>
                      {ev.remainingSeats === 0 ? `Waitlist (${ev.waitlistCount})` : `${ev.remainingSeats} seats left`}
                    </span>
                  </div>
                  <div className="w-full h-1.5 bg-slate-100 rounded-full overflow-hidden">
                    <div
                      className={`h-full rounded-full ${ev.remainingSeats === 0 ? 'bg-amber-500' : 'bg-indigo-600'}`}
                      style={{ width: `${pct}%` }}
                    />
                  </div>
                </div>
              </div>
            </Link>
          );
        })}
      </div>

      {data && data.totalCount > data.pageSize && (
        <div className="flex justify-center gap-2 mt-8">
          <button
            disabled={page === 1}
            onClick={() => setPage((p) => p - 1)}
            className="px-3 py-1.5 rounded-lg border border-slate-300 bg-white text-sm disabled:opacity-50"
          >
            Previous
          </button>
          <span className="px-3 py-1.5 text-sm text-slate-600">
            Page {page} of {Math.ceil(data.totalCount / data.pageSize)}
          </span>
          <button
            disabled={page * data.pageSize >= data.totalCount}
            onClick={() => setPage((p) => p + 1)}
            className="px-3 py-1.5 rounded-lg border border-slate-300 bg-white text-sm disabled:opacity-50"
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
}
