import { Booking, BookingStatus } from '@/lib/types';
import { format } from 'date-fns';
import { hu } from 'date-fns/locale';

interface BookingDetailsProps {
  booking: Booking;
}

const statusColors = {
  [BookingStatus.PENDING]: 'bg-yellow-100 text-yellow-800',
  [BookingStatus.CONFIRMED]: 'bg-green-100 text-green-800',
  [BookingStatus.CANCELLED]: 'bg-red-100 text-red-800',
  [BookingStatus.COMPLETED]: 'bg-blue-100 text-blue-800',
};

const statusLabels = {
  [BookingStatus.PENDING]: 'Függőben',
  [BookingStatus.CONFIRMED]: 'Megerősítve',
  [BookingStatus.CANCELLED]: 'Lemondva',
  [BookingStatus.COMPLETED]: 'Befejezve',
};

export default function BookingDetails({ booking }: BookingDetailsProps) {
  const appointmentDate = new Date(booking.appointmentDate);

  return (
    <div className="space-y-6">
      <div>
        <h3 className="text-sm font-medium text-gray-500 mb-2">Státusz</h3>
        <span
          className={`inline-flex items-center px-3 py-1 rounded-full text-sm font-medium ${
            statusColors[booking.status]
          }`}
        >
          {statusLabels[booking.status]}
        </span>
      </div>

      <div>
        <h3 className="text-sm font-medium text-gray-500 mb-2">Szolgáltatás</h3>
        <p className="text-lg font-medium text-gray-900">
          {booking.service?.name || 'N/A'}
        </p>
        {booking.service?.serviceProvider?.businessName && (
          <p className="text-sm text-gray-600">
            {booking.service.serviceProvider.businessName}
          </p>
        )}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">Időpont</h3>
          <p className="text-base text-gray-900">
            {format(appointmentDate, 'yyyy. MMMM d. (eeee)', { locale: hu })}
          </p>
          <p className="text-base text-gray-900">
            {booking.startTime} - {booking.endTime}
          </p>
        </div>

        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">Ár</h3>
          <p className="text-lg font-medium text-gray-900">
            {booking.service?.price
              ? `${booking.service.price.toLocaleString('hu-HU')} Ft`
              : 'N/A'}
          </p>
        </div>
      </div>

      {booking.customerName && (
        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">Ügyfél</h3>
          <p className="text-base text-gray-900">
            {booking.customerName}
          </p>
          <p className="text-sm text-gray-600">{booking.customerEmail}</p>
          {booking.customerPhone && (
            <p className="text-sm text-gray-600">{booking.customerPhone}</p>
          )}
        </div>
      )}

      {booking.notes && (
        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">Megjegyzés</h3>
          <p className="text-base text-gray-900">{booking.notes}</p>
        </div>
      )}

      {booking.cancellationReason && (
        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">
            Lemondás oka
          </h3>
          <p className="text-base text-gray-900">{booking.cancellationReason}</p>
        </div>
      )}

      <div className="grid grid-cols-1 md:grid-cols-2 gap-6 pt-4 border-t border-gray-200">
        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">
            Létrehozva
          </h3>
          <p className="text-sm text-gray-900">
            {format(new Date(booking.createdAt), 'yyyy. MM. dd. HH:mm', {
              locale: hu,
            })}
          </p>
        </div>

        <div>
          <h3 className="text-sm font-medium text-gray-500 mb-2">
            Utoljára módosítva
          </h3>
          <p className="text-sm text-gray-900">
            {format(new Date(booking.updatedAt), 'yyyy. MM. dd. HH:mm', {
              locale: hu,
            })}
          </p>
        </div>
      </div>
    </div>
  );
}
