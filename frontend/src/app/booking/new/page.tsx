'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { serviceProviderApi, serviceApi, bookingApi } from '@/lib/api';
import { ServiceProvider, Service, AvailableSlots } from '@/lib/types';
import ProviderSelection from '@/components/booking/ProviderSelection';
import ServiceSelection from '@/components/booking/ServiceSelection';
import DateTimeSelection from '@/components/booking/DateTimeSelection';
import BookingConfirmation from '@/components/booking/BookingConfirmation';
import BookingSteps from '@/components/booking/BookingSteps';
import toast from 'react-hot-toast';

type BookingStep = 'provider' | 'service' | 'datetime' | 'confirmation';

interface BookingData {
  providerId?: string;
  serviceId?: string;
  date?: string;
  startTime?: string;
  notes?: string;
}

export default function NewBookingPage() {
  const router = useRouter();
  const [currentStep, setCurrentStep] = useState<BookingStep>('provider');
  const [bookingData, setBookingData] = useState<BookingData>({});
  const [providers, setProviders] = useState<ServiceProvider[]>([]);
  const [services, setServices] = useState<Service[]>([]);
  const [availableSlots, setAvailableSlots] = useState<AvailableSlots | null>(null);
  const [, setLoading] = useState(false);

  useEffect(() => {
    fetchProviders();
  }, []);

  const fetchProviders = async () => {
    try {
      const response = await serviceProviderApi.getAll();
      setProviders(response.data.data.data || []);
    } catch (error) {
      console.error('Failed to fetch providers:', error);
      setProviders([]);
      toast.error('Szolgáltatók betöltése sikertelen');
    }
  };

  const fetchServices = async (providerId: string) => {
    try {
      const response = await serviceApi.getByProvider(providerId);
      setServices(response.data.data || []);
    } catch (error) {
      console.error('Failed to fetch services:', error);
      setServices([]);
      toast.error('Szolgáltatások betöltése sikertelen');
    }
  };

  const fetchAvailableSlots = async (serviceId: string, date: string) => {
    try {
      const response = await serviceApi.getAvailableSlots(serviceId, date);
      setAvailableSlots(response.data.data);
    } catch (error) {
      console.error('Failed to fetch available slots:', error);
      setAvailableSlots(null);
      toast.error('Szabad időpontok betöltése sikertelen');
    }
  };

  const handleProviderSelect = async (provider: ServiceProvider) => {
    setBookingData({ ...bookingData, providerId: provider.id });
    await fetchServices(provider.id);
    setCurrentStep('service');
  };

  const handleServiceSelect = (service: Service) => {
    setBookingData({ ...bookingData, serviceId: service.id });
    setCurrentStep('datetime');
  };


  const handleConfirmBooking = async (notes?: string) => {
    if (!bookingData.serviceId || !bookingData.date || !bookingData.startTime) {
      toast.error('Hiányos foglalási adatok');
      return;
    }

    try {
      setLoading(true);
      await bookingApi.create({
        serviceId: bookingData.serviceId,
        appointmentDate: bookingData.date,
        startTime: bookingData.startTime,
        notes: notes || bookingData.notes,
      });

      toast.success('Foglalás sikeresen létrehozva!');
      router.push('/customer/bookings');
    } catch (error) {
      console.error('Failed to create booking:', error);
      toast.error('Foglalás létrehozása sikertelen');
    } finally {
      setLoading(false);
    }
  };


  const selectedProvider = providers.find(p => p.id === bookingData.providerId);
  const selectedService = services.find(s => s.id === bookingData.serviceId);

  return (
    <div className="min-h-screen bg-gray-50 py-8">
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="bg-white shadow rounded-lg">
          <div className="px-6 py-8">
            <h1 className="text-2xl font-bold text-gray-900 mb-8">Új foglalás létrehozása</h1>
            
            <BookingSteps currentStep={currentStep} />

            <div className="mt-8">
              {currentStep === 'provider' && (
                <ProviderSelection
                  providers={providers}
                  onSelect={handleProviderSelect}
                />
              )}

              {currentStep === 'service' && (
                <ServiceSelection
                  services={services}
                  onSelect={handleServiceSelect}
                />
              )}

              {currentStep === 'datetime' && bookingData.serviceId && (
                <DateTimeSelection
                  serviceId={bookingData.serviceId}
                  availableSlots={availableSlots}
                  selectedDate={bookingData.date}
                  selectedTime={bookingData.startTime}
                  onDateSelect={(date: string) => {
                    setBookingData({ ...bookingData, date });
                    if (bookingData.serviceId) {
                      fetchAvailableSlots(bookingData.serviceId, date);
                    }
                  }}
                  onTimeSelect={(time: string) => {
                    setBookingData({ ...bookingData, startTime: time });
                    setCurrentStep('confirmation');
                  }}
                />
              )}

              {currentStep === 'confirmation' && selectedProvider && selectedService && (
                <BookingConfirmation
                  provider={selectedProvider}
                  service={selectedService}
                  bookingData={bookingData}
                  onConfirm={handleConfirmBooking}
                />
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}