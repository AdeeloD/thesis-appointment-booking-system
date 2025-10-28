'use client';

import { useEffect, useState, useCallback } from 'react';
import { serviceApi, serviceProviderApi, unwrapApiResponse } from '@/lib/api';
import { useAuthStore } from '@/store/auth';
import { Service } from '@/lib/types';
import ServiceCard from '@/components/provider/ServiceCard';
import AddServiceModal from '@/components/provider/AddServiceModal';
import { PlusIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

interface ServiceProvider {
  id: string;
  userId?: string;
}

export default function ServicesPage() {
  const { user } = useAuthStore();
  const [services, setServices] = useState<Service[]>([]);
  const [loading, setLoading] = useState(true);
  const [isModalOpen, setIsModalOpen] = useState(false);

  useEffect(() => {
    if (user) {
      fetchServices();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user]);

  const fetchServices = useCallback(async () => {
    try {
      setLoading(true);

      // For TeamMember, use the serviceProvider from user object
      // For ServiceProvider, fetch from API using userId
      let userProvider: ServiceProvider | null = null;

      if (user?.serviceProvider) {
        // User already has serviceProvider data (ServiceProvider or TeamMember)
        userProvider = user.serviceProvider;
      } else if (user?.role === 'ServiceProvider') {
        // Fallback: fetch provider data from API
        const providerResponse = await serviceProviderApi.getAll(1, 10, false);
        const paginatedData = unwrapApiResponse(providerResponse);
        const providers = paginatedData.data || paginatedData;
        userProvider = providers.find((p: ServiceProvider) => p.userId === user?.id);
      }

      if (userProvider) {
        const response = await serviceApi.getByProvider(userProvider.id);
        setServices(unwrapApiResponse(response));
      } else {
        setServices([]);
      }
    } catch (error) {
      console.error('Failed to fetch services:', error);
      setServices([]);
    } finally {
      setLoading(false);
    }
  }, [user]);

  const handleAddService = async (serviceData: Partial<Service>) => {
    // TeamMembers cannot add services
    if (user?.role === 'TeamMember') {
      toast.error('Munkatársak nem adhatnak hozzá szolgáltatásokat');
      return;
    }

    try {
      const createServiceDto = {
        name: serviceData.name,
        description: serviceData.description,
        duration: serviceData.duration,
        price: serviceData.price,
        category: serviceData.category
      };

      const response = await serviceApi.create(createServiceDto);
      setServices([...services, unwrapApiResponse(response)]);
      setIsModalOpen(false);
      toast.success('Szolgáltatás sikeresen hozzáadva!');
      fetchServices();
    } catch (error: unknown) {
      console.error('Failed to add service:', error);
      const apiError = error as { response?: { data?: { message?: string } } };
      const errorMessage = apiError.response?.data?.message || 'Hiba történt a szolgáltatás hozzáadása során. Kérjük próbálja újra.';
      toast.error(errorMessage);
    }
  };

  const handleEditService = async (serviceId: string, serviceData: Partial<Service>) => {
    // TeamMembers cannot edit services
    if (user?.role === 'TeamMember') {
      toast.error('Munkatársak nem módosíthatják a szolgáltatásokat');
      return;
    }

    try {
      const response = await serviceApi.update(serviceId, serviceData);
      setServices(services.map(service =>
        service.id === serviceId ? unwrapApiResponse(response) : service
      ));
      toast.success('Szolgáltatás sikeresen frissítve!');
    } catch (error: unknown) {
      console.error('Failed to edit service:', error);
      const apiError = error as { response?: { data?: { message?: string } } };
      const errorMessage = apiError.response?.data?.message || 'Hiba történt a szolgáltatás frissítése során.';
      toast.error(errorMessage);
    }
  };

  const handleDeleteService = async (serviceId: string) => {
    // TeamMembers cannot delete services
    if (user?.role === 'TeamMember') {
      toast.error('Munkatársak nem törölhetnek szolgáltatásokat');
      return;
    }

    try {
      await serviceApi.delete(serviceId);
      setServices(services.filter(service => service.id !== serviceId));
      toast.success('Szolgáltatás sikeresen törölve!');
    } catch (error: unknown) {
      console.error('Failed to delete service:', error);
      const apiError = error as { response?: { data?: { message?: string } } };
      const errorMessage = apiError.response?.data?.message || 'Hiba történt a szolgáltatás törlése során.';
      toast.error(errorMessage);
    }
  };

  return (
    <div>
      <div className="sm:flex sm:items-center">
        <div className="sm:flex-auto">
          <h1 className="text-2xl font-semibold text-gray-900">Szolgáltatások</h1>
          <p className="mt-2 text-sm text-gray-700">Kezelje a szolgáltatásokat és árakat.</p>
        </div>
        {user?.role !== 'TeamMember' && (
        <div className="mt-4 sm:mt-0 sm:ml-16 sm:flex-none">
          <button
              onClick={() => setIsModalOpen(true)}
              className="inline-flex items-center px-4 py-2 border border-transparent shadow-sm text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700"
            >
              <PlusIcon className="h-4 w-4 mr-2" />
              Új szolgáltatás
            </button>
        </div>
        )}
      </div>

      {loading ? (
        <div className="mt-8 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
          {[1, 2, 3].map((i) => (
            <div key={i} className="bg-white overflow-hidden shadow rounded-lg animate-pulse">
              <div className="p-6">
                <div className="h-4 bg-gray-200 rounded mb-2"></div>
                <div className="h-3 bg-gray-200 rounded mb-4"></div>
                <div className="h-8 bg-gray-200 rounded"></div>
              </div>
            </div>
          ))}
        </div>
      ) : (
        <div className="mt-8 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
          {services.map((service) => (
            <ServiceCard
              key={service.id}
              service={service}
              onEdit={handleEditService}
              onDelete={handleDeleteService}
            />
          ))}
        </div>
      )}

      {services.length === 0 && !loading && (
        <div className="text-center py-12">
          <svg
            className="mx-auto h-12 w-12 text-gray-400"
            fill="none"
            viewBox="0 0 24 24"
            stroke="currentColor"
          >
            <path
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeWidth={2}
              d="M9 5H7a2 2 0 00-2 2v10a2 2 0 002 2h8a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2"
            />
          </svg>
          <h3 className="mt-2 text-sm font-medium text-gray-900">Nincsenek szolgáltatások</h3>
          <p className="mt-1 text-sm text-gray-500">Kezdjen el egy új szolgáltatás hozzáadásával.</p>
  
        </div>
      )}

      <AddServiceModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onAdd={handleAddService}
      />
    </div>
  );
}