'use client';

import { useEffect, useState } from 'react';
import { adminApi } from '@/lib/api';
import StatsCard from '@/components/common/StatsCard';
import { AdminStats } from '@/lib/types';
import {
  UsersIcon,
  BuildingStorefrontIcon,
  CalendarIcon,
  ChartBarIcon
} from '@heroicons/react/24/outline';

export default function AdminDashboardPage() {
  const [stats, setStats] = useState<AdminStats | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchStats();
  }, []);

  const fetchStats = async () => {
    try {
      const response = await adminApi.getStats();
      setStats(response.data.data);
    } catch (error) {
      console.error('Failed to fetch admin stats:', error);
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
      name: 'Összes felhasználó',
      value: stats?.totalUsers || 0,
      icon: UsersIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Szolgáltatók',
      value: stats?.totalProviders || 0,
      icon: BuildingStorefrontIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Foglalások',
      value: stats?.totalBookings || 0,
      icon: CalendarIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Jóváhagyásra vár',
      value: stats?.pendingApprovals || 0,
      icon: ChartBarIcon,
      color: 'bg-red-500',
    },
  ];

  return (
    <div>
      <div className="md:flex md:items-center md:justify-between">
        <div className="min-w-0 flex-1">
          <h2 className="text-2xl font-bold leading-7 text-gray-900 sm:truncate sm:text-3xl">
            Admin Dashboard
          </h2>
        </div>
      </div>

      <div className="mt-8">
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {statsData.map((item) => (
            <StatsCard key={item.name} {...item} />
          ))}
        </div>
      </div>

      <div className="mt-8">
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900">
              Gyors műveletek
            </h3>
            <div className="mt-5 grid grid-cols-1 gap-4 sm:grid-cols-3">
              <button
                onClick={() => window.location.href = '/admin/providers'}
                className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
              >
                Új szolgáltató jóváhagyása
              </button>
              <button
                onClick={() => window.location.href = '/admin/users'}
                className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
              >
                Felhasználók kezelése
              </button>
              <button
                onClick={() => window.location.href = '/admin/reports'}
                className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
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