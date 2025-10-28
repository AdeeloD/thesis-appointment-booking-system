'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { ChartBarIcon, UsersIcon, BuildingStorefrontIcon, CalendarIcon, ArrowDownTrayIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

interface DashboardStats {
  totalUsers: number;
  totalProviders: number;
  totalBookings: number;
  totalServices: number;
  bookingsThisMonth: number;
  bookingsLastMonth: number;
  newUsersThisMonth: number;
  newProvidersThisMonth: number;
}

export default function AdminReportsPage() {
  const [stats, setStats] = useState<DashboardStats>({
    totalUsers: 0,
    totalProviders: 0,
    totalBookings: 0,
    totalServices: 0,
    bookingsThisMonth: 0,
    bookingsLastMonth: 0,
    newUsersThisMonth: 0,
    newProvidersThisMonth: 0,
  });
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);

  useEffect(() => {
    const fetchStats = async () => {
      try {
        const token = localStorage.getItem('token');
        const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/stats`, {
          headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
          },
        });

        if (response.ok) {
          const result = await response.json();
          if (result.success && result.data) {
            setStats({
              totalUsers: result.data.totalUsers || 0,
              totalProviders: result.data.totalProviders || 0,
              totalBookings: result.data.totalBookings || 0,
              totalServices: result.data.totalServices || 0,
              bookingsThisMonth: result.data.bookingsThisMonth || 0,
              bookingsLastMonth: result.data.bookingsLastMonth || 0,
              newUsersThisMonth: result.data.newUsersThisMonth || 0,
              newProvidersThisMonth: result.data.newProvidersThisMonth || 0,
            });
          }
        }
      } catch (error) {
        console.error('Failed to fetch stats:', error);
      } finally {
        setLoading(false);
      }
    };

    fetchStats();
  }, []);

  const handleExportReport = async () => {
    if (exporting) return;

    setExporting(true);
    try {
      const token = localStorage.getItem('token');
      const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/detailed-report`, {
        headers: {
          'Authorization': `Bearer ${token}`,
        },
      });

      if (response.ok) {
        const blob = await response.blob();
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `bookingsystem-detailed-report-${new Date().toISOString().split('T')[0]}.csv`;
        document.body.appendChild(a);
        a.click();
        window.URL.revokeObjectURL(url);
        document.body.removeChild(a);
        toast.success('Részletes riport sikeresen exportálva!');
      } else {
        toast.error('Hiba történt a riport exportálása során');
      }
    } catch (error) {
      console.error('Export failed:', error);
      toast.error('Hiba történt a riport exportálása során');
    } finally {
      setExporting(false);
    }
  };

  const statCards = [
    {
      title: 'Összes felhasználó',
      value: stats.totalUsers,
      icon: UsersIcon,
      color: 'bg-blue-500',
      change: `+${stats.newUsersThisMonth} ez a hónapban`,
    },
    {
      title: 'Összes szolgáltató',
      value: stats.totalProviders,
      icon: BuildingStorefrontIcon,
      color: 'bg-green-500',
      change: `+${stats.newProvidersThisMonth} ez a hónapban`,
    },
    {
      title: 'Összes foglalás',
      value: stats.totalBookings,
      icon: CalendarIcon,
      color: 'bg-purple-500',
      change: `${stats.bookingsThisMonth} ez a hónapban`,
    },
    {
      title: 'Összes szolgáltatás',
      value: stats.totalServices,
      icon: ChartBarIcon,
      color: 'bg-orange-500',
      change: 'Aktív szolgáltatások',
    },
  ];

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-600"></div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-gray-900">Riportok és Statisztikák</h1>
        <p className="text-gray-600">Rendszer teljesítmény és használati statisztikák</p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
        {statCards.map((stat, index) => (
          <div key={index} className="bg-white overflow-hidden shadow rounded-lg">
            <div className="p-5">
              <div className="flex items-center">
                <div className="flex-shrink-0">
                  <div className={`w-8 h-8 ${stat.color} rounded-md flex items-center justify-center`}>
                    <stat.icon className="w-5 h-5 text-white" />
                  </div>
                </div>
                <div className="ml-5 w-0 flex-1">
                  <dl>
                    <dt className="text-sm font-medium text-gray-500 truncate">
                      {stat.title}
                    </dt>
                    <dd className="text-lg font-medium text-gray-900">
                      {stat.value.toLocaleString()}
                    </dd>
                  </dl>
                </div>
              </div>
              <div className="mt-4">
                <p className="text-sm text-gray-600">{stat.change}</p>
              </div>
            </div>
          </div>
        ))}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4">
              Havi foglalások összehasonlítása
            </h3>
            <div className="space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-sm text-gray-600">Ez a hónap</span>
                <span className="text-lg font-semibold text-blue-600">
                  {stats.bookingsThisMonth}
                </span>
              </div>
              <div className="flex items-center justify-between">
                <span className="text-sm text-gray-600">Múlt hónap</span>
                <span className="text-lg font-semibold text-gray-600">
                  {stats.bookingsLastMonth}
                </span>
              </div>
              <div className="pt-2 border-t">
                <span className="text-sm text-gray-600">Változás: </span>
                <span className={`font-semibold ${
                  stats.bookingsThisMonth >= stats.bookingsLastMonth
                    ? 'text-green-600'
                    : 'text-red-600'
                }`}>
                  {stats.bookingsThisMonth >= stats.bookingsLastMonth ? '+' : ''}
                  {((stats.bookingsThisMonth - stats.bookingsLastMonth) / (stats.bookingsLastMonth || 1) * 100).toFixed(1)}%
                </span>
              </div>
            </div>
          </div>
        </div>

        <div className="bg-white overflow-hidden shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4">
              Gyors műveletek
            </h3>
            <div className="space-y-3">
              <Link
                href="/admin/users"
                className="block w-full bg-blue-50 hover:bg-blue-100 text-blue-700 px-4 py-2 rounded-md text-sm font-medium transition-colors"
              >
                Felhasználók kezelése
              </Link>
              <a
                href="/admin/providers"
                className="block w-full bg-green-50 hover:bg-green-100 text-green-700 px-4 py-2 rounded-md text-sm font-medium transition-colors"
              >
                Szolgáltatók kezelése
              </a>
              <button
                onClick={handleExportReport}
                disabled={exporting}
                className="w-full bg-purple-50 hover:bg-purple-100 text-purple-700 px-4 py-2 rounded-md text-sm font-medium transition-colors flex items-center justify-center space-x-2 disabled:opacity-50 disabled:cursor-not-allowed"
              >
                {exporting ? (
                  <>
                    <div className="animate-spin rounded-full h-4 w-4 border-b-2 border-purple-700"></div>
                    <span>Exportálás...</span>
                  </>
                ) : (
                  <>
                    <ArrowDownTrayIcon className="h-4 w-4" />
                    <span>Részletes riport exportálása</span>
                  </>
                )}
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}