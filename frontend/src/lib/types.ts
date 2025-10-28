export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  role: UserRole;
  isActive: boolean;
  isApproved?: boolean;
  serviceProviderId?: string;  // KP-06: Added for TeamMember role
  createdAt: string;
  updatedAt: string;
  serviceProvider?: ServiceProvider;
}

export enum UserRole {
  Admin = 'Admin',
  ServiceProvider = 'ServiceProvider',
  TeamMember = 'TeamMember'
}

export interface ServiceProvider {
  id: string;
  userId: string;
  businessName: string;
  description: string;
  address: string;
  city?: string;
  phone: string;
  website?: string;
  category?: string;
  taxNumber?: string;
  legalForm?: string;
  timeZone?: string;  // KP-06: Added timezone support
  isApproved: boolean;
  services?: Service[];
  workingHours?: WorkingHours[];
  createdAt: string;
  updatedAt: string;
  userEmail?: string;
  userFirstName?: string;
  userLastName?: string;
}

export interface Service {
  id: string;
  serviceProviderId: string;
  name: string;
  description: string;
  duration: number;
  price: number;
  isActive: boolean;
  category: string;
  createdAt: string;
  updatedAt: string;
  serviceProvider?: ServiceProvider;
  priceHistory?: ServicePriceHistory[];  // KP-06: Added price history tracking
}

export interface WorkingHours {
  id: string;
  serviceProviderId: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  isActive: boolean;
}

export interface Booking {
  id: string;
  customerId?: string;
  serviceId: string;
  appointmentDate: string;
  startTime: string;
  endTime: string;
  status: BookingStatus;
  notes?: string;
  cancellationReason?: string;
  createdAt: string;
  updatedAt: string;
  customerName?: string;
  customerEmail?: string;
  customerPhone?: string;
  service?: Service;
}

export enum BookingStatus {
  PENDING = 'Pending',
  CONFIRMED = 'Confirmed',
  CANCELLED = 'Cancelled',
  COMPLETED = 'Completed',
  REJECTED = 'Rejected'  // KP-06: Added Rejected status
}

export interface BookingRequest {
  serviceId: string;
  appointmentDate: string;
  startTime: string;
  notes?: string;
}

export interface AuthResponse {
  token: string;
  user: User;
  expiresAt: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  role: UserRole;
  companyName?: string;
  companyCity?: string;
  companyAddress?: string;
  companyPhone?: string;
  companyCategory?: string;
  taxNumber?: string;
  legalForm?: string;
}

export interface ApiResponse<T> {
  data: T;
  success: boolean;
  message: string;
  errors?: string[];
}

export interface PaginatedResponse<T> {
  data: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

export interface TimeSlot {
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

export interface AvailableSlots {
  date: string;
  slots: TimeSlot[];
}

export interface AdminStats {
  totalUsers: number;
  totalProviders: number;
  totalBookings: number;
  pendingApprovals: number;
  totalServices: number;
  bookingsThisMonth: number;
  bookingsLastMonth: number;
  newUsersThisMonth: number;
  newProvidersThisMonth: number;
}

// KP-06: Added GuestBooking interface for guest booking system
export interface GuestBooking {
  id: string;
  serviceId: string;
  customerName: string;
  customerEmail: string;
  customerPhone: string;
  appointmentDate: string;
  startTime: string;
  endTime: string;
  status: BookingStatus;
  notes?: string;
  cancellationReason?: string;
  rejectionReason?: string;
  bookedPrice: number;  // KP-06: Price at time of booking (KR-02)
  createdAt: string;
  updatedAt: string;
  service?: Service;
}

// KP-06: Added ServicePriceHistory interface for price tracking
export interface ServicePriceHistory {
  id: string;
  serviceId: string;
  price: number;
  effectiveFrom: string;
  effectiveTo?: string;
  changedByUserId: string;
  changeReason?: string;
  createdAt: string;
}