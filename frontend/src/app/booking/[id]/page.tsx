'use client';

import { useEffect, useState } from 'react';
import { useParams, useRouter } from 'next/navigation';
import { bookingApi } from '@/lib/api';
import { Booking, BookingStatus,} from '@/lib/types';
import BookingDetails from '@/components/booking/BookingDetails';
import BookingActions from '@/components/booking/BookingActions';
import { ArrowLeftIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

export default function BookingDetailsPage() {
  const params = useParams();
  const router = useRouter();
  const [booking, setBooking] = useState<Booking | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (params.id) {
      fetchBooking(params.id as string);
    }
  }, [params.id]);

  const fetchBooking = async (bookingId: string) => {
    try {
      setLoading(true);
      const response = await bookingApi.getById(bookingId);
      setBooking(response.data.data);
    } catch (error) {
      console.error('Failed to fetch booking:', error);
  
    } finally {
      setLoading(false);
    }
  };

  const handleCancelBooking = async (reason?: string) => {
    if (!booking) return;

    try {
      await bookingApi.cancel(booking.id, reason);
      setBooking({ ...booking, status: BookingStatus.CANCELLED, cancellationReason: reason });
      toast.success('Foglalás sikeresen lemondva');
    } catch (error) {
      console.error('Failed to cancel booking:', error);
      toast.error('Foglalás lemondása sikertelen');
    }
  };

  const handleRescheduleBooking = () => {
    router.push(`/booking/${booking?.id}/reschedule`);
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-50 py-8">
        <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="bg-white shadow rounded-lg p-6">
            <div className="animate-pulse">
              <div className="h-4 bg-gray-200 rounded mb-4"></div>
              <div className="h-8 bg-gray-200 rounded mb-6"></div>
              <div className="space-y-3">
                <div className="h-4 bg-gray-200 rounded"></div>
                <div className="h-4 bg-gray-200 rounded"></div>
                <div className="h-4 bg-gray-200 rounded w-2/3"></div>
              </div>
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (!booking) {
    return (
      <div className="min-h-screen bg-gray-50 py-8">
        <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="bg-white shadow rounded-lg p-6 text-center">
            <h2 className="text-xl font-semibold text-gray-900 mb-2">
              Foglalás nem található
            </h2>
            <p className="text-gray-600 mb-4">
              A keresett foglalás nem létezik vagy nem érhető el.
            </p>
            <button
              onClick={() => router.back()}
              className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700"
            >
              Vissza
            </button>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50 py-8">
      <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="mb-6">
          <button
            onClick={() => router.back()}
            className="inline-flex items-center text-sm text-gray-500 hover:text-gray-700"
          >
            <ArrowLeftIcon className="h-4 w-4 mr-1" />
            Vissza
          </button>
        </div>

        <div className="bg-white shadow rounded-lg">
          <div className="px-6 py-8">
            <h1 className="text-2xl font-bold text-gray-900 mb-8">
              Foglalás részletei
            </h1>

            <BookingDetails booking={booking} />

            <div className="mt-8 pt-6 border-t border-gray-200">
              <BookingActions
                booking={booking}
                onCancel={handleCancelBooking}
                onReschedule={handleRescheduleBooking}
              />
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}