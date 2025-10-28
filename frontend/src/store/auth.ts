import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { User, UserRole } from '@/lib/types';
import { authApi } from '@/lib/api';

interface AuthState {
  user: User | null;
  token: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  isInitialized: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (userData: {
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
  }) => Promise<void>;
  logout: () => void;
  refreshToken: () => Promise<void>;
  clearAuth: () => void;
  initialize: () => void;
  updateUser: (user: User) => void;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      user: null,
      token: null,
      isAuthenticated: false,
      isLoading: false,
      isInitialized: false,

      initialize: () => {
        if (typeof window !== 'undefined') {
          const token = localStorage.getItem('token');
          const userStr = localStorage.getItem('user');
          const tokenExpiry = localStorage.getItem('tokenExpiry');

          // Check if token is valid and not expired
          if (token && userStr && tokenExpiry) {
            const expiryDate = new Date(tokenExpiry);
            const now = new Date();

            if (expiryDate > now) {
              try {
                const user = JSON.parse(userStr);
                set({
                  user,
                  token,
                  isAuthenticated: true,
                  isInitialized: true,
                });
                return;
              } catch (error) {
                console.error('Failed to parse user from localStorage:', error);
              }
            }
          }

          // Clear invalid or expired auth data
          localStorage.removeItem('token');
          localStorage.removeItem('user');
          localStorage.removeItem('tokenExpiry');
        }

        set({
          user: null,
          token: null,
          isAuthenticated: false,
          isInitialized: true,
        });
      },

      login: async (email: string, password: string) => {
        set({ isLoading: true });
        try {
          const response = await authApi.login({ email, password });
          const { token, user, expiresAt } = response.data.data;
          
          set({
            user,
            token,
            isAuthenticated: true,
            isLoading: false,
          });

          if (typeof window !== 'undefined') {
            localStorage.setItem('token', token);
            localStorage.setItem('user', JSON.stringify(user));
            localStorage.setItem('tokenExpiry', expiresAt);
          }
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      register: async (userData) => {
        set({ isLoading: true });
        try {
          const response = await authApi.register(userData);
          const { token, user, expiresAt } = response.data.data;

          // If ServiceProvider, they don't get a token - must wait for approval
          if (userData.role === 'ServiceProvider' && (!token || token === '')) {
            set({
              user: null,
              token: null,
              isAuthenticated: false,
              isLoading: false,
            });
            // Don't store anything in localStorage for unapproved service providers
            return;
          }

          // For other roles, set authentication state
          set({
            user,
            token,
            isAuthenticated: true,
            isLoading: false,
          });

          if (typeof window !== 'undefined') {
            localStorage.setItem('token', token);
            localStorage.setItem('user', JSON.stringify(user));
            localStorage.setItem('tokenExpiry', expiresAt);
          }
        } catch (error) {
          set({ isLoading: false });
          throw error;
        }
      },

      logout: () => {
        set({
          user: null,
          token: null,
          isAuthenticated: false,
          isLoading: false,
        });

        if (typeof window !== 'undefined') {
          localStorage.removeItem('token');
          localStorage.removeItem('user');
          localStorage.removeItem('tokenExpiry');
        }
      },

      refreshToken: async () => {
        try {
          const response = await authApi.refreshToken();
          const { token, user, expiresAt } = response.data.data;
          
          set({
            user,
            token,
            isAuthenticated: true,
          });

          if (typeof window !== 'undefined') {
            localStorage.setItem('token', token);
            localStorage.setItem('user', JSON.stringify(user));
            localStorage.setItem('tokenExpiry', expiresAt);
          }
        } catch (error) {
          get().clearAuth();
          throw error;
        }
      },

      clearAuth: () => {
        set({
          user: null,
          token: null,
          isAuthenticated: false,
          isLoading: false,
        });

        if (typeof window !== 'undefined') {
          localStorage.removeItem('token');
          localStorage.removeItem('user');
          localStorage.removeItem('tokenExpiry');
        }
      },

      updateUser: (user: User) => {
        set({ user });
        if (typeof window !== 'undefined') {
          localStorage.setItem('user', JSON.stringify(user));
        }
      },
    }),
    {
      name: 'auth-storage',
      partialize: (state) => ({
        // Don't persist isAuthenticated to avoid false positive
        user: state.user,
        token: state.token,
      }),
    }
  )
);