import { renderHook, act } from '@testing-library/react';
import { useAuthStore } from './auth';
import { UserRole } from '@/lib/types';

jest.mock('@/lib/api', () => ({
  authApi: {
    login: jest.fn(),
    register: jest.fn(),
    refreshToken: jest.fn(),
  },
}));

const localStorageMock = (() => {
  let store: Record<string, string> = {};

  return {
    getItem: (key: string) => store[key] || null,
    setItem: (key: string, value: string) => {
      store[key] = value.toString();
    },
    removeItem: (key: string) => {
      delete store[key];
    },
    clear: () => {
      store = {};
    },
  };
})();

Object.defineProperty(window, 'localStorage', {
  value: localStorageMock,
});

describe('AuthStore', () => {
  beforeEach(() => {
    localStorageMock.clear();
    useAuthStore.setState({
      user: null,
      token: null,
      isAuthenticated: false,
      isLoading: false,
      isInitialized: false,
    });
  });

  describe('Initial state', () => {
    it('should have correct initial state', () => {
      const { result } = renderHook(() => useAuthStore());

      expect(result.current.user).toBeNull();
      expect(result.current.token).toBeNull();
      expect(result.current.isAuthenticated).toBe(false);
      expect(result.current.isLoading).toBe(false);
    });
  });

  describe('initialize', () => {
    it('should initialize from localStorage if token is valid', () => {
      const mockUser = {
        id: '1',
        email: 'test@example.com',
        role: UserRole.ADMIN,
        firstName: 'Test',
        lastName: 'User',
      };
      const futureDate = new Date(Date.now() + 3600000).toISOString();

      localStorageMock.setItem('token', 'valid-token');
      localStorageMock.setItem('user', JSON.stringify(mockUser));
      localStorageMock.setItem('tokenExpiry', futureDate);

      const { result } = renderHook(() => useAuthStore());

      act(() => {
        result.current.initialize();
      });

      expect(result.current.isAuthenticated).toBe(true);
      expect(result.current.user).toEqual(mockUser);
      expect(result.current.token).toBe('valid-token');
      expect(result.current.isInitialized).toBe(true);
    });

    it('should clear auth if token is expired', () => {
      const mockUser = {
        id: '1',
        email: 'test@example.com',
        role: UserRole.ADMIN,
        firstName: 'Test',
        lastName: 'User',
      };
      const pastDate = new Date(Date.now() - 3600000).toISOString();

      localStorageMock.setItem('token', 'expired-token');
      localStorageMock.setItem('user', JSON.stringify(mockUser));
      localStorageMock.setItem('tokenExpiry', pastDate);

      const { result } = renderHook(() => useAuthStore());

      act(() => {
        result.current.initialize();
      });

      expect(result.current.isAuthenticated).toBe(false);
      expect(result.current.user).toBeNull();
      expect(result.current.token).toBeNull();
      expect(localStorageMock.getItem('token')).toBeNull();
    });

    it('should handle missing localStorage data', () => {
      const { result } = renderHook(() => useAuthStore());

      act(() => {
        result.current.initialize();
      });

      expect(result.current.isAuthenticated).toBe(false);
      expect(result.current.user).toBeNull();
      expect(result.current.isInitialized).toBe(true);
    });
  });

  describe('logout', () => {
    it('should clear authentication state', () => {
      const mockUser = {
        id: '1',
        email: 'test@example.com',
        role: UserRole.ADMIN,
        firstName: 'Test',
        lastName: 'User',
      };

      useAuthStore.setState({
        user: mockUser,
        token: 'test-token',
        isAuthenticated: true,
      });

      localStorageMock.setItem('token', 'test-token');
      localStorageMock.setItem('user', JSON.stringify(mockUser));

      const { result } = renderHook(() => useAuthStore());

      act(() => {
        result.current.logout();
      });

      expect(result.current.user).toBeNull();
      expect(result.current.token).toBeNull();
      expect(result.current.isAuthenticated).toBe(false);
      expect(localStorageMock.getItem('token')).toBeNull();
      expect(localStorageMock.getItem('user')).toBeNull();
    });
  });

  describe('clearAuth', () => {
    it('should clear all auth data', () => {
      const mockUser = {
        id: '1',
        email: 'test@example.com',
        role: UserRole.ADMIN,
        firstName: 'Test',
        lastName: 'User',
      };

      useAuthStore.setState({
        user: mockUser,
        token: 'test-token',
        isAuthenticated: true,
      });

      localStorageMock.setItem('token', 'test-token');
      localStorageMock.setItem('user', JSON.stringify(mockUser));

      const { result } = renderHook(() => useAuthStore());

      act(() => {
        result.current.clearAuth();
      });

      expect(result.current.user).toBeNull();
      expect(result.current.token).toBeNull();
      expect(result.current.isAuthenticated).toBe(false);
      expect(result.current.isLoading).toBe(false);
    });
  });

  describe('updateUser', () => {
    it('should update user in state and localStorage', () => {
      const initialUser = {
        id: '1',
        email: 'test@example.com',
        role: UserRole.ADMIN,
        firstName: 'Test',
        lastName: 'User',
      };

      const updatedUser = {
        ...initialUser,
        firstName: 'Updated',
      };

      useAuthStore.setState({ user: initialUser });

      const { result } = renderHook(() => useAuthStore());

      act(() => {
        result.current.updateUser(updatedUser);
      });

      expect(result.current.user).toEqual(updatedUser);
      expect(result.current.user?.firstName).toBe('Updated');

      const storedUser = localStorageMock.getItem('user');
      expect(storedUser).toBeTruthy();
      if (storedUser) {
        expect(JSON.parse(storedUser).firstName).toBe('Updated');
      }
    });
  });
});
