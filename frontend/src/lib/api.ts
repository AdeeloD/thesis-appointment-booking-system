import axios, { AxiosResponse } from 'axios';
import {
  ApiResponse,
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  User,
  ServiceProvider,
  Service,
  Booking,
  BookingRequest,
  PaginatedResponse,
  AvailableSlots
} from './types';
import { TeamMember, CreateTeamMemberDto, UpdateTeamMemberDto, AcceptTeamInvitationDto } from './types/team';

// Use HTTPS in production, allow HTTP in development for localhost
const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL ||
  (process.env.NODE_ENV === 'production' ? 'https://localhost:5167/api' : 'http://localhost:5167/api');

// Export API_BASE_URL for use in other files
export { API_BASE_URL };

// Helper function to unwrap API responses consistently
export function unwrapApiResponse<T>(response: AxiosResponse<ApiResponse<T>>): T {
  return response.data.data;
}

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
  withCredentials: true, // Required for CSRF cookie
});

// Store CSRF request token in memory (not from cookie!)
let csrfRequestToken: string | null = null;

// Helper function to get CSRF token from memory
function getCsrfToken(): string | null {
  return csrfRequestToken;
}

// Track if CSRF token has been initialized
let csrfInitialized = false;
let csrfInitPromise: Promise<void> | null = null;
let csrfRetryCount = 0;
const MAX_CSRF_RETRIES = 3;

// Initialize CSRF token with retry logic
async function initializeCsrfToken(forceRefresh = false): Promise<void> {
  if (csrfInitialized && !forceRefresh) return;

  if (!csrfInitPromise || forceRefresh) {
    csrfInitPromise = (async () => {
      while (csrfRetryCount < MAX_CSRF_RETRIES) {
        try {
          const response = await api.get('/auth/csrf-token');
          // Store the request token from response body (NOT from cookie!)
          csrfRequestToken = response.data.token;
          csrfInitialized = true;
          csrfRetryCount = 0; // Reset retry count on success
          console.log('CSRF token initialized successfully');
          return;
        } catch (error) {
          csrfRetryCount++;
          console.warn(`Failed to initialize CSRF token (attempt ${csrfRetryCount}/${MAX_CSRF_RETRIES}):`, error);

          if (csrfRetryCount >= MAX_CSRF_RETRIES) {
            csrfInitialized = false;
            csrfInitPromise = null;
            throw new Error('Failed to initialize CSRF token after multiple attempts. Please refresh the page.');
          }

          // Wait before retrying (exponential backoff)
          await new Promise(resolve => setTimeout(resolve, Math.pow(2, csrfRetryCount) * 1000));
        }
      }
    })();
  }

  return csrfInitPromise;
}

// Refresh CSRF token (useful after CSRF validation failures)
export async function refreshCsrfToken(): Promise<void> {
  csrfInitialized = false;
  csrfInitPromise = null;
  csrfRetryCount = 0;
  return initializeCsrfToken(true);
}

// Initialize CSRF token on app load
if (typeof window !== 'undefined') {
  initializeCsrfToken().catch((error) => {
    console.error('Critical: Failed to initialize CSRF token on app load:', error);
  });
}

// Track pending requests to prevent duplicates
const pendingRequests = new Map<string, Promise<any>>();

// Generate a unique key for each request
function getRequestKey(config: any): string {
  return `${config.method}:${config.url}:${JSON.stringify(config.data || {})}`;
}

api.interceptors.request.use(async (config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  // Add CSRF token to all non-GET requests
  if (config.method && ['post', 'put', 'delete', 'patch'].includes(config.method.toLowerCase())) {
    // Ensure CSRF token is initialized before making the request
    try {
      await initializeCsrfToken();
    } catch (error) {
      console.error('Failed to initialize CSRF token before request:', error);
      return Promise.reject(new Error('Unable to initialize security token. Please refresh the page.'));
    }

    const csrfToken = getCsrfToken();
    if (!csrfToken) {
      console.error('CSRF token is missing even after initialization');
      return Promise.reject(new Error('Security token is missing. Please refresh the page.'));
    }

    config.headers['X-XSRF-TOKEN'] = csrfToken;

    // Prevent duplicate requests for critical endpoints
    const requestKey = getRequestKey(config);
    if (config.url?.includes('/auth/register') || config.url?.includes('/auth/login')) {
      if (pendingRequests.has(requestKey)) {
        console.warn('Duplicate request detected, returning existing promise');
        return Promise.reject(new Error('Request already in progress'));
      }
    }
  }

  return config;
});

api.interceptors.response.use(
  (response) => {
    // Clear pending request
    const config = response.config;
    if (config.method && ['post', 'put', 'delete', 'patch'].includes(config.method.toLowerCase())) {
      const requestKey = getRequestKey(config);
      pendingRequests.delete(requestKey);
    }
    return response;
  },
  async (error) => {
    // Clear pending request
    const config = error.config;
    if (config?.method && ['post', 'put', 'delete', 'patch'].includes(config.method.toLowerCase())) {
      const requestKey = getRequestKey(config);
      pendingRequests.delete(requestKey);
    }

    // Handle CSRF validation errors
    if (error.response?.status === 400 &&
        error.response?.data?.message?.includes('CSRF')) {
      console.warn('CSRF token validation failed, refreshing token...');

      // Try to refresh the CSRF token
      try {
        await refreshCsrfToken();
        console.log('CSRF token refreshed, you may retry the request');
      } catch (refreshError) {
        console.error('Failed to refresh CSRF token:', refreshError);
      }
    }

    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

export const authApi = {
  login: (data: LoginRequest): Promise<AxiosResponse<ApiResponse<AuthResponse>>> =>
    api.post('/auth/login', data),
  
  register: (data: RegisterRequest): Promise<AxiosResponse<ApiResponse<AuthResponse>>> =>
    api.post('/auth/register', data),
  
  refreshToken: (): Promise<AxiosResponse<ApiResponse<AuthResponse>>> =>
    api.post('/auth/refresh'),
  
  logout: (): Promise<AxiosResponse<ApiResponse<void>>> =>
    api.post('/auth/logout'),
  
  getCurrentUser: (): Promise<AxiosResponse<ApiResponse<User>>> =>
    api.get('/auth/me'),
};

export const serviceProviderApi = {
  getAll: (page = 1, pageSize = 10, approvedOnly = false): Promise<AxiosResponse<ApiResponse<PaginatedResponse<ServiceProvider>>>> =>
    api.get(`/service-providers?page=${page}&pageSize=${pageSize}&approvedOnly=${approvedOnly}`),
  
  getById: (id: string): Promise<AxiosResponse<ApiResponse<ServiceProvider>>> =>
    api.get(`/service-providers/${id}`),
  
  create: (data: Partial<ServiceProvider>): Promise<AxiosResponse<ApiResponse<ServiceProvider>>> =>
    api.post('/service-providers', data),
  
  update: (id: string, data: Partial<ServiceProvider>): Promise<AxiosResponse<ApiResponse<ServiceProvider>>> =>
    api.put(`/service-providers/${id}`, data),
  
  delete: (id: string): Promise<AxiosResponse<ApiResponse<void>>> =>
    api.delete(`/service-providers/${id}`),
  
  approve: (id: string): Promise<AxiosResponse<ApiResponse<ServiceProvider>>> =>
    api.post(`/service-providers/${id}/approve`),
  
  reject: (id: string): Promise<AxiosResponse<ApiResponse<ServiceProvider>>> =>
    api.post(`/service-providers/${id}/reject`),
};

export const serviceApi = {
  getByProvider: (providerId: string): Promise<AxiosResponse<ApiResponse<Service[]>>> =>
    api.get(`/services?providerId=${providerId}`),
  
  getById: (id: string): Promise<AxiosResponse<ApiResponse<Service>>> =>
    api.get(`/services/${id}`),
  
  create: (data: Partial<Service>): Promise<AxiosResponse<ApiResponse<Service>>> =>
    api.post('/services', data),
  
  update: (id: string, data: Partial<Service>): Promise<AxiosResponse<ApiResponse<Service>>> =>
    api.put(`/services/${id}`, data),
  
  delete: (id: string): Promise<AxiosResponse<ApiResponse<void>>> =>
    api.delete(`/services/${id}`),
  
  getAvailableSlots: (serviceId: string, date: string): Promise<AxiosResponse<ApiResponse<AvailableSlots>>> =>
    api.get(`/services/${serviceId}/available-slots?date=${date}`),
};

export const bookingApi = {
  getAll: (params?: { status?: string; startDate?: string; endDate?: string; page?: number; pageSize?: number }): Promise<AxiosResponse<ApiResponse<Booking[]>>> => {
    const queryParams = new URLSearchParams();
    if (params?.status) queryParams.append('status', params.status);
    if (params?.startDate) queryParams.append('startDate', params.startDate);
    if (params?.endDate) queryParams.append('endDate', params.endDate);
    if (params?.page) queryParams.append('page', params.page.toString());
    if (params?.pageSize) queryParams.append('pageSize', params.pageSize.toString());
    return api.get(`/bookings?${queryParams.toString()}`);
  },

  getById: (id: string): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.get(`/bookings/${id}`),

  getMyBookings: (page = 1, pageSize = 10): Promise<AxiosResponse<ApiResponse<Booking[]>>> =>
    api.get(`/bookings?page=${page}&pageSize=${pageSize}`),

  getProviderBookings: (providerId: string): Promise<AxiosResponse<ApiResponse<Booking[]>>> =>
    api.get(`/guest/guestbooking/provider/${providerId}`),

  create: (data: BookingRequest): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.post('/bookings', data),

  update: (id: string, data: Partial<Booking>): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.put(`/bookings/${id}`, data),

  cancel: (id: string, reason?: string): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.post(`/bookings/${id}/cancel`, { reason: reason || '' }),

  confirm: (id: string): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.post(`/bookings/${id}/confirm`, {}),

  complete: (id: string): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.post(`/bookings/${id}/complete`, {}),

  reject: (id: string, reason?: string): Promise<AxiosResponse<ApiResponse<Booking>>> =>
    api.post(`/bookings/${id}/reject`, { reason }),
};

export const adminApi = {
  getStats: (): Promise<AxiosResponse<ApiResponse<Record<string, unknown>>>> =>
    api.get('/admin/stats'),

  getUsers: (page = 1, pageSize = 10, role?: string, hasServiceProvider?: boolean, pendingApproval?: boolean): Promise<AxiosResponse<ApiResponse<PaginatedResponse<User>>>> => {
    let url = `/admin/users?page=${page}&pageSize=${pageSize}`;
    if (role) url += `&role=${role}`;
    if (hasServiceProvider !== undefined) url += `&hasServiceProvider=${hasServiceProvider}`;
    if (pendingApproval !== undefined) url += `&pendingApproval=${pendingApproval}`;
    return api.get(url);
  },

  getUserById: (id: string): Promise<AxiosResponse<ApiResponse<User>>> =>
    api.get(`/admin/users/${id}`),

  updateUser: (id: string, data: Partial<User>): Promise<AxiosResponse<ApiResponse<User>>> =>
    api.put(`/admin/users/${id}`, data),

  deleteUser: (id: string): Promise<AxiosResponse<ApiResponse<void>>> =>
    api.delete(`/admin/users/${id}`),

  deactivateUser: (id: string): Promise<AxiosResponse<ApiResponse<User>>> =>
    api.post(`/admin/users/${id}/deactivate`),

  activateUser: (id: string): Promise<AxiosResponse<ApiResponse<User>>> =>
    api.post(`/admin/users/${id}/activate`),

  getPendingProviders: (): Promise<AxiosResponse<ApiResponse<ServiceProvider[]>>> =>
    api.get('/admin/pending-providers'),

  approveProvider: (id: string): Promise<AxiosResponse<ApiResponse<string>>> =>
    api.post(`/admin/approve-provider/${id}`),

  rejectProvider: (id: string): Promise<AxiosResponse<ApiResponse<string>>> =>
    api.post(`/admin/reject-provider/${id}`),

  getPendingTeamMembers: (): Promise<AxiosResponse<ApiResponse<TeamMember[]>>> =>
    api.get('/team-members/pending-approvals'),

  approveTeamMember: (id: string): Promise<AxiosResponse<ApiResponse<TeamMember>>> =>
    api.post(`/team-members/${id}/approve`),

  rejectTeamMember: (id: string): Promise<AxiosResponse<ApiResponse<string>>> =>
    api.post(`/team-members/${id}/reject`),

  getApprovedProviders: (): Promise<AxiosResponse<ApiResponse<ServiceProvider[]>>> =>
    api.get('/admin/approved-providers'),

  getProviderDetails: (id: string): Promise<AxiosResponse<ApiResponse<ServiceProvider>>> =>
    api.get(`/admin/provider-details/${id}`),

  getTeamMemberDetails: (id: string): Promise<AxiosResponse<ApiResponse<TeamMember>>> =>
    api.get(`/admin/team-member-details/${id}`),

  getApprovedTeamMembers: (): Promise<AxiosResponse<ApiResponse<TeamMember[]>>> =>
    api.get('/team-members/approved'),
};

export const teamApi = {
  getMyTeam: (): Promise<AxiosResponse<ApiResponse<TeamMember[]>>> =>
    api.get('/team-members/my-team'),

  inviteTeamMember: (data: CreateTeamMemberDto): Promise<AxiosResponse<ApiResponse<TeamMember>>> =>
    api.post('/team-members/invite', data),

  updateTeamMember: (id: string, data: UpdateTeamMemberDto): Promise<AxiosResponse<ApiResponse<TeamMember>>> =>
    api.put(`/team-members/${id}`, data),

  deleteTeamMember: (id: string): Promise<AxiosResponse<ApiResponse<string>>> =>
    api.delete(`/team-members/${id}`),

  getInvitationDetails: (token: string): Promise<AxiosResponse<ApiResponse<TeamMember>>> =>
    api.get(`/team-members/invitation/${token}`),

  acceptInvitation: (data: AcceptTeamInvitationDto): Promise<AxiosResponse<ApiResponse<string>>> =>
    api.post('/team-members/accept-invitation', data),
};

export default api;