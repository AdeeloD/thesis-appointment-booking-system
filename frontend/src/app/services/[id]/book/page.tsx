'use client';

import { useState, useEffect, use } from 'react';
import { useRouter } from 'next/navigation';
import { useAuthStore } from '@/store/auth';
import { UserRole } from '@/lib/types';
import Link from 'next/link';

interface BookingPageProps {
  params: Promise<{
    id: string;
  }>;
}

interface Service {
  id: string;
  name: string;
  description: string;
  duration: number;
  price: number;
  category: string;
  serviceProvider: {
    businessName: string;
  };
}

interface TimeSlot {
  startTime: string;
  endTime: string;
  isAvailable: boolean;
}

interface AvailableSlots {
  date: string;
  slots: TimeSlot[];
}

export default function BookService({ params }: BookingPageProps) {
  const unwrappedParams = use(params);
  const router = useRouter();
  const { user, token, isAuthenticated } = useAuthStore();
  const [service, setService] = useState<Service | null>(null);
  const [loading, setLoading] = useState(true);
  const [selectedDate, setSelectedDate] = useState('');
  const [selectedTimeSlot, setSelectedTimeSlot] = useState<TimeSlot | null>(null);
  const [availableSlots, setAvailableSlots] = useState<AvailableSlots | null>(null);
  const [notes, setNotes] = useState('');
  const [bookingLoading, setBookingLoading] = useState(false);

  useEffect(() => {
    if (!isAuthenticated) {
      router.push('/login');
      return;
    }

    if (user?.role !== UserRole.Customer) {
      router.push('/');
      return;
    }

    fetchService();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isAuthenticated, user, router, unwrappedParams.id]);

  useEffect(() => {
    if (selectedDate) {
      fetchAvailableSlots();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedDate]);

  const fetchService = async () => {
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const response = await fetch(`${apiUrl}/services/${unwrappedParams.id}`);
      if (response.ok) {
        const data = await response.json();
        setService(data.data);
      }
    } catch (error) {
      console.error('Error fetching service:', error);
    } finally {
      setLoading(false);
    }
  };

  const fetchAvailableSlots = async () => {
    if (!selectedDate) return;

    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const response = await fetch(
        `${apiUrl}/services/${unwrappedParams.id}/available-slots?date=${selectedDate}`
      );
      if (response.ok) {
        const data = await response.json();
        setAvailableSlots(data.data);
      }
    } catch (error) {
      console.error('Error fetching available slots:', error);
    }
  };

  const handleBooking = async () => {
    if (!selectedTimeSlot || !selectedDate) {
      alert('Kérjük, válasszon dátumot és időpontot!');
      return;
    }

    setBookingLoading(true);
    try {
      const bookingData = {
        serviceId: unwrappedParams.id,
        appointmentDate: selectedDate,
        startTime: selectedTimeSlot.startTime,
        notes: notes
      };

      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const response = await fetch(`${apiUrl}/bookings`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify(bookingData)
      });

      if (response.ok) {
        alert('Foglalás sikeresen létrehozva!');
        router.push('/customer/dashboard');
      } else {
        const error = await response.json();
        alert(`Hiba a foglalás során: ${error.message}`);
      }
    } catch (error) {
      console.error('Error creating booking:', error);
      alert('Hiba történt a foglalás során');
    } finally {
      setBookingLoading(false);
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <div className="animate-spin rounded-full h-12 w-12 border-4 border-red-200 border-t-red-600"></div>
      </div>
    );
  }

  if (!service) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-gray-900 mb-4">Szolgáltatás nem található</h1>
          <Link href="/services" className="text-red-600 hover:text-red-500">
            Vissza a szolgáltatásokhoz
          </Link>
        </div>
      </div>
    );
  }

  const today = new Date().toISOString().split('T')[0];
  const maxDate = new Date();
  maxDate.setDate(maxDate.getDate() + 30);
  const maxDateStr = maxDate.toISOString().split('T')[0];

  return (
    <div className="min-h-screen bg-gray-50 py-8">
      <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8">
        {/* Breadcrumb */}
        <nav className="flex mb-8" aria-label="Breadcrumb">
          <ol className="inline-flex items-center space-x-1 md:space-x-3">
            <li className="inline-flex items-center">
              <Link href="/" className="text-gray-700 hover:text-gray-900">Főoldal</Link>
            </li>
            <li>
              <div className="flex items-center">
                <span className="mx-2 text-gray-400">/</span>
                <Link href="/services" className="text-gray-700 hover:text-gray-900">Szolgáltatások</Link>
              </div>
            </li>
            <li>
              <div className="flex items-center">
                <span className="mx-2 text-gray-400">/</span>
                <Link href={`/services/${service.id}`} className="text-gray-700 hover:text-gray-900">
                  {service.name}
                </Link>
              </div>
            </li>
            <li aria-current="page">
              <div className="flex items-center">
                <span className="mx-2 text-gray-400">/</span>
                <span className="text-gray-500">Foglalás</span>
              </div>
            </li>
          </ol>
        </nav>

        <div className="bg-white shadow-lg rounded-lg overflow-hidden">
          {/* Service Summary */}
          <div className="px-6 py-6 border-b border-gray-200">
            <h1 className="text-2xl font-bold text-gray-900 mb-2">Foglalás - {service.name}</h1>
            <div className="flex items-center justify-between">
              <div>
                <p className="text-gray-600">{service.serviceProvider.businessName}</p>
                <p className="text-sm text-gray-500">{service.duration} perc • {service.category}</p>
              </div>
              <div className="text-right">
                <p className="text-2xl font-bold text-red-600">{service.price.toLocaleString('hu-HU')} Ft</p>
              </div>
            </div>
          </div>

          {/* Booking Form */}
          <div className="px-6 py-6 space-y-6">
            {/* Date Selection */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Válasszon dátumot
              </label>
              <input
                type="date"
                value={selectedDate}
                onChange={(e) => {
                  setSelectedDate(e.target.value);
                  setSelectedTimeSlot(null);
                }}
                min={today}
                max={maxDateStr}
                className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
              />
            </div>

            {/* Time Slot Selection */}
            {selectedDate && availableSlots && (
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Válasszon időpontot
                </label>
                {availableSlots.slots.length > 0 ? (
                  <div className="grid grid-cols-3 sm:grid-cols-4 gap-2">
                    {availableSlots.slots.map((slot, index) => (
                      <button
                        key={index}
                        onClick={() => setSelectedTimeSlot(slot)}
                        disabled={!slot.isAvailable}
                        className={`px-3 py-2 text-sm rounded-md transition-colors ${
                          slot.isAvailable
                            ? selectedTimeSlot?.startTime === slot.startTime
                              ? 'bg-red-600 text-white'
                              : 'bg-gray-100 text-gray-900 hover:bg-gray-200'
                            : 'bg-gray-50 text-gray-400 cursor-not-allowed'
                        }`}
                      >
                        {slot.startTime}
                      </button>
                    ))}
                  </div>
                ) : (
                  <p className="text-gray-500">Nincs elérhető időpont ezen a napon.</p>
                )}
              </div>
            )}

            {/* Notes */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-2">
                Megjegyzések (opcionális)
              </label>
              <textarea
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                rows={3}
                className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
                placeholder="Írjon ide bármilyen speciális kérést vagy megjegyzést..."
              />
            </div>

            {/* Booking Summary */}
            {selectedTimeSlot && (
              <div className="bg-gray-50 p-4 rounded-md">
                <h3 className="font-medium text-gray-900 mb-2">Foglalási összesítő</h3>
                <div className="space-y-1 text-sm text-gray-600">
                  <p><strong>Szolgáltatás:</strong> {service.name}</p>
                  <p><strong>Dátum:</strong> {new Date(selectedDate).toLocaleDateString('hu-HU')}</p>
                  <p><strong>Időpont:</strong> {selectedTimeSlot.startTime} - {selectedTimeSlot.endTime}</p>
                  <p><strong>Időtartam:</strong> {service.duration} perc</p>
                  <p><strong>Ár:</strong> {service.price.toLocaleString('hu-HU')} Ft</p>
                </div>
              </div>
            )}

            {/* Action Buttons */}
            <div className="flex space-x-4 pt-4">
              <button
                onClick={handleBooking}
                disabled={!selectedTimeSlot || bookingLoading}
                className={`flex-1 py-3 px-4 rounded-md font-medium transition-colors ${
                  selectedTimeSlot && !bookingLoading
                    ? 'bg-red-600 text-white hover:bg-red-700'
                    : 'bg-gray-300 text-gray-500 cursor-not-allowed'
                }`}
              >
                {bookingLoading ? 'Foglalás...' : 'Foglalás megerősítése'}
              </button>
              <Link
                href={`/services/${service.id}`}
                className="flex-1 py-3 px-4 bg-gray-200 text-gray-900 rounded-md hover:bg-gray-300 transition-colors text-center font-medium"
              >
                Vissza
              </Link>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}