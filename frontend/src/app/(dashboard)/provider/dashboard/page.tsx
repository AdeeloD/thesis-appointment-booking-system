'use client';

import { useEffect, useState } from 'react';
import { bookingApi, serviceProviderApi } from '@/lib/api';
import { useAuthStore } from '@/store/auth';
import { UserRole } from '@/lib/types';
import StatsCard from '@/components/common/StatsCard';
import RecentBookings from '@/components/provider/RecentBookings';
import {
  CalendarIcon,
  ClockIcon,
  CurrencyDollarIcon,
  UsersIcon
} from '@heroicons/react/24/outline';

interface ProviderStats {
  todayBookings: number;
  weeklyBookings: number;
  monthlyRevenue: number;
  totalServices: number;
}

interface ServiceProvider {
  id: string;
  userId?: string;
  businessName?: string;
}

interface BookingData {
  appointmentDate: string;
  status?: string;
  service?: {
    price?: number;
  };
}

export default function ProviderDashboardPage() {
  const { user } = useAuthStore();
  const [stats, setStats] = useState<ProviderStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [serviceProvider, setServiceProvider] = useState<ServiceProvider | null>(null);

  useEffect(() => {
    if (user) {
      fetchProviderData();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user]);

  const fetchProviderData = async () => {
    try {
      // For TeamMember, use the serviceProvider from user object
      // For ServiceProvider, fetch from API using userId
      let userProvider: ServiceProvider | null = null;

      if (user?.serviceProvider) {
        // User already has serviceProvider data (ServiceProvider or TeamMember)
        userProvider = user.serviceProvider;
      } else if (user?.role === 'ServiceProvider') {
        // Fallback: fetch provider data from API
        const response = await serviceProviderApi.getAll(1, 10);
        const providers = response.data.data.data || response.data.data;
        userProvider = providers.find((p: ServiceProvider) => p.userId === user?.id);
      }

      if (userProvider) {
        setServiceProvider(userProvider);

        // Get actual bookings data for this provider
        try {
          const bookingsResponse = await bookingApi.getProviderBookings(userProvider.id);
          const bookings = bookingsResponse.data.data?.data || bookingsResponse.data.data || [];

          // Calculate real stats from bookings
          const today = new Date();
          const todayBookings = bookings.filter((b: BookingData) =>
            new Date(b.appointmentDate).toDateString() === today.toDateString()
          ).length;

          const weekStart = new Date(today);
          weekStart.setDate(today.getDate() - today.getDay());
          const weeklyBookings = bookings.filter((b: BookingData) =>
            new Date(b.appointmentDate) >= weekStart
          ).length;

          const monthStart = new Date(today.getFullYear(), today.getMonth(), 1);
          const monthlyBookings = bookings.filter((b: BookingData) =>
            new Date(b.appointmentDate) >= monthStart && b.status === 'Completed'
          );
          const monthlyRevenue = monthlyBookings.reduce((sum: number, b: BookingData) =>
            sum + (b.service?.price || 0), 0
          );

          // Fetch services count
          let servicesCount = 0;
          try {
            const servicesResponse = await serviceProviderApi.getById(userProvider.id);
            const providerData = servicesResponse.data.data;
            servicesCount = providerData.services?.length || 0;
          } catch (err) {
            console.error('Failed to fetch services:', err);
          }

          setStats({
            todayBookings,
            weeklyBookings,
            monthlyRevenue,
            totalServices: servicesCount
          });
        } catch (bookingError) {
          console.error('Failed to fetch bookings:', bookingError);
          // Set zero stats if booking fetch fails
          setStats({
            todayBookings: 0,
            weeklyBookings: 0,
            monthlyRevenue: 0,
            totalServices: 0
          });
        }
      } else {
        // User doesn't have a service provider profile yet
        setStats({
          todayBookings: 0,
          weeklyBookings: 0,
          monthlyRevenue: 0,
          totalServices: 0
        });
      }
    } catch (error) {
      console.error('Failed to fetch provider data:', error);
      setStats({
        todayBookings: 0,
        weeklyBookings: 0,
        monthlyRevenue: 0,
        totalServices: 0
      });
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="animate-pulse">
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {[1, 2, 3, 4].map((i) => (
            <div key={i} className="bg-white overflow-hidden shadow rounded-lg h-24" />
          ))}
        </div>
      </div>
    );
  }

  const statsData = [
    {
      name: 'Mai foglalások',
      value: stats?.todayBookings || 0,
      icon: CalendarIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Heti foglalások',
      value: stats?.weeklyBookings || 0,
      icon: ClockIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Havi bevétel',
      value: `${(stats?.monthlyRevenue || 0).toLocaleString('hu-HU')} Ft`,
      icon: CurrencyDollarIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Szolgáltatások',
      value: stats?.totalServices || 0,
      icon: UsersIcon,
      color: 'bg-red-500',
    },
  ];

  // If provider is not approved, show waiting message (treat null/undefined as not approved)
  if (serviceProvider && serviceProvider.isApproved !== true) {
    return (
      <div className="bg-yellow-50 border border-yellow-200 rounded-md p-4">
        <div className="flex">
          <div className="flex-shrink-0">
            <svg className="h-5 w-5 text-yellow-400" viewBox="0 0 20 20" fill="currentColor">
              <path fillRule="evenodd" d="M8.257 3.099c.765-1.36 2.722-1.36 3.486 0l5.58 9.92c.75 1.334-.213 2.98-1.742 2.98H4.42c-1.53 0-2.493-1.646-1.743-2.98l5.58-9.92zM11 13a1 1 0 11-2 0 1 1 0 012 0zm-1-8a1 1 0 00-1 1v3a1 1 0 002 0V6a1 1 0 00-1-1z" clipRule="evenodd" />
            </svg>
          </div>
          <div className="ml-3">
            <h3 className="text-sm font-medium text-yellow-800">
              Profilod jóváhagyásra vár
            </h3>
            <div className="mt-2 text-sm text-yellow-700">
              <p>
                Köszönjük a regisztrációt! Az adminisztrátor hamarosan jóváhagyja a profilodat.
                Jóváhagyás után teljes körű hozzáférést kapsz a rendszerhez és elkezdheted
                szolgáltatásaid hozzáadását.
              </p>
              <p className="mt-2">
                Értesítést küldünk emailben, amint a profil jóváhagyásra került.
              </p>
            </div>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div>
      <div className="md:flex md:items-center md:justify-between">
        <div className="min-w-0 flex-1">
          <h2 className="text-2xl font-bold leading-7 text-gray-900 sm:truncate sm:text-3xl">
            Szolgáltató Dashboard
          </h2>
          <p className="mt-1 text-sm text-gray-500">
            Üdvözöljük, {user?.firstName} {user?.lastName}!
          </p>
        </div>
        {user?.role !== UserRole.TeamMember && (
          <div className="mt-4 flex md:mt-0 md:ml-4">
            <button
              onClick={() => window.location.href = '/provider/services'}
              className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
            >
              Új szolgáltatás hozzáadása
            </button>
          </div>
        )}
      </div>

      <div className="mt-8">
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {statsData.map((item) => (
            <StatsCard key={item.name} {...item} />
          ))}
        </div>
      </div>

      <div className="mt-8 grid grid-cols-1 gap-8 xl:grid-cols-2">
        <div>
          <h3 className="text-lg font-medium text-gray-900 mb-4">Legutóbbi foglalások</h3>
          <RecentBookings />
        </div>
        
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900">
              Gyors műveletek
            </h3>
            <div className="mt-5 space-y-3">
              {user?.role !== UserRole.TeamMember && (
                <>
                  <button
                    onClick={() => window.location.href = '/provider/settings'}
                    className="w-full inline-flex justify-center items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
                  >
                    Munkaidő beállítása
                  </button>
                  <button
                    onClick={() => window.location.href = '/provider/services'}
                    className="w-full inline-flex justify-center items-center px-4 py-2 border border-gray-300 text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
                  >
                    Szolgáltatások szerkesztése
                  </button>
                </>
              )}
              <button
                onClick={() => window.location.href = '/provider/reports'}
                className="w-full inline-flex justify-center items-center px-4 py-2 border border-gray-300 text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
              >
                Jelentések megtekintése
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}