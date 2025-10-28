'use client';

import { useEffect, useState } from 'react';
import { bookingApi, serviceProviderApi } from '@/lib/api';
import { useAuthStore } from '@/store/auth';
import { Booking } from '@/lib/types';
import BookingTable from '@/components/provider/BookingTable';
import BookingFilters from '@/components/provider/BookingFilters';
import Pagination from '@/components/common/Pagination';
import toast from 'react-hot-toast';
import { CalendarIcon, DocumentArrowDownIcon } from '@heroicons/react/24/outline';

interface ServiceProvider {
  id: string;
  userId?: string;
  businessName?: string;
}

interface BookingItem {
  status: string;
  service?: {
    serviceProviderId: string;
  };
  appointmentDate: string;
}

export default function BookingsPage() {
  const { user } = useAuthStore();
  const [bookings, setBookings] = useState<Booking[]>([]);
  const [loading, setLoading] = useState(true);
  const [currentPage, setCurrentPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [serviceProvider, setServiceProvider] = useState<ServiceProvider | null>(null);
  const [filters, setFilters] = useState({
    status: 'all',
    dateFrom: '',
    dateTo: '',
  });
  const pageSize = 10;

  useEffect(() => {
    if (user) {
      fetchBookings();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user, currentPage, filters]);

  const fetchBookings = async () => {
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
        const response = await bookingApi.getProviderBookings(userProvider.id, currentPage, pageSize);

        const bookingsData = response.data.data || [];

        // Filter out unwanted bookings that don't belong to this provider
        let validBookings = bookingsData.filter((booking: BookingItem) =>
          booking.service?.serviceProviderId === userProvider!.id
        );

        // Apply status filter
        if (filters.status !== 'all') {
          validBookings = validBookings.filter((booking: BookingItem) =>
            booking.status.toLowerCase() === filters.status.toLowerCase()
          );
        }

        // Apply date filters
        if (filters.dateFrom) {
          const fromDate = new Date(filters.dateFrom);
          validBookings = validBookings.filter((booking: BookingItem) =>
            new Date(booking.appointmentDate) >= fromDate
          );
        }

        if (filters.dateTo) {
          const toDate = new Date(filters.dateTo);
          toDate.setHours(23, 59, 59, 999); // Include the entire day
          validBookings = validBookings.filter((booking: BookingItem) =>
            new Date(booking.appointmentDate) <= toDate
          );
        }

        setBookings(validBookings);
        setTotalCount(validBookings.length);
        setTotalPages(Math.ceil(validBookings.length / pageSize));
      } else {
        setBookings([]);
        setTotalCount(0);
        setTotalPages(1);
      }
    } catch (error) {
      console.error('Failed to fetch bookings:', error);
      setBookings([]);
      setTotalCount(0);
      setTotalPages(1);
    } finally {
      setLoading(false);
    }
  };

  const handleCalendarExport = async () => {
    if (!serviceProvider) return;

    try {
      const token = localStorage.getItem('token');
      const response = await fetch(
        `${process.env.NEXT_PUBLIC_API_URL}/bookings/provider/${serviceProvider.id}/calendar`,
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
      a.download = `Foglalások_${serviceProvider.businessName}_${new Date().toISOString().split('T')[0]}.ics`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);

      toast.success('Naptár export sikeresen letöltve');
    } catch (error) {
      console.error('Calendar export failed:', error);
      toast.error('Naptár export sikertelen');
    }
  };

  const handleExcelExport = async () => {
    if (!serviceProvider) return;

    try {
      const token = localStorage.getItem('token');
      const response = await fetch(
        `${process.env.NEXT_PUBLIC_API_URL}/bookings/provider/${serviceProvider.id}/excel`,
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
      a.download = `Foglalások_${serviceProvider.businessName}_${new Date().toISOString().split('T')[0]}.xlsx`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);

      toast.success('Excel export sikeresen letöltve');
    } catch (error) {
      console.error('Excel export failed:', error);
      toast.error('Excel export sikertelen');
    }
  };

  const handleBookingAction = async (bookingId: string, action: 'confirm' | 'cancel' | 'complete') => {
    try {
      const successTexts = {
        confirm: 'Foglalás sikeresen megerősítve!',
        cancel: 'Foglalás sikeresen lemondva!',
        complete: 'Foglalás sikeresen befejezve!'
      };

      let shouldProceed = true;

      switch (action) {
        case 'confirm':
          await bookingApi.confirm(bookingId);
          break;
        case 'cancel':
          const reason = prompt('Kérjük adja meg a lemondás okát:');
          if (!reason) {
            shouldProceed = false;
            break;
          }
          await bookingApi.cancel(bookingId, reason);
          break;
        case 'complete':
          if (!confirm('Biztosan befejezi ezt a foglalást?')) {
            shouldProceed = false;
            break;
          }
          await bookingApi.complete(bookingId);
          break;
      }

      if (shouldProceed) {
        toast.success(successTexts[action]);
        await fetchBookings();
      }
    } catch (error: unknown) {
      console.error(`Failed to ${action} booking:`, error);
      const apiError = error as { response?: { data?: { message?: string } } };
      const errorMsg = apiError.response?.data?.message || `Hiba történt a foglalás ${action} során`;
      toast.error(errorMsg);
    }
  };

  return (
    <div>
      <div className="sm:flex sm:items-center sm:justify-between">
        <div className="sm:flex-auto">
          <h1 className="text-2xl font-semibold text-gray-900">Foglalások</h1>
          <p className="mt-2 text-sm text-gray-700">
            Kezelje a beérkezett foglalásokat és időpontokat.
          </p>
        </div>
        <div className="mt-4 sm:mt-0 sm:ml-16 sm:flex-none">
          <div className="flex space-x-3">
            <button
              onClick={handleCalendarExport}
              disabled={!serviceProvider || loading}
              className="inline-flex items-center px-4 py-2 border border-gray-300 shadow-sm text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <CalendarIcon className="h-5 w-5 mr-2" />
              Naptár export
            </button>
            <button
              onClick={handleExcelExport}
              disabled={!serviceProvider || loading}
              className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <DocumentArrowDownIcon className="h-5 w-5 mr-2" />
              Excel export
            </button>
          </div>
        </div>
      </div>

      <div className="mt-6">
        <BookingFilters
          filters={filters}
          onFiltersChange={setFilters}
        />
      </div>

      <div className="mt-8 flex flex-col">
        <div className="-my-2 -mx-4 overflow-x-auto sm:-mx-6 lg:-mx-8">
          <div className="inline-block min-w-full py-2 align-middle md:px-6 lg:px-8">
            <div className="overflow-hidden shadow ring-1 ring-black ring-opacity-5 md:rounded-lg">
              {loading ? (
                <div className="bg-white px-6 py-14">
                  <div className="text-center">
                    <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-red-600"></div>
                    <p className="mt-2 text-gray-600">Betöltés...</p>
                  </div>
                </div>
              ) : (
                <BookingTable
                  bookings={bookings}
                  onBookingAction={handleBookingAction}
                />
              )}
            </div>
          </div>
        </div>
      </div>

      {!loading && totalPages > 1 && (
        <div className="mt-6">
          <Pagination
            currentPage={currentPage}
            totalPages={totalPages}
            totalCount={totalCount}
            pageSize={pageSize}
            onPageChange={setCurrentPage}
          />
        </div>
      )}
    </div>
  );
}