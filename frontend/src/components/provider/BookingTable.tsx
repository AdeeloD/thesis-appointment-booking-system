'use client';

import { Booking, BookingStatus } from '@/lib/types';
import { CalendarIcon, UserIcon, ClockIcon, CheckIcon, XMarkIcon, InformationCircleIcon } from '@heroicons/react/24/outline';
import { useState } from 'react';

interface BookingTableProps {
  bookings: Booking[];
  onBookingAction: (bookingId: string, action: 'confirm' | 'cancel' | 'complete') => void;
}

export default function BookingTable({ bookings, onBookingAction }: BookingTableProps) {
  const [selectedBooking, setSelectedBooking] = useState<Booking | null>(null);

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

  const getActionButtons = (booking: Booking) => {
    const status = booking.status;

    if (status === 'Pending') {
      return (
        <div className="flex items-center space-x-2">
          <button
            onClick={() => setSelectedBooking(booking)}
            className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
            title="Részletek"
          >
            <InformationCircleIcon className="h-3 w-3 mr-1" />
            Részletek
          </button>
          <button
            onClick={() => onBookingAction(booking.id, 'confirm')}
            className="inline-flex items-center px-2.5 py-1.5 border border-transparent text-xs font-medium rounded text-white bg-red-600 hover:bg-red-700"
          >
            <CheckIcon className="h-3 w-3 mr-1" />
            Megerősít
          </button>
          <button
            onClick={() => onBookingAction(booking.id, 'cancel')}
            className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
          >
            <XMarkIcon className="h-3 w-3 mr-1" />
            Elutasít
          </button>
        </div>
      );
    }

    if (status === 'Confirmed') {
      return (
        <div className="flex items-center space-x-2">
          <button
            onClick={() => setSelectedBooking(booking)}
            className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
            title="Részletek"
          >
            <InformationCircleIcon className="h-3 w-3 mr-1" />
            Részletek
          </button>
          <button
            onClick={() => onBookingAction(booking.id, 'complete')}
            className="inline-flex items-center px-2.5 py-1.5 border border-transparent text-xs font-medium rounded text-white bg-red-600 hover:bg-red-700"
          >
            Befejez
          </button>
          <button
            onClick={() => onBookingAction(booking.id, 'cancel')}
            className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
          >
            Lemondás
          </button>
        </div>
      );
    }

    // For completed and cancelled bookings, still show details button
    return (
      <button
        onClick={() => setSelectedBooking(booking)}
        className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
        title="Részletek"
      >
        <InformationCircleIcon className="h-3 w-3 mr-1" />
        Részletek
      </button>
    );
  };

  if (bookings.length === 0) {
    return (
      <div className="bg-white px-6 py-14">
        <div className="text-center">
          <CalendarIcon className="mx-auto h-12 w-12 text-gray-400" />
          <h3 className="mt-2 text-sm font-medium text-gray-900">Nincsenek foglalások</h3>
          <p className="mt-1 text-sm text-gray-500">
            Jelenleg nincsenek foglalások a megadott szűrők alapján.
          </p>
        </div>
      </div>
    );
  }

  return (
    <>
      <table className="min-w-full divide-y divide-gray-300">
        <thead className="bg-gray-50">
          <tr>
            <th scope="col" className="py-3.5 pl-4 pr-3 text-left text-sm font-semibold text-gray-900 sm:pl-6">
              Ügyfél
            </th>
            <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
              Szolgáltatás
            </th>
            <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
              Dátum és idő
            </th>
            <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
              Státusz
            </th>
            <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
              Ár
            </th>
            <th scope="col" className="relative py-3.5 pl-3 pr-4 sm:pr-6">
              <span className="sr-only">Műveletek</span>
            </th>
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-200 bg-white">
          {bookings.map((booking) => (
            <tr key={booking.id}>
              <td className="whitespace-nowrap py-4 pl-4 pr-3 text-sm sm:pl-6">
                <div className="flex items-center">
                  <div className="h-10 w-10 flex-shrink-0">
                    <div className="h-10 w-10 rounded-full bg-red-100 flex items-center justify-center">
                      <UserIcon className="h-5 w-5 text-red-600" />
                    </div>
                  </div>
                  <div className="ml-4">
                    <div className="font-medium text-gray-900">
                      {booking.customerName}
                    </div>
                    <div className="text-gray-500">{booking.customerEmail}</div>
                  </div>
                </div>
              </td>
              <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
                <div>
                  <div className="font-medium text-gray-900">{booking.service?.name}</div>
                  <div className="text-gray-500">{booking.service?.duration} perc</div>
                </div>
              </td>
              <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
                <div className="flex items-center">
                  <CalendarIcon className="h-4 w-4 mr-1" />
                  <div>
                    <div>{formatDate(booking.appointmentDate)}</div>
                    <div className="flex items-center mt-1">
                      <ClockIcon className="h-3 w-3 mr-1" />
                      {formatTime(booking.startTime)} - {formatTime(booking.endTime)}
                    </div>
                  </div>
                </div>
              </td>
              <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
                {getStatusBadge(booking.status)}
              </td>
              <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-900 font-medium">
                {booking.service?.price ? `${booking.service.price.toLocaleString('hu-HU')} Ft` : '-'}
              </td>
              <td className="relative whitespace-nowrap py-4 pl-3 pr-4 text-right text-sm font-medium sm:pr-6">
                {getActionButtons(booking)}
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {/* Booking Details Modal */}
      {selectedBooking && (
        <div className="relative z-50" aria-labelledby="modal-title" role="dialog" aria-modal="true">
          <div className="fixed inset-0 bg-gray-500 bg-opacity-75 transition-opacity" onClick={() => setSelectedBooking(null)}></div>
      
          <div className="fixed inset-0 z-50 w-screen overflow-y-auto">
            <div className="flex min-h-full items-end justify-center p-4 text-center sm:items-center sm:p-0">
              <div className="relative transform overflow-hidden rounded-lg bg-white px-4 pb-4 pt-5 text-left shadow-xl transition-all sm:my-8 sm:w-full sm:max-w-lg sm:p-6">
                <div>
                  <div className="flex items-center justify-between mb-4">
                    <h3 className="text-lg leading-6 font-medium text-gray-900" id="modal-title">
                      Foglalás részletei
                    </h3>
                    <button
                      type="button"
                      className="bg-white rounded-md text-gray-400 hover:text-gray-500 focus:outline-none"
                      onClick={() => setSelectedBooking(null)}
                    >
                      <span className="sr-only">Bezárás</span>
                      <XMarkIcon className="h-6 w-6" aria-hidden="true" />
                    </button>
                  </div>

                  <div className="space-y-4">
                    <div>
                      <h4 className="text-sm font-medium text-gray-500">Szolgáltatás</h4>
                      <p className="mt-1 text-sm text-gray-900">{selectedBooking.service?.name}</p>
                      <p className="text-sm text-gray-500">{selectedBooking.service?.duration} perc • {selectedBooking.service?.price?.toLocaleString('hu-HU')} Ft</p>
                    </div>

                    <div>
                      <h4 className="text-sm font-medium text-gray-500">Időpont</h4>
                      <p className="mt-1 text-sm text-gray-900">{formatDate(selectedBooking.appointmentDate)}</p>
                      <p className="text-sm text-gray-500">{formatTime(selectedBooking.startTime)} - {formatTime(selectedBooking.endTime)}</p>
                    </div>

                    <div>
                      <h4 className="text-sm font-medium text-gray-500">Ügyfél adatok</h4>
                      <p className="mt-1 text-sm text-gray-900 font-medium">
                        {selectedBooking.customerName}
                      </p>
                      <p className="text-sm text-gray-500">{selectedBooking.customerEmail}</p>
                      <p className="text-sm text-gray-500">{selectedBooking.customerPhone}</p>
                    </div>

                    {selectedBooking.notes && (
                      <div>
                        <h4 className="text-sm font-medium text-gray-500">Megjegyzés</h4>
                        <p className="mt-1 text-sm text-gray-900">{selectedBooking.notes}</p>
                      </div>
                    )}

                    {selectedBooking.cancellationReason && (
                      <div>
                        <h4 className="text-sm font-medium text-gray-500">Lemondás oka</h4>
                        <p className="mt-1 text-sm text-gray-900">{selectedBooking.cancellationReason}</p>
                      </div>
                    )}

                    <div>
                      <h4 className="text-sm font-medium text-gray-500">Státusz</h4>
                      <div className="mt-1">{getStatusBadge(selectedBooking.status)}</div>
                    </div>

                    <div>
                      <h4 className="text-sm font-medium text-gray-500">Létrehozva</h4>
                      <p className="mt-1 text-sm text-gray-900">{formatDate(selectedBooking.createdAt)}</p>
                    </div>
                  </div>

                  <div className="mt-5 sm:mt-6">
                    <button
                      type="button"
                      className="inline-flex justify-center w-full rounded-md border border-transparent shadow-sm px-4 py-2 bg-red-600 text-base font-medium text-white hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 sm:text-sm"
                      onClick={() => setSelectedBooking(null)}
                    >
                      Bezárás
                    </button>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  );
}