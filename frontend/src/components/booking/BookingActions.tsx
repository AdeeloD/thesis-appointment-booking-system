import { useState } from 'react';
import { Booking, BookingStatus } from '@/lib/types';

interface BookingActionsProps {
  booking: Booking;
  onCancel: (reason?: string) => void;
  onReschedule: () => void;
}

export default function BookingActions({
  booking,
  onCancel,
  onReschedule,
}: BookingActionsProps) {
  const [showCancelModal, setShowCancelModal] = useState(false);
  const [cancellationReason, setCancellationReason] = useState('');

  const canCancel = [BookingStatus.PENDING, BookingStatus.CONFIRMED].includes(
    booking.status
  );
  const canReschedule = [
    BookingStatus.PENDING,
    BookingStatus.CONFIRMED,
  ].includes(booking.status);

  const handleCancelSubmit = () => {
    onCancel(cancellationReason);
    setShowCancelModal(false);
    setCancellationReason('');
  };

  return (
    <>
      <div className="flex flex-col sm:flex-row gap-3">
        {canReschedule && (
          <button
            onClick={onReschedule}
            className="flex-1 px-4 py-2 border border-gray-300 rounded-md text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
          >
            Időpont módosítása
          </button>
        )}

        {canCancel && (
          <button
            onClick={() => setShowCancelModal(true)}
            className="flex-1 px-4 py-2 border border-red-300 rounded-md text-sm font-medium text-red-700 bg-white hover:bg-red-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
          >
            Foglalás lemondása
          </button>
        )}
      </div>

      {showCancelModal && (
        <div className="fixed inset-0 bg-gray-500 bg-opacity-75 flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-lg max-w-md w-full p-6">
            <h3 className="text-lg font-medium text-gray-900 mb-4">
              Foglalás lemondása
            </h3>
            <p className="text-sm text-gray-500 mb-4">
              Biztos, hogy le szeretné mondani ezt a foglalást? Ezt a műveletet nem lehet visszavonni.
            </p>

            <div className="mb-4">
              <label
                htmlFor="cancellationReason"
                className="block text-sm font-medium text-gray-700 mb-2"
              >
                Lemondás oka (opcionális)
              </label>
              <textarea
                id="cancellationReason"
                rows={3}
                className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500"
                placeholder="Pl. Váratlan program miatt nem tudok elmenni..."
                value={cancellationReason}
                onChange={(e) => setCancellationReason(e.target.value)}
              />
            </div>

            <div className="flex gap-3">
              <button
                onClick={() => {
                  setShowCancelModal(false);
                  setCancellationReason('');
                }}
                className="flex-1 px-4 py-2 border border-gray-300 rounded-md text-sm font-medium text-gray-700 bg-white hover:bg-gray-50"
              >
                Mégsem
              </button>
              <button
                onClick={handleCancelSubmit}
                className="flex-1 px-4 py-2 border border-transparent rounded-md text-sm font-medium text-white bg-red-600 hover:bg-red-700"
              >
                Lemondás megerősítése
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
