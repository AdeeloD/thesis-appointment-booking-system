'use client';

import { ServiceProvider, Service } from '@/lib/types';
import { CalendarIcon, ClockIcon, BuildingStorefrontIcon, CurrencyDollarIcon } from '@heroicons/react/24/outline';

interface BookingData {
  providerId?: string;
  serviceId?: string;
  date?: string;
  startTime?: string;
  notes?: string;
}

interface BookingConfirmationProps {
  provider: ServiceProvider;
  service: Service;
  bookingData: BookingData;
  onConfirm: () => void;
}

export default function BookingConfirmation({ provider, service, bookingData, onConfirm }: BookingConfirmationProps) {
  const formatDate = (dateString: string) => {
    const date = new Date(dateString);
    return date.toLocaleDateString('hu-HU', {
      weekday: 'long',
      year: 'numeric',
      month: 'long',
      day: 'numeric'
    });
  };

  const calculateEndTime = (startTime: string, duration: number) => {
    const [hours, minutes] = startTime.split(':').map(Number);
    const startMinutes = hours * 60 + minutes;
    const endMinutes = startMinutes + duration;
    const endHours = Math.floor(endMinutes / 60);
    const remainingMinutes = endMinutes % 60;
    return `${endHours.toString().padStart(2, '0')}:${remainingMinutes.toString().padStart(2, '0')}`;
  };

  return (
    <div>
      <h2 className="text-lg font-medium text-gray-900 mb-6">Foglalás megerősítése</h2>
      
      <div className="space-y-6">
        {/* Provider Info */}
        <div className="bg-gray-50 rounded-lg p-4">
          <div className="flex items-center">
            <div className="h-10 w-10 rounded-full bg-red-100 flex items-center justify-center mr-4">
              <BuildingStorefrontIcon className="h-5 w-5 text-red-600" />
            </div>
            <div>
              <h3 className="font-medium text-gray-900">{provider.businessName}</h3>
              <p className="text-sm text-gray-600">{provider.address}</p>
            </div>
          </div>
        </div>

        {/* Service Info */}
        <div className="bg-gray-50 rounded-lg p-4">
          <h3 className="font-medium text-gray-900 mb-2">{service.name}</h3>
          <p className="text-sm text-gray-600 mb-2">{service.description}</p>
          <div className="flex items-center space-x-4 text-sm text-gray-600">
            <div className="flex items-center">
              <ClockIcon className="h-4 w-4 mr-1" />
              {service.duration} perc
            </div>
            <div className="flex items-center">
              <CurrencyDollarIcon className="h-4 w-4 mr-1" />
              {service.price.toLocaleString('hu-HU')} Ft
            </div>
          </div>
        </div>

        {/* Date and Time */}
        <div className="bg-gray-50 rounded-lg p-4">
          <h3 className="font-medium text-gray-900 mb-2">Időpont</h3>
          <div className="flex items-center space-x-4 text-sm text-gray-600">
            <div className="flex items-center">
              <CalendarIcon className="h-4 w-4 mr-1" />
              {bookingData.date && formatDate(bookingData.date)}
            </div>
            <div className="flex items-center">
              <ClockIcon className="h-4 w-4 mr-1" />
              {bookingData.startTime} - {bookingData.startTime && calculateEndTime(bookingData.startTime, service.duration)}
            </div>
          </div>
        </div>

        {/* Notes */}
        {bookingData.notes && (
          <div className="bg-gray-50 rounded-lg p-4">
            <h3 className="font-medium text-gray-900 mb-2">Megjegyzés</h3>
            <p className="text-sm text-gray-600">{bookingData.notes}</p>
          </div>
        )}

        {/* Total */}
        <div className="border-t pt-4">
          <div className="flex items-center justify-between text-lg font-medium text-gray-900">
            <span>Összesen:</span>
            <span>{service.price.toLocaleString('hu-HU')} Ft</span>
          </div>
        </div>

        {/* Confirm Button */}
        <button
          onClick={onConfirm}
          className="w-full flex justify-center py-3 px-4 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
        >
          Foglalás megerősítése
        </button>
      </div>
    </div>
  );
}