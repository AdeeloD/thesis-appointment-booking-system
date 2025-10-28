'use client';

import { useState, useEffect } from 'react';
import { CalendarIcon, ClockIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

interface DateTimeSelectionProps {
  serviceId: string;
  selectedDate?: string;
  selectedTime?: string;
  onDateSelect: (date: string) => void;
  onTimeSelect: (time: string) => void;
}

export default function DateTimeSelection({
  serviceId,
  selectedDate,
  selectedTime,
  onDateSelect,
  onTimeSelect
}: DateTimeSelectionProps) {
  const [notes, setNotes] = useState('');
  const [availableTimes, setAvailableTimes] = useState<string[]>([]);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (selectedDate && serviceId) {
      fetchAvailableSlots();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedDate, serviceId]);

  const fetchAvailableSlots = async () => {
    try {
      setLoading(true);
      const response = await fetch(
        `${process.env.NEXT_PUBLIC_API_URL}/guest/GuestBooking/services/${serviceId}/available-slots?date=${selectedDate}`
      );

      if (!response.ok) {
        throw new Error('Failed to fetch available slots');
      }

      const data = await response.json();
      setAvailableTimes(data.data || []);

      if (!data.data || data.data.length === 0) {
        toast.error('Ezen a napon nincs elérhető időpont');
      }
    } catch (error) {
      console.error('Error fetching available slots:', error);
      toast.error('Hiba történt az időpontok betöltésekor');
      setAvailableTimes([]);
    } finally {
      setLoading(false);
    }
  };

  const handleDateChange = (date: string) => {
    onDateSelect(date);
    onTimeSelect(''); // Reset selected time when date changes
  };

  return (
    <div>
      <h2 className="text-lg font-medium text-gray-900 mb-6">Válassza ki a dátumot és időpontot</h2>

      <div className="space-y-6">
        {/* Date Selection */}
        <div>
          <label htmlFor="date" className="block text-sm font-medium text-gray-700 mb-2">
            <CalendarIcon className="inline h-4 w-4 mr-1" />
            Dátum
          </label>
          <input
            type="date"
            id="date"
            value={selectedDate || ''}
            onChange={(e) => handleDateChange(e.target.value)}
            min={new Date().toISOString().split('T')[0]}
            className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
          />
        </div>

        {/* Time Selection */}
        {selectedDate && (
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-2">
              <ClockIcon className="inline h-4 w-4 mr-1" />
              Időpont
            </label>

            {loading ? (
              <div className="flex items-center justify-center py-8">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-blue-600"></div>
              </div>
            ) : availableTimes.length > 0 ? (
              <div className="grid grid-cols-4 gap-3">
                {availableTimes.map((time) => (
                  <button
                    key={time}
                    onClick={() => onTimeSelect(time)}
                    className={`px-3 py-2 text-sm font-medium rounded-md border ${
                      selectedTime === time
                        ? 'bg-red-600 text-white border-red-600'
                        : 'bg-white text-gray-700 border-gray-300 hover:bg-gray-50'
                    }`}
                  >
                    {time}
                  </button>
                ))}
              </div>
            ) : (
              <div className="text-center py-8 text-gray-500">
                <p>Ezen a napon nincs elérhető időpont</p>
              </div>
            )}
          </div>
        )}

        {/* Notes */}
        <div>
          <label htmlFor="notes" className="block text-sm font-medium text-gray-700 mb-2">
            Megjegyzés (opcionális)
          </label>
          <textarea
            id="notes"
            rows={3}
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
            className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
            placeholder="Egyéb kérések vagy megjegyzések..."
          />
        </div>
      </div>
    </div>
  );
}