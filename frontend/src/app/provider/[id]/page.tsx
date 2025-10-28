'use client';

import { useState, useEffect } from 'react';
import { useRouter, useParams } from 'next/navigation';
import { MapPinIcon, ClockIcon, PhoneIcon, EnvelopeIcon, BuildingOfficeIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

interface ServiceProvider {
  id: string;
  firstName: string;
  lastName: string;
  userEmail: string;
  businessName?: string;
  description?: string;
  address?: string;
  phone?: string;
  isActive: boolean;
}

interface Service {
  id: string;
  name: string;
  description: string;
  duration: number;
  price: number;
  category: string;
  serviceProviderId: string;
}

export default function ProviderProfilePage() {
  const router = useRouter();
  const params = useParams();
  const providerId = params.id as string;

  const [provider, setProvider] = useState<ServiceProvider | null>(null);
  const [services, setServices] = useState<Service[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (providerId) {
      fetchProviderProfile();
      fetchProviderServices();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [providerId]);

  const fetchProviderProfile = async () => {
    try {
      const response = await fetch(`http://localhost:5167/api/guest/guestbooking/providers/${providerId}`);
      const data = await response.json();
      if (data.success) {
        setProvider(data.data);
      } else {
        toast.error('Szolgáltató nem található');
        router.push('/services');
      }
    } catch {
      toast.error('Hiba a szolgáltató adatainak betöltésekor');
      router.push('/services');
    }
  };

  const fetchProviderServices = async () => {
    try {
      const response = await fetch(`http://localhost:5167/api/guest/guestbooking/providers/${providerId}/services`);
      const data = await response.json();
      if (data.success) {
        setServices(data.data);
      }
    } catch {
      toast.error('Hiba a szolgáltatások betöltésekor');
    } finally {
      setLoading(false);
    }
  };

  const handleBookService = (serviceId: string) => {
    router.push(`/booking?service=${serviceId}&provider=${providerId}`);
  };

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-gray-50">
        <div className="text-center">
          <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-red-600"></div>
          <p className="mt-2 text-gray-600">Szolgáltató adatainak betöltése...</p>
        </div>
      </div>
    );
  }

  if (!provider) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-gray-50">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-gray-900 mb-4">Szolgáltató nem található</h1>
          <button
            onClick={() => router.push('/services')}
            className="text-red-600 hover:text-red-500 font-medium"
          >
            ← Vissza a szolgáltatásokhoz
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50">
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        {/* Header */}
        <div className="bg-white rounded-lg shadow-sm border border-gray-200 p-6 mb-8">
          <div className="flex items-start justify-between">
            <div className="flex-1">
              <h1 className="text-3xl font-bold text-gray-900 mb-2">
                {provider.businessName || `${provider.firstName} ${provider.lastName}`}
              </h1>

              {provider.businessName && (
                <p className="text-lg text-gray-600 mb-4">
                  {provider.firstName} {provider.lastName}
                </p>
              )}

              {provider.description && (
                <p className="text-gray-600 mb-4">
                  {provider.description}
                </p>
              )}

              {/* Contact Information */}
              <div className="space-y-2">
                {provider.address && (
                  <div className="flex items-center text-gray-600">
                    <MapPinIcon className="h-5 w-5 mr-2" />
                    <span>{provider.address}</span>
                  </div>
                )}

                {provider.phone && (
                  <div className="flex items-center text-gray-600">
                    <PhoneIcon className="h-5 w-5 mr-2" />
                    <span>{provider.phone}</span>
                  </div>
                )}

                <div className="flex items-center text-gray-600">
                  <EnvelopeIcon className="h-5 w-5 mr-2" />
                  <span>{provider.userEmail}</span>
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Services Section */}
        <div className="bg-white rounded-lg shadow-sm border border-gray-200 p-6">
          <h2 className="text-2xl font-bold text-gray-900 mb-6">Szolgáltatások</h2>

          {services.length > 0 ? (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {services.map((service) => (
                <div key={service.id} className="border border-gray-200 rounded-lg p-4 hover:border-red-300 transition-colors">
                  <div className="flex justify-between items-start mb-3">
                    <div>
                      <h3 className="text-lg font-semibold text-gray-900">{service.name}</h3>
                      <span className="inline-block px-2 py-1 text-xs font-medium bg-red-100 text-red-600 rounded-full mt-1">
                        {service.category}
                      </span>
                    </div>
                    <div className="text-right">
                      <div className="text-lg font-bold text-red-600">{service.price} Ft</div>
                      <div className="text-sm text-gray-500 flex items-center">
                        <ClockIcon className="h-4 w-4 mr-1" />
                        {service.duration} perc
                      </div>
                    </div>
                  </div>

                  <p className="text-gray-600 text-sm mb-4">{service.description}</p>

                  <button
                    onClick={() => handleBookService(service.id)}
                    className="w-full py-2 px-4 bg-red-600 text-white rounded-md hover:bg-red-700 transition-colors font-medium"
                  >
                    Foglalás
                  </button>
                </div>
              ))}
            </div>
          ) : (
            <div className="text-center py-8">
              <BuildingOfficeIcon className="h-12 w-12 text-gray-400 mx-auto mb-4" />
              <h3 className="text-lg font-medium text-gray-900 mb-2">Nincsenek elérhető szolgáltatások</h3>
              <p className="text-gray-600">A szolgáltató jelenleg nem kínál szolgáltatásokat.</p>
            </div>
          )}
        </div>

        {/* Back Button */}
        <div className="mt-8 text-center">
          <button
            onClick={() => router.push('/services')}
            className="text-red-600 hover:text-red-500 font-medium"
          >
            ← Vissza a szolgáltatásokhoz
          </button>
        </div>
      </div>
    </div>
  );
}