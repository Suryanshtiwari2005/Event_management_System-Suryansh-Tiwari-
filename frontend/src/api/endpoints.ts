import { apiClient } from './client';
import type {
  AppSettingDto,
  AttendanceReportRowDto,
  AuthResponseDto,
  CategoryDto,
  DashboardStatsDto,
  EventBookingsResponseDto,
  EventSummaryDto,
  MyBookingDto,
  NotificationsResponseDto,
  PagedResult,
  UserDto,
  UserRole,
} from '../types';

export const authApi = {
  login: (data: { email: string; password: string }) =>
    apiClient.post<AuthResponseDto>('/auth/login', data).then((r) => r.data),
  register: (data: { fullName: string; email: string; password: string; phoneNumber?: string; department?: string }) =>
    apiClient.post('/auth/register', data).then((r) => r.data),
  logout: (refreshToken: string) =>
    apiClient.post('/auth/logout', { refreshToken }),
  forgotPassword: (email: string) =>
    apiClient.post<{ message: string; resetToken?: string }>('/auth/forgot-password', { email }).then((r) => r.data),
  resetPassword: (data: { email: string; token: string; newPassword: string }) =>
    apiClient.post<{ message: string }>('/auth/reset-password', data).then((r) => r.data),
  getProfile: () => apiClient.get<UserDto>('/profile').then((r) => r.data),
  updateProfile: (data: { fullName: string; phoneNumber?: string; department?: string }) =>
    apiClient.put<UserDto>('/profile', data).then((r) => r.data),
};

export const categoriesApi = {
  list: () => apiClient.get<CategoryDto[]>('/categories').then((r) => r.data),
  create: (data: { name: string; description?: string }) =>
    apiClient.post<CategoryDto>('/categories', data).then((r) => r.data),
  update: (id: number, data: { name: string; description?: string; isActive: boolean }) =>
    apiClient.put<CategoryDto>(`/categories/${id}`, data).then((r) => r.data),
};

export const eventsApi = {
  list: (params?: { search?: string; categoryId?: number; status?: string; page?: number; pageSize?: number }) =>
    apiClient.get<PagedResult<EventSummaryDto>>('/events', { params }).then((r) => r.data),
  getById: (id: string) =>
    apiClient.get<EventSummaryDto>(`/events/${id}`).then((r) => r.data),
  myOrganised: (params?: { status?: string; page?: number; pageSize?: number }) =>
    apiClient.get<PagedResult<EventSummaryDto>>('/events/my-organised', { params }).then((r) => r.data),
  create: (data: {
    title: string;
    description: string;
    categoryId: number;
    location: string;
    bannerUrl?: string;
    startDateTime: string;
    endDateTime: string;
    capacity: number;
  }) => apiClient.post<EventSummaryDto>('/events', data).then((r) => r.data),
  update: (
    id: string,
    data: {
      title: string;
      description: string;
      categoryId: number;
      location: string;
      bannerUrl?: string;
      startDateTime: string;
      endDateTime: string;
      capacity: number;
    }
  ) => apiClient.put<EventSummaryDto>(`/events/${id}`, data).then((r) => r.data),
  publish: (id: string) => apiClient.post(`/events/${id}/publish`).then((r) => r.data),
  cancel: (id: string, reason?: string) => apiClient.post(`/events/${id}/cancel`, { reason }).then((r) => r.data),
  remove: (id: string) => apiClient.delete(`/events/${id}`),
};

export const bookingsApi = {
  book: (eventId: string) =>
    apiClient.post<{ bookingId: string; eventId: string; status: string; waitlistPosition?: number }>(`/events/${eventId}/bookings`).then((r) => r.data),
  cancel: (bookingId: string) =>
    apiClient.delete<{ bookingId: string; status: string }>(`/bookings/${bookingId}`).then((r) => r.data),
  myBookings: (params?: { status?: string; page?: number; pageSize?: number }) =>
    apiClient.get<PagedResult<MyBookingDto>>('/bookings/my', { params }).then((r) => r.data),
  eventBookings: (eventId: string, params?: { status?: string }) =>
    apiClient.get<EventBookingsResponseDto>(`/events/${eventId}/bookings`, { params }).then((r) => r.data),
  markAttendance: (bookingId: string, attended: boolean) =>
    apiClient.patch(`/bookings/${bookingId}/attendance`, { attended }).then((r) => r.data),
};

export const notificationsApi = {
  list: (unreadOnly = false) =>
    apiClient.get<NotificationsResponseDto>('/notifications', { params: { unreadOnly } }).then((r) => r.data),
  markRead: (id: string) => apiClient.patch(`/notifications/${id}/read`),
  markAllRead: () => apiClient.patch('/notifications/read-all'),
};

export const reportsApi = {
  dashboard: () => apiClient.get<DashboardStatsDto>('/reports/dashboard').then((r) => r.data),
  attendance: (params?: { categoryId?: number }) =>
    apiClient.get<AttendanceReportRowDto[]>('/reports/attendance', { params }).then((r) => r.data),
};

export const adminApi = {
  users: (params?: { search?: string; role?: string; page?: number; pageSize?: number }) =>
    apiClient.get<PagedResult<UserDto>>('/admin/users', { params }).then((r) => r.data),
  createUser: (data: { fullName: string; email: string; password: string; role: UserRole; department?: string }) =>
    apiClient.post<UserDto>('/admin/users', data).then((r) => r.data),
  updateUserRole: (id: string, role: UserRole) =>
    apiClient.put(`/admin/users/${id}/role`, { role }).then((r) => r.data),
  updateUserStatus: (id: string, isActive: boolean) =>
    apiClient.patch(`/admin/users/${id}/status`, { isActive }).then((r) => r.data),
  getSettings: () => apiClient.get<AppSettingDto[]>('/admin/settings').then((r) => r.data),
  updateSettings: (settings: { key: string; value: string }[]) =>
    apiClient.put<AppSettingDto[]>('/admin/settings', settings).then((r) => r.data),
};
