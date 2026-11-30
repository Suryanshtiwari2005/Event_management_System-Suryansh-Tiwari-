import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Plus, Users, Edit, Trash2, CheckCircle, XCircle } from 'lucide-react';
import { categoriesApi, eventsApi } from '../api/endpoints';
import { extractErrorMessage } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';
import type { EventSummaryDto } from '../types';

export function ManageEventsPage() {
  const queryClient = useQueryClient();
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<EventSummaryDto | null>(null);
  const [error, setError] = useState('');

  const [form, setForm] = useState({
    title: '',
    description: '',
    categoryId: 1,
    location: '',
    startDateTime: '',
    endDateTime: '',
    capacity: 50,
  });

  const { data: categories } = useQuery({ queryKey: ['categories'], queryFn: categoriesApi.list });
  const { data, isLoading } = useQuery({
    queryKey: ['myOrganisedEvents'],
    queryFn: () => eventsApi.myOrganised(),
  });

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ['myOrganisedEvents'] });
    queryClient.invalidateQueries({ queryKey: ['events'] });
    queryClient.invalidateQueries({ queryKey: ['dashboardStats'] });
  };

  const saveMut = useMutation({
    mutationFn: () =>
      editing
        ? eventsApi.update(editing.id, {
            ...form,
            startDateTime: new Date(form.startDateTime).toISOString(),
            endDateTime: new Date(form.endDateTime).toISOString(),
          })
        : eventsApi.create({
            ...form,
            startDateTime: new Date(form.startDateTime).toISOString(),
            endDateTime: new Date(form.endDateTime).toISOString(),
          }),
    onSuccess: () => {
      setModalOpen(false);
      setEditing(null);
      setError('');
      refresh();
    },
    onError: (err) => setError(extractErrorMessage(err)),
  });

  const publishMut = useMutation({
    mutationFn: (id: string) => eventsApi.publish(id),
    onSuccess: refresh,
    onError: (err) => setError(extractErrorMessage(err)),
  });

  const cancelMut = useMutation({
    mutationFn: (id: string) => eventsApi.cancel(id, 'Cancelled by organiser'),
    onSuccess: refresh,
    onError: (err) => setError(extractErrorMessage(err)),
  });

  const deleteMut = useMutation({
    mutationFn: (id: string) => eventsApi.remove(id),
    onSuccess: refresh,
    onError: (err) => setError(extractErrorMessage(err)),
  });

  const openCreate = () => {
    setEditing(null);
    setError('');
    setForm({
      title: '',
      description: '',
      categoryId: categories?.[0]?.id ?? 1,
      location: '',
      startDateTime: '',
      endDateTime: '',
      capacity: 50,
    });
    setModalOpen(true);
  };

  const openEdit = (ev: EventSummaryDto) => {
    setEditing(ev);
    setError('');
    setForm({
      title: ev.title,
      description: ev.description,
      categoryId: ev.categoryId,
      location: ev.location,
      startDateTime: ev.startDateTime.slice(0, 16),
      endDateTime: ev.endDateTime.slice(0, 16),
      capacity: ev.capacity,
    });
    setModalOpen(true);
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Manage Events</h1>
          <p className="text-sm text-slate-600">Create, edit, publish, and track participant capacity</p>
        </div>
        <button
          onClick={openCreate}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700"
        >
          <Plus className="h-4 w-4" /> Create Event
        </button>
      </div>

      {error && !modalOpen && (
        <div className="mb-4 p-3 rounded-lg bg-rose-50 text-rose-700 text-sm">{error}</div>
      )}

      <div className="bg-white rounded-xl border border-slate-200 overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-sm text-slate-500">Loading events...</div>
        ) : !data?.items.length ? (
          <div className="p-12 text-center">
            <p className="text-slate-600 mb-3">You haven't created any events yet.</p>
            <button onClick={openCreate} className="px-4 py-2 rounded-lg bg-indigo-600 text-white text-sm font-medium">
              Create First Event
            </button>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead className="bg-slate-50 text-slate-600 border-b border-slate-200">
                <tr>
                  <th className="px-4 py-3 font-medium">Title</th>
                  <th className="px-4 py-3 font-medium">Category</th>
                  <th className="px-4 py-3 font-medium">Start</th>
                  <th className="px-4 py-3 font-medium">Bookings</th>
                  <th className="px-4 py-3 font-medium">Status</th>
                  <th className="px-4 py-3 font-medium text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {data.items.map((ev) => (
                  <tr key={ev.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 font-medium text-slate-900">{ev.title}</td>
                    <td className="px-4 py-3 text-slate-600">{ev.categoryName}</td>
                    <td className="px-4 py-3 text-slate-600">{new Date(ev.startDateTime).toLocaleString()}</td>
                    <td className="px-4 py-3">
                      <span className="font-medium text-indigo-600">{ev.confirmedCount}</span> / {ev.capacity}
                      {ev.waitlistCount > 0 && (
                        <span className="ml-1.5 text-xs text-amber-600">(+{ev.waitlistCount} wait)</span>
                      )}
                    </td>
                    <td className="px-4 py-3"><StatusBadge status={ev.status} /></td>
                    <td className="px-4 py-3 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <Link
                          to={`/organiser/events/${ev.id}/bookings`}
                          className="p-1.5 rounded-md text-slate-600 hover:bg-slate-100"
                          title="Participants"
                        >
                          <Users className="h-4 w-4" />
                        </Link>
                        {ev.status !== 'Cancelled' && (
                          <button
                            onClick={() => openEdit(ev)}
                            className="p-1.5 rounded-md text-slate-600 hover:bg-slate-100"
                            title="Edit"
                          >
                            <Edit className="h-4 w-4" />
                          </button>
                        )}
                        {ev.status === 'Draft' && (
                          <>
                            <button
                              onClick={() => publishMut.mutate(ev.id)}
                              className="p-1.5 rounded-md text-emerald-600 hover:bg-emerald-50"
                              title="Publish"
                            >
                              <CheckCircle className="h-4 w-4" />
                            </button>
                            <button
                              onClick={() => deleteMut.mutate(ev.id)}
                              className="p-1.5 rounded-md text-rose-600 hover:bg-rose-50"
                              title="Delete Draft"
                            >
                              <Trash2 className="h-4 w-4" />
                            </button>
                          </>
                        )}
                        {ev.status === 'Published' && (
                          <button
                            onClick={() => cancelMut.mutate(ev.id)}
                            className="p-1.5 rounded-md text-rose-600 hover:bg-rose-50"
                            title="Cancel Event"
                          >
                            <XCircle className="h-4 w-4" />
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Create / Edit Modal */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 bg-black/40 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl max-w-lg w-full p-6 shadow-xl max-h-[90vh] overflow-y-auto">
            <h2 className="text-lg font-bold text-slate-900 mb-4">
              {editing ? 'Edit Event' : 'Create New Event'}
            </h2>
            {error && <div className="mb-3 p-3 rounded-lg bg-rose-50 text-rose-700 text-sm">{error}</div>}
            <form
              onSubmit={(e) => {
                e.preventDefault();
                saveMut.mutate();
              }}
              className="space-y-4"
            >
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">Title</label>
                <input
                  required
                  value={form.title}
                  onChange={(e) => setForm({ ...form, title: e.target.value })}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-700 mb-1">Category</label>
                  <select
                    value={form.categoryId}
                    onChange={(e) => setForm({ ...form, categoryId: Number(e.target.value) })}
                    className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                  >
                    {categories?.map((c) => (
                      <option key={c.id} value={c.id}>{c.name}</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-700 mb-1">Capacity</label>
                  <input
                    type="number"
                    min={1}
                    required
                    value={form.capacity}
                    onChange={(e) => setForm({ ...form, capacity: Number(e.target.value) })}
                    className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                  />
                </div>
              </div>
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">Location</label>
                <input
                  required
                  value={form.location}
                  onChange={(e) => setForm({ ...form, location: e.target.value })}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-700 mb-1">Start Date & Time</label>
                  <input
                    type="datetime-local"
                    required
                    value={form.startDateTime}
                    onChange={(e) => setForm({ ...form, startDateTime: e.target.value })}
                    className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-700 mb-1">End Date & Time</label>
                  <input
                    type="datetime-local"
                    required
                    value={form.endDateTime}
                    onChange={(e) => setForm({ ...form, endDateTime: e.target.value })}
                    className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                  />
                </div>
              </div>
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">Description</label>
                <textarea
                  rows={3}
                  required
                  value={form.description}
                  onChange={(e) => setForm({ ...form, description: e.target.value })}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
                  className="px-4 py-2 rounded-lg border border-slate-300 text-sm"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={saveMut.isPending}
                  className="px-4 py-2 rounded-lg bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700 disabled:opacity-50"
                >
                  {saveMut.isPending ? 'Saving...' : 'Save Event'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
