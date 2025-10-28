'use client';

import { useState, useEffect } from 'react';
import { Booking, BookingStatus } from '@/lib/types';
import { CalendarIcon, UserIcon, ClockIcon } from '@heroicons/react/24/outline';

export default function RecentBookings() {
  const [recentBookings, setRecentBookings] = useState<Booking[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetchRecentBookings();
  }, []);

  const fetchRecentBookings = async () => {
    try {
      setRecentBookings([]);
    } catch (error) {
      console.error('Failed to fetch recent bookings:', error);
      setRecentBookings([]);
    } finally {
      setLoading(false);
    }
  };

  const formatDate = (dateString: string | Date) => {
    const date = typeof dateString === 'string' ? new Date(dateString) : dateString;
    return date.toLocaleDateString('hu-HU');
  };

  const formatTime = (timeString: string) => {
    return timeString.substring(0, 5);
  };

  const getStatusBadge = (status: BookingStatus | string) => {
    const statusColors = {
      'Pending': 'bg-red-100 text-red-800',
      'Confirmed': 'bg-red-100 text-red-800',
      'Cancelled': 'bg-red-100 text-red-800',
      'Completed': 'bg-red-100 text-red-800',
    };

    const statusTexts = {
      'Pending': 'Függőben',
      'Confirmed': 'Megerősítve',
      'Cancelled': 'Lemondva',
      'Completed': 'Befejezve',
    };

    const colorClass = statusColors[status as keyof typeof statusColors] || statusColors['Pending'];
    const text = statusTexts[status as keyof typeof statusTexts] || status;

    return (
      <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${colorClass}`}>
        {text}
      </span>
    );
  };

  if (loading) {
    return (
      <div className="bg-white shadow rounded-lg p-6">
        <div className="animate-pulse space-y-4">
          {[1, 2, 3].map((i) => (
            <div key={i} className="flex items-center space-x-4">
              <div className="h-10 w-10 bg-gray-200 rounded-full"></div>
              <div className="flex-1">
                <div className="h-4 bg-gray-200 rounded mb-2"></div>
                <div className="h-3 bg-gray-200 rounded w-2/3"></div>
              </div>
            </div>
          ))}
        </div>
      </div>
    );
  }

  if (recentBookings.length === 0) {
    return (
      <div className="bg-white shadow rounded-lg p-6">
        <div className="text-center">
          <CalendarIcon className="mx-auto h-12 w-12 text-gray-400" />
          <h3 className="mt-2 text-sm font-medium text-gray-900">Nincsenek legutóbbi foglalások</h3>
          <p className="mt-1 text-sm text-gray-500">
            A legutóbbi foglalások itt fognak megjelenni.
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="bg-white shadow rounded-lg">
      <ul className="divide-y divide-gray-200">
        {recentBookings.map((booking) => (
          <li key={booking.id} className="p-6">
            <div className="flex items-center space-x-4">
              <div className="flex-shrink-0">
                <div className="h-10 w-10 rounded-full bg-red-100 flex items-center justify-center">
                  <UserIcon className="h-5 w-5 text-red-600" />
                </div>
              </div>
              <div className="flex-1 min-w-0">
                <div className="flex items-center justify-between">
                  <div>
                    <p className="text-sm font-medium text-gray-900 truncate">
                      {booking.customerName}
                    </p>
                    <p className="text-sm text-gray-500">{booking.service?.name}</p>
                    <div className="flex items-center text-sm text-gray-500 mt-1">
                      <CalendarIcon className="flex-shrink-0 mr-1.5 h-4 w-4" />
                      {formatDate(booking.appointmentDate)}
                      <ClockIcon className="flex-shrink-0 ml-3 mr-1.5 h-4 w-4" />
                      {formatTime(booking.startTime)} - {formatTime(booking.endTime)}
                    </div>
                  </div>
                  <div className="flex flex-col items-end">
                    {getStatusBadge(booking.status)}
                    {booking.service?.price && (
                      <span className="text-sm font-medium text-gray-900 mt-2">
                        {booking.service.price.toLocaleString('hu-HU')} Ft
                      </span>
                    )}
                  </div>
                </div>
                {booking.notes && (
                  <p className="mt-2 text-sm text-gray-600">{booking.notes}</p>
                )}
              </div>
            </div>
          </li>
        ))}
      </ul>
      <div className="bg-gray-50 px-6 py-3">
        <div className="text-center">
          <button
            onClick={() => window.location.href = '/provider/bookings'}
            className="text-sm font-medium text-red-600 hover:text-red-500 focus:outline-none focus:underline"
          >
            Összes foglalás megtekintése
          </button>
        </div>
      </div>
    </div>
  );
}