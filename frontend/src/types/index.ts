export type UserRole = 'SuperAdmin' | 'EventOrganiser' | 'Participant';

export interface UserDto {
  id: string;
  fullName: string;
  email: string;
  phoneNumber?: string | null;
  department?: string | null;
  role: UserRole;
  isActive: boolean;
  createdAt?: string;
}

export interface AuthResponseDto {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserDto;
}

export interface CategoryDto {
  id: number;
  name: string;
  description?: string | null;
  isActive: boolean;
}

export type EventStatus = 'Draft' | 'Published' | 'Cancelled' | 'Completed';

export interface EventSummaryDto {
  id: string;
  title: string;
  description: string;
  categoryId: number;
  categoryName: string;
  organiserId: string;
  organiserName: string;
  location: string;
  bannerUrl?: string | null;
  startDateTime: string;
  endDateTime: string;
  capacity: number;
  confirmedCount: number;
  waitlistCount: number;
  remainingSeats: number;
  status: EventStatus;
  myBookingId?: string | null;
  myBookingStatus?: BookingStatus | null;
  myWaitlistPosition?: number | null;
}

export type BookingStatus = 'Confirmed' | 'Waitlisted' | 'Cancelled';

export interface MyBookingDto {
  bookingId: string;
  eventId: string;
  eventTitle: string;
  categoryName: string;
  location: string;
  startDateTime: string;
  endDateTime: string;
  eventStatus: EventStatus;
  status: BookingStatus;
  waitlistPosition?: number | null;
  bookedAt: string;
  cancelledAt?: string | null;
  attended: boolean;
}

export interface EventParticipantDto {
  bookingId: string;
  participantId: string;
  fullName: string;
  email: string;
  department?: string | null;
  status: BookingStatus;
  waitlistPosition?: number | null;
  bookedAt: string;
  attended: boolean;
}

export interface EventBookingsResponseDto {
  items: EventParticipantDto[];
  confirmedCount: number;
  waitlistCount: number;
  capacity: number;
}

export interface NotificationDto {
  id: string;
  eventId?: string | null;
  type: string;
  title: string;
  message: string;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationsResponseDto {
  items: NotificationDto[];
  unreadCount: number;
}

export interface DashboardStatsDto {
  totalEvents: number;
  publishedEvents: number;
  upcomingEvents: number;
  totalConfirmedBookings: number;
  totalWaitlisted: number;
  averageOccupancyPercent: number;
  totalParticipants: number;
}

export interface AttendanceReportRowDto {
  eventId: string;
  title: string;
  categoryName: string;
  startDateTime: string;
  status: EventStatus;
  capacity: number;
  confirmedCount: number;
  waitlistCount: number;
  cancelledCount: number;
  attendedCount: number;
  occupancyPercent: number;
}

export interface AppSettingDto {
  key: string;
  value: string;
  description?: string | null;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
