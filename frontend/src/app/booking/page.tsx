'use client';

import { useState, useEffect } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import toast from 'react-hot-toast';

interface ServiceProvider {
  id: string;
  businessName: string;
  userFirstName: string;
  userLastName: string;
  address: string;
  city: string;
}

interface Service {
  id: string;
  name: string;
  description: string;
  duration: number;
  price: number;
  category: string;
  serviceProvider: ServiceProvider;
}

interface BookingData {
  customerName: string;
  customerEmail: string;
  customerPhone: string;
  serviceId: string;
  appointmentDate: string;
  startTime: string;
  notes: string;
}

export default function BookingPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const preselectedServiceId = searchParams.get('service');
  const preselectedProviderId = searchParams.get('provider');

  const [services, setServices] = useState<Service[]>([]);
  const [filteredServices, setFilteredServices] = useState<Service[]>([]);
  const [selectedService, setSelectedService] = useState<Service | null>(null);
  const [availableSlots, setAvailableSlots] = useState<string[]>([]);
  const [loading, setLoading] = useState(false);
  const [selectedProvider, setSelectedProvider] = useState<string>('');
  const [bookingData, setBookingData] = useState<BookingData>({
    customerName: '',
    customerEmail: '',
    customerPhone: '',
    serviceId: preselectedServiceId || '',
    appointmentDate: '',
    startTime: '',
    notes: ''
  });

  useEffect(() => {
    fetchServices();
  }, []);

  useEffect(() => {
    if (preselectedServiceId && filteredServices.length > 0) {
      const service = filteredServices.find(s => s.id === preselectedServiceId);
      if (service) {
        setSelectedService(service);
      }
    }
  }, [preselectedServiceId, filteredServices]);

  useEffect(() => {
    if (preselectedProviderId) {
      setSelectedProvider(preselectedProviderId);
    }
  }, [preselectedProviderId]);

  useEffect(() => {
    filterServices();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [services, selectedProvider]);

  const filterServices = () => {
    let filtered = services;

    if (selectedProvider) {
      filtered = filtered.filter(service =>
        service.serviceProvider.id === selectedProvider
      );
    }

    setFilteredServices(filtered);
  };

  const fetchServices = async () => {
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const response = await fetch(`${apiUrl}/guest/GuestBooking/services`);
      const data = await response.json();
      if (data.success) {
        setServices(data.data);
      } else {
        console.error('Failed to fetch services:', response.status);
        setServices([]);
      }
    } catch (error) {
      console.error('Error fetching services:', error);
      toast.error('Hiba a szolgáltatások betöltésekor');
      setServices([]);
    }
  };

  const fetchAvailableSlots = async (serviceId: string, date: string) => {
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const url = `${apiUrl}/guest/GuestBooking/services/${serviceId}/available-slots?date=${date}`;
      console.log('Fetching available slots from:', url);
      console.log('Service ID:', serviceId);
      console.log('Date:', date);

      const response = await fetch(url);

      console.log('Response received');
      console.log('Response status:', response.status);
      console.log('Response ok:', response.ok);

      if (!response.ok) {
        const errorText = await response.text();
        console.error('Failed to fetch available slots:', {
          status: response.status,
          statusText: response.statusText,
          error: errorText
        });
        toast.error(`Hiba az időpontok betöltésekor: ${response.status} - ${response.statusText}`);
        setAvailableSlots([]);
        return;
      }

      const data = await response.json();
      console.log('Available slots data:', data);

      if (data.success) {
        setAvailableSlots(data.data);
      } else {
        console.error('Failed to fetch available slots - success false:', data);
        toast.error('Nem sikerült betölteni az időpontokat');
        setAvailableSlots([]);
      }
    } catch (error) {
      console.error('Error fetching available slots (catch block):', error);
      toast.error('Hálózati hiba történt az időpontok betöltésekor');
      setAvailableSlots([]);
    }
  };

  const handleServiceSelect = (service: Service) => {
    setSelectedService(service);
    setBookingData(prev => ({ ...prev, serviceId: service.id }));
    setAvailableSlots([]);
  };

  const handleDateChange = (date: string) => {
    setBookingData(prev => ({ ...prev, appointmentDate: date, startTime: '' }));
    if (selectedService && date) {
      fetchAvailableSlots(selectedService.id, date);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);

    console.log('=== BOOKING SUBMISSION ===');
    console.log('Booking data being sent:', bookingData);

    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const url = `${apiUrl}/guest/GuestBooking`;

      // Convert appointmentDate to ISO string with UTC time (midnight)
      const appointmentDateUTC = new Date(bookingData.appointmentDate + 'T00:00:00Z').toISOString();

      const payload = {
        customerName: bookingData.customerName,
        customerEmail: bookingData.customerEmail,
        customerPhone: bookingData.customerPhone || '',
        serviceId: bookingData.serviceId,
        appointmentDate: appointmentDateUTC,
        startTime: bookingData.startTime,
        notes: bookingData.notes || ''
      };

      console.log('API URL:', url);
      console.log('Original booking data:', bookingData);
      console.log('Converted appointmentDate:', appointmentDateUTC);
      console.log('Request payload:', payload);
      console.log('Request body:', JSON.stringify(payload, null, 2));

      const response = await fetch(url, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify(payload),
      });

      console.log('Response status:', response.status);
      console.log('Response ok:', response.ok);

      const data = await response.json();
      console.log('Response data:', data);

      if (data.success || response.ok) {
        toast.success('Foglalás sikeresen létrehozva! Hamarosan kap egy megerősítő e-mailt.');
        router.push('/booking/success');
      } else {
        const errorMsg = data.message || data.errors?.join(', ') || 'Hiba a foglalás létrehozásakor';
        console.error('Booking failed:', errorMsg);
        toast.error(errorMsg);
      }
    } catch (error) {
      console.error('Error creating booking:', error);
      toast.error('Hálózati hiba történt a foglalás során');
    } finally {
      setLoading(false);
    }
  };

  const getTomorrowDate = () => {
    const tomorrow = new Date();
    tomorrow.setDate(tomorrow.getDate() + 1);
    return tomorrow.toISOString().split('T')[0];
  };

  return (
    <div className="min-h-screen bg-gray-50 py-12 px-4 sm:px-6 lg:px-8">
      <div className="max-w-3xl mx-auto">
        <div className="text-center mb-8">
          <h1 className="text-3xl font-bold text-gray-900">Időpontfoglalás</h1>
          <p className="mt-2 text-gray-600">Válasszon szolgáltatást és időpontot</p>
        </div>

        <div className="bg-white shadow rounded-lg p-6">
          <form onSubmit={handleSubmit} className="space-y-6">

            {/* Service Selection */}
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-4">
                {preselectedServiceId ? 'Kiválasztott szolgáltatás' : 'Válasszon szolgáltatást'}
              </label>
              {preselectedServiceId && selectedService ? (
                <div className="border border-red-500 bg-red-50 rounded-lg p-4 mb-4">
                  <h3 className="font-medium text-gray-900">{selectedService.name}</h3>
                  <p className="text-sm text-gray-500 mt-1">{selectedService.description}</p>
                  <div className="mt-2 flex justify-between items-center">
                    <span className="text-sm text-gray-600">{selectedService.duration} perc</span>
                    <span className="font-semibold text-red-600">{selectedService.price} Ft</span>
                  </div>
                  <button
                    onClick={() => {
                      setSelectedService(null);
                      setBookingData(prev => ({ ...prev, serviceId: '' }));
                      setAvailableSlots([]);
                    }}
                    className="mt-2 text-sm text-red-600 hover:text-red-500"
                  >
                    Más szolgáltatás választása
                  </button>
                </div>
              ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  {filteredServices.map((service) => (
                    <div
                      key={service.id}
                      onClick={() => handleServiceSelect(service)}
                      className={`border rounded-lg p-4 cursor-pointer transition-colors ${
                        selectedService?.id === service.id
                          ? 'border-red-500 bg-red-50'
                          : 'border-gray-200 hover:border-gray-300'
                      }`}
                    >
                      <h3 className="font-medium text-gray-900">{service.name}</h3>
                      <p className="text-sm text-gray-500 mt-1">{service.description}</p>
                      <p className="text-xs text-gray-400 mt-1">
                        {service.serviceProvider?.businessName ||
                         `${service.serviceProvider?.userFirstName} ${service.serviceProvider?.userLastName}`}
                        {service.serviceProvider?.city && ` - ${service.serviceProvider.city}`}
                      </p>
                      <div className="mt-2 flex justify-between items-center">
                        <span className="text-sm text-gray-600">{service.duration} perc</span>
                        <span className="font-semibold text-red-600">{service.price} Ft</span>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Date Selection */}
            {selectedService && (
              <div>
                <label htmlFor="date" className="block text-sm font-medium text-gray-700">
                  Válasszon dátumot
                </label>
                <input
                  type="date"
                  id="date"
                  min={getTomorrowDate()}
                  value={bookingData.appointmentDate}
                  onChange={(e) => handleDateChange(e.target.value)}
                  className="mt-1 block w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-red-500 focus:border-red-500"
                  required
                />
              </div>
            )}

            {/* Time Selection */}
            {bookingData.appointmentDate && (
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Elérhető időpontok
                </label>
                {availableSlots.length > 0 ? (
                  <div>
                    <div className="grid grid-cols-3 md:grid-cols-4 gap-2">
                      {availableSlots.map((slot) => (
                        <button
                          key={slot}
                          type="button"
                          onClick={() => setBookingData(prev => ({ ...prev, startTime: slot }))}
                          className={`py-2 px-3 text-sm rounded border transition-colors ${
                            bookingData.startTime === slot
                              ? 'bg-red-600 text-white border-red-600'
                              : 'bg-white text-gray-700 border-gray-300 hover:border-red-300 hover:bg-red-50'
                          }`}
                        >
                          {slot}
                        </button>
                      ))}
                    </div>
                    {selectedService && (
                      <p className="text-sm text-gray-500 mt-2">
                        Szolgáltatás időtartama: {selectedService.duration} perc
                      </p>
                    )}
                  </div>
                ) : (
                  <div className="text-center py-8 bg-gray-50 rounded-lg">
                    <p className="text-gray-500 mb-2">Nincs elérhető időpont ezen a napon</p>
                    <p className="text-sm text-gray-400">
                      Válasszon másik dátumot vagy ellenőrizze a szolgáltató munkaidejét
                    </p>
                  </div>
                )}
              </div>
            )}

            {/* Customer Information */}
            {bookingData.startTime && (
              <div className="space-y-4">
                <h3 className="text-lg font-medium text-gray-900">Adatok megadása</h3>
                
                <div>
                  <label htmlFor="name" className="block text-sm font-medium text-gray-700">
                    Név *
                  </label>
                  <input
                    type="text"
                    id="name"
                    value={bookingData.customerName}
                    onChange={(e) => setBookingData(prev => ({ ...prev, customerName: e.target.value }))}
                    className="mt-1 block w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-red-500 focus:border-red-500"
                    required
                  />
                </div>

                <div>
                  <label htmlFor="email" className="block text-sm font-medium text-gray-700">
                    E-mail cím *
                  </label>
                  <input
                    type="email"
                    id="email"
                    value={bookingData.customerEmail}
                    onChange={(e) => setBookingData(prev => ({ ...prev, customerEmail: e.target.value }))}
                    className="mt-1 block w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-red-500 focus:border-red-500"
                    required
                  />
                </div>

                <div>
                  <label htmlFor="phone" className="block text-sm font-medium text-gray-700">
                    Telefonszám
                  </label>
                  <input
                    type="tel"
                    id="phone"
                    value={bookingData.customerPhone}
                    onChange={(e) => setBookingData(prev => ({ ...prev, customerPhone: e.target.value }))}
                    className="mt-1 block w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-red-500 focus:border-red-500"
                  />
                </div>

                <div>
                  <label htmlFor="notes" className="block text-sm font-medium text-gray-700">
                    Megjegyzés
                  </label>
                  <textarea
                    id="notes"
                    rows={3}
                    value={bookingData.notes}
                    onChange={(e) => setBookingData(prev => ({ ...prev, notes: e.target.value }))}
                    className="mt-1 block w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-red-500 focus:border-red-500"
                    placeholder="Egyéb kérések, megjegyzések..."
                  />
                </div>

                <div className="flex gap-4">
                  <button
                    type="button"
                    onClick={() => router.push('/')}
                    className="flex-1 py-2 px-4 border border-gray-300 rounded-md text-gray-700 hover:bg-gray-50"
                  >
                    Mégse
                  </button>
                  <button
                    type="submit"
                    disabled={loading}
                    className="flex-1 py-2 px-4 bg-red-600 text-white rounded-md hover:bg-red-700 disabled:opacity-50"
                  >
                    {loading ? 'Foglalás...' : 'Foglalás leadása'}
                  </button>
                </div>
              </div>
            )}
          </form>
        </div>
      </div>
    </div>
  );
}