'use client';

import { useState, useEffect } from 'react';
import { useAuthStore } from '@/store/auth';
import { bookingApi, serviceProviderApi } from '@/lib/api';
import {
  ChartBarIcon,
  CalendarIcon,
  CurrencyDollarIcon,
  UsersIcon,
  ArrowTrendingUpIcon,
  DocumentChartBarIcon
} from '@heroicons/react/24/outline';
import StatsCard from '@/components/common/StatsCard';
import toast from 'react-hot-toast';

interface ReportData {
  totalBookings: number;
  totalRevenue: number;
  averageBookingValue: number;
  customerCount: number;
  monthlyGrowth: number;
  bookingsByMonth: { month: string; bookings: number; revenue: number }[];
  popularServices: { name: string; bookings: number; revenue: number }[];
}

interface ServiceProvider {
  id: string;
  userId?: string;
  businessName?: string;
}

interface BookingData {
  appointmentDate: string;
  status?: string;
  bookedPrice?: number;
  service?: {
    price?: number;
    name?: string;
  };
}

export default function ProviderReportsPage() {
  const { user } = useAuthStore();
  const [loading, setLoading] = useState(true);
  const [reportData, setReportData] = useState<ReportData | null>(null);
  const [dateRange, setDateRange] = useState('last30days');
  const [serviceProvider, setServiceProvider] = useState<ServiceProvider | null>(null);

  useEffect(() => {
    fetchReportsData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user, dateRange]);

  const handleExcelExport = async () => {
    if (!serviceProvider) return;

    try {
      const token = localStorage.getItem('token');
      const response = await fetch(
        `${process.env.NEXT_PUBLIC_API_URL}/reports/provider/${serviceProvider.id}/excel`,
        {
          headers: {
            'Authorization': `Bearer ${token}`
          }
        }
      );

      if (!response.ok) {
        throw new Error('Export failed');
      }

      const blob = await response.blob();
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Jelentés_${serviceProvider.businessName}_${new Date().toISOString().split('T')[0]}.xlsx`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);

      toast.success('Excel jelentés sikeresen letöltve');
    } catch (error) {
      console.error('Excel export failed:', error);
      toast.error('Excel export sikertelen');
    }
  };

  const handlePdfExport = async () => {
    if (!serviceProvider) return;

    try {
      const token = localStorage.getItem('token');
      const response = await fetch(
        `${process.env.NEXT_PUBLIC_API_URL}/reports/provider/${serviceProvider.id}/pdf`,
        {
          headers: {
            'Authorization': `Bearer ${token}`
          }
        }
      );

      if (!response.ok) {
        throw new Error('Export failed');
      }

      const blob = await response.blob();
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Jelentés_${serviceProvider.businessName}_${new Date().toISOString().split('T')[0]}.pdf`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);

      toast.success('PDF jelentés sikeresen letöltve');
    } catch (error) {
      console.error('PDF export failed:', error);
      toast.error('PDF export sikertelen');
    }
  };

  const fetchReportsData = async () => {
    try {
      setLoading(true);

      // For TeamMember, use the serviceProvider from user object
      // For ServiceProvider, fetch from API using userId
      let userProvider: ServiceProvider | null = null;

      if (user?.serviceProvider) {
        // User already has serviceProvider data (ServiceProvider or TeamMember)
        userProvider = user.serviceProvider;
      } else if (user?.role === 'ServiceProvider') {
        // Fallback: fetch provider data from API
        const providerResponse = await serviceProviderApi.getAll(1, 10);
        const providers = providerResponse.data.data.data || providerResponse.data.data;
        userProvider = providers.find((p: ServiceProvider) => p.userId === user?.id);
      }

      if (userProvider) {
        setServiceProvider(userProvider);

        // Get bookings for this provider
        try {
          const bookingsResponse = await bookingApi.getProviderBookings(userProvider.id, 1, 100);
          const bookings = bookingsResponse.data.data?.data || bookingsResponse.data.data || [];

          console.log('Provider bookings data:', bookings);

          // CRITICAL FIX: Only count COMPLETED bookings for revenue calculations
          const completedBookings = bookings.filter((b: BookingData) => b.status === 'Completed');

          // Calculate report data from completed bookings only
          const totalBookings = completedBookings.length;
          const totalRevenue = completedBookings.reduce((sum: number, b: BookingData) =>
            sum + (b.service?.price || 0), 0
          );
          const averageBookingValue = totalBookings > 0 ? totalRevenue / totalBookings : 0;

          // Unique customers (from all bookings including cancelled)
          const uniqueCustomers = new Set(bookings.map((b: BookingData) => (b as Record<string, unknown>).customerId));
          const customerCount = uniqueCustomers.size;

          // Monthly growth calculation (simplified - can be enhanced)
          const monthlyGrowth = 0;

          // Group bookings by month (only completed)
          const bookingsByMonth = getBookingsByMonth(completedBookings);

          // Popular services (only completed)
          const popularServices = getPopularServices(completedBookings);

          setReportData({
            totalBookings,
            totalRevenue,
            averageBookingValue,
            customerCount,
            monthlyGrowth,
            bookingsByMonth,
            popularServices
          });
        } catch (bookingError: unknown) {
          console.error('Failed to fetch bookings for reports:', bookingError);

          const apiError = bookingError as { response?: { status?: number } };
          // Show appropriate error message
          if (apiError.response?.status === 404) {
            toast.error('Foglalások betöltése sikertelen: Szolgáltatás nem található');
          } else {
            toast.error('Foglalások betöltése sikertelen. Minta adatok jelennek meg.');
          }

          // Set default empty data when API fails
          setReportData({
            totalBookings: 0,
            totalRevenue: 0,
            averageBookingValue: 0,
            customerCount: 0,
            monthlyGrowth: 0,
            bookingsByMonth: [],
            popularServices: []
          });
        }
      }
    } catch (error) {
      console.error('Failed to fetch reports data:', error);
    } finally {
      setLoading(false);
    }
  };

  const getBookingsByMonth = (bookings: BookingData[]) => {
    const monthlyData: { [key: string]: { bookings: number; revenue: number } } = {};

    bookings.forEach((booking: BookingData) => {
      const date = new Date(booking.appointmentDate);
      const monthKey = `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`;

      if (!monthlyData[monthKey]) {
        monthlyData[monthKey] = { bookings: 0, revenue: 0 };
      }

      monthlyData[monthKey].bookings++;
      monthlyData[monthKey].revenue += booking.service?.price || 0;
    });

    return Object.entries(monthlyData).map(([month, data]) => ({
      month,
      ...data
    })).slice(-6); // Last 6 months
  };

  const getPopularServices = (bookings: BookingData[]) => {
    const serviceData: { [key: string]: { name: string; bookings: number; revenue: number } } = {};

    bookings.forEach((booking: BookingData) => {
      const serviceId = (booking as Record<string, unknown>).serviceId as string;
      const serviceName = booking.service?.name || 'Ismeretlen szolgáltatás';

      if (!serviceData[serviceId]) {
        serviceData[serviceId] = { name: serviceName, bookings: 0, revenue: 0 };
      }

      serviceData[serviceId].bookings++;
      serviceData[serviceId].revenue += booking.service?.price || 0;
    });

    return Object.values(serviceData).slice(0, 5); // Top 5 services
  };

  const statsData = reportData ? [
    {
      name: 'Összes foglalás',
      value: reportData.totalBookings.toString(),
      icon: CalendarIcon,
      color: 'bg-red-500',
    },
    {
      name: 'Összes bevétel',
      value: `${reportData.totalRevenue.toLocaleString('hu-HU')} Ft`,
      icon: CurrencyDollarIcon,
      color: 'bg-green-500',
    },
    {
      name: 'Átlag foglalás',
      value: `${Math.round(reportData.averageBookingValue).toLocaleString('hu-HU')} Ft`,
      icon: ArrowTrendingUpIcon,
      color: 'bg-blue-500',
    },
    {
      name: 'Ügyfelek száma',
      value: reportData.customerCount.toString(),
      icon: UsersIcon,
      color: 'bg-purple-500',
    },
  ] : [];

  if (loading) {
    return (
      <div className="animate-pulse">
        <div className="space-y-8">
          <div className="h-8 bg-gray-200 rounded w-1/4"></div>
          <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
            {[1, 2, 3, 4].map((i) => (
              <div key={i} className="bg-white overflow-hidden shadow rounded-lg h-24"></div>
            ))}
          </div>
        </div>
      </div>
    );
  }

  return (
    <div>
      <div className="md:flex md:items-center md:justify-between">
        <div className="min-w-0 flex-1">
          <h1 className="text-2xl font-bold leading-7 text-gray-900 sm:truncate sm:text-3xl">
            Jelentések
          </h1>
          <p className="mt-1 text-sm text-gray-500">
            Üzleti teljesítmény és statisztikák
          </p>
        </div>
        <div className="mt-4 flex md:mt-0 md:ml-4">
          <select
            value={dateRange}
            onChange={(e) => setDateRange(e.target.value)}
            className="block w-full pl-3 pr-10 py-2 text-base border-gray-300 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm rounded-md"
          >
            <option value="last7days">Utolsó 7 nap</option>
            <option value="last30days">Utolsó 30 nap</option>
            <option value="last90days">Utolsó 90 nap</option>
            <option value="thisyear">Idei év</option>
          </select>
        </div>
      </div>

      {/* Statisztikai kártyák */}
      <div className="mt-8">
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {statsData.map((item) => (
            <StatsCard key={item.name} {...item} />
          ))}
        </div>
      </div>

      {/* Havi trend */}
      <div className="mt-8 grid grid-cols-1 gap-8 lg:grid-cols-2">
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4 flex items-center">
              <ChartBarIcon className="h-5 w-5 mr-2 text-red-600" />
              Havi foglalások
            </h3>

            {reportData?.bookingsByMonth.length === 0 ? (
              <div className="text-center py-8">
                <DocumentChartBarIcon className="mx-auto h-12 w-12 text-gray-400" />
                <p className="mt-2 text-sm text-gray-500">Nincs elegendő adat a grafikon megjelenítéséhez</p>
              </div>
            ) : (
              <div className="space-y-4">
                {reportData?.bookingsByMonth.map((month) => (
                  <div key={month.month} className="flex items-center justify-between">
                    <span className="text-sm font-medium text-gray-900">{month.month}</span>
                    <div className="flex items-center space-x-4">
                      <span className="text-sm text-gray-600">{month.bookings} foglalás</span>
                      <span className="text-sm font-medium text-green-600">
                        {month.revenue.toLocaleString('hu-HU')} Ft
                      </span>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>

        {/* Népszerű szolgáltatások */}
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4 flex items-center">
              <ArrowTrendingUpIcon className="h-5 w-5 mr-2 text-red-600" />
              Népszerű szolgáltatások
            </h3>

            {reportData?.popularServices.length === 0 ? (
              <div className="text-center py-8">
                <UsersIcon className="mx-auto h-12 w-12 text-gray-400" />
                <p className="mt-2 text-sm text-gray-500">Nincs elég foglalás az elemzéshez</p>
              </div>
            ) : (
              <div className="space-y-4">
                {reportData?.popularServices.map((service, index) => (
                  <div key={index} className="flex items-center justify-between">
                    <div>
                      <span className="text-sm font-medium text-gray-900">{service.name}</span>
                      <span className="ml-2 text-xs text-gray-500">({service.bookings} foglalás)</span>
                    </div>
                    <span className="text-sm font-medium text-green-600">
                      {service.revenue.toLocaleString('hu-HU')} Ft
                    </span>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Kivonat letöltés */}
      <div className="mt-8 bg-white shadow rounded-lg">
        <div className="px-4 py-5 sm:p-6">
          <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4">
            Jelentés letöltése
          </h3>
          <p className="text-sm text-gray-600 mb-4">
            Töltse le a részletes jelentést Excel vagy PDF formátumban.
          </p>
          <div className="flex space-x-4">
            <button
              onClick={handleExcelExport}
              disabled={!serviceProvider || loading}
              className="inline-flex items-center px-4 py-2 border border-gray-300 shadow-sm text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              Excel letöltés
            </button>
            <button
              onClick={handlePdfExport}
              disabled={!serviceProvider || loading}
              className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              PDF letöltés
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}