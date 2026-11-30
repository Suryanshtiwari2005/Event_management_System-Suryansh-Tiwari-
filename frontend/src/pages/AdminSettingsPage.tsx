import { useState, useEffect } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { adminApi, categoriesApi } from '../api/endpoints';
import { extractErrorMessage } from '../api/client';

export function AdminSettingsPage() {
  const queryClient = useQueryClient();
  const [catName, setCatName] = useState('');
  const [catDesc, setCatDesc] = useState('');
  const [settingsState, setSettingsState] = useState<Record<string, string>>({});
  const [msg, setMsg] = useState('');
  const [error, setError] = useState('');

  const { data: categories } = useQuery({ queryKey: ['categories'], queryFn: categoriesApi.list });
  const { data: settings } = useQuery({ queryKey: ['adminSettings'], queryFn: adminApi.getSettings });

  useEffect(() => {
    if (settings) {
      const map: Record<string, string> = {};
      settings.forEach((s) => (map[s.key] = s.value));
      setSettingsState(map);
    }
  }, [settings]);

  const addCatMut = useMutation({
    mutationFn: () => categoriesApi.create({ name: catName, description: catDesc }),
    onSuccess: () => {
      setCatName('');
      setCatDesc('');
      setError('');
      queryClient.invalidateQueries({ queryKey: ['categories'] });
    },
    onError: (err) => setError(extractErrorMessage(err)),
  });

  const saveSettingsMut = useMutation({
    mutationFn: () =>
      adminApi.updateSettings(Object.entries(settingsState).map(([key, value]) => ({ key, value }))),
    onSuccess: () => {
      setMsg('Application settings saved.');
      setError('');
      queryClient.invalidateQueries({ queryKey: ['adminSettings'] });
    },
    onError: (err) => setError(extractErrorMessage(err)),
  });

  return (
    <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">
      <h1 className="text-2xl font-bold text-slate-900">Categories & Application Settings</h1>

      {msg && <div className="p-3 rounded-lg bg-emerald-50 text-emerald-700 text-sm">{msg}</div>}
      {error && <div className="p-3 rounded-lg bg-rose-50 text-rose-700 text-sm">{error}</div>}

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        {/* Categories */}
        <div className="bg-white rounded-xl border border-slate-200 p-6">
          <h2 className="text-lg font-semibold text-slate-900 mb-4">Event Categories</h2>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              addCatMut.mutate();
            }}
            className="space-y-3 mb-5"
          >
            <input
              required
              placeholder="New category name"
              value={catName}
              onChange={(e) => setCatName(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
            />
            <input
              placeholder="Description (optional)"
              value={catDesc}
              onChange={(e) => setCatDesc(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
            />
            <button
              type="submit"
              className="px-4 py-2 rounded-lg bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700"
            >
              Add Category
            </button>
          </form>

          <ul className="divide-y divide-slate-100">
            {categories?.map((c) => (
              <li key={c.id} className="py-2.5 flex items-center justify-between">
                <div>
                  <p className="text-sm font-medium text-slate-800">{c.name}</p>
                  {c.description && <p className="text-xs text-slate-500">{c.description}</p>}
                </div>
              </li>
            ))}
          </ul>
        </div>

        {/* App Settings */}
        <div className="bg-white rounded-xl border border-slate-200 p-6">
          <h2 className="text-lg font-semibold text-slate-900 mb-4">Global Configuration</h2>
          <div className="space-y-4">
            {settings?.map((s) => (
              <div key={s.key}>
                <label className="block text-sm font-medium text-slate-800">{s.key}</label>
                {s.description && <p className="text-xs text-slate-500 mb-1">{s.description}</p>}
                <input
                  value={settingsState[s.key] ?? ''}
                  onChange={(e) => setSettingsState({ ...settingsState, [s.key]: e.target.value })}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm"
                />
              </div>
            ))}
            <button
              onClick={() => saveSettingsMut.mutate()}
              className="px-4 py-2 rounded-lg bg-indigo-600 text-white text-sm font-medium hover:bg-indigo-700"
            >
              Save Settings
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
