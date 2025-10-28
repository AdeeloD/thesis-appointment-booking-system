'use client';

import { useState, useEffect } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { MagnifyingGlassIcon, MapPinIcon, StarIcon, ClockIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';
import { getCategoryOptions, getCategoryName } from '@/lib/categories';

interface ServiceProvider {
  id: string;
  userId: string;
  businessName: string;
  description: string;
  address: string;
  phone: string;
  website?: string;
  category: string;
  isApproved: boolean;
  createdAt: string;
  updatedAt: string;
  userEmail: string;
  userFirstName: string;
  userLastName: string;
  // Legacy support
  firstName?: string;
  lastName?: string;
  email?: string;
  phoneNumber?: string;
  rating?: number;
  isActive?: boolean;
}

interface Service {
  id: string;
  name: string;
  description: string;
  duration: number;
  price: number;
  category: string;
  serviceProviderId: string;
  serviceProvider: ServiceProvider;
}

export default function ServicesPage() {
  const categories = getCategoryOptions();
  const router = useRouter();
  const searchParams = useSearchParams();
  const selectedCategory = searchParams.get('category') || '';

  const [services, setServices] = useState<Service[]>([]);
  const [filteredServices, setFilteredServices] = useState<Service[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [activeCategory, setActiveCategory] = useState(selectedCategory);
  const [cityFilter, setCityFilter] = useState('');

  useEffect(() => {
    fetchServices();
  }, []);

  useEffect(() => {
    filterServices();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [services, searchTerm, activeCategory, cityFilter]);

  const fetchServices = async () => {
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
      const response = await fetch(`${apiUrl}/guest/guestbooking/services`);

      if (!response.ok) {
        throw new Error(`HTTP error! status: ${response.status}`);
      }

      const data = await response.json();

      if (data.success) {
        setServices(data.data);
      } else {
        // If the API structure is different, try to handle it
        setServices(data.data || data || []);
      }
    } catch (error) {
      console.error('Error fetching services:', error);
      toast.error('Hiba a szolgáltatások betöltésekor');

      setServices([]);
    } finally {
      setLoading(false);
    }
  };

  const filterServices = () => {
    let filtered = services;

    // Filter by category
    if (activeCategory) {
      filtered = filtered.filter(service =>
        service.category.toLowerCase() === activeCategory.toLowerCase()
      );
    }

    // Filter by search term
    if (searchTerm) {
      filtered = filtered.filter(service =>
        service.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
        service.description.toLowerCase().includes(searchTerm.toLowerCase()) ||
        service.serviceProvider?.businessName?.toLowerCase().includes(searchTerm.toLowerCase()) ||
        (service.serviceProvider && `${service.serviceProvider.firstName || service.serviceProvider.userFirstName || ''} ${service.serviceProvider.lastName || service.serviceProvider.userLastName || ''}`.toLowerCase().includes(searchTerm.toLowerCase()))
      );
    }

    // Filter by city
    if (cityFilter) {
      filtered = filtered.filter(service =>
        service.serviceProvider?.address?.toLowerCase().includes(cityFilter.toLowerCase())
      );
    }

    setFilteredServices(filtered);
  };

  const handleCategoryFilter = (category: string) => {
    if (activeCategory === category) {
      setActiveCategory('');
      router.push('/services');
    } else {
      setActiveCategory(category);
      router.push(`/services?category=${encodeURIComponent(category)}`);
    }
  };

  const handleBookService = (serviceId: string, providerId: string) => {
    router.push(`/booking?service=${serviceId}&provider=${providerId}`);
  };

  const handleProviderProfile = (providerId: string) => {
    router.push(`/provider/${providerId}`);
  };

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-gray-50">
        <div className="text-center">
          <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-red-600"></div>
          <p className="mt-2 text-gray-600">Szolgáltatások betöltése...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-50">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        {/* Header */}
        <div className="text-center mb-8">
          <h1 className="text-3xl font-bold text-gray-900">Szolgáltatások</h1>
          <p className="mt-2 text-gray-600">Találja meg a megfelelő szolgáltatót</p>
        </div>

        {/* Search Bar */}
        <div className="mb-8">
          <div className="flex flex-col sm:flex-row gap-4 max-w-4xl mx-auto">
            <div className="relative flex-1">
              <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                <MagnifyingGlassIcon className="h-5 w-5 text-gray-400" />
              </div>
              <input
                type="text"
                placeholder="Szolgáltatás vagy szolgáltató keresése..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className="block w-full pl-10 pr-3 py-2 border border-gray-300 rounded-md leading-5 bg-white placeholder-gray-500 focus:outline-none focus:placeholder-gray-400 focus:ring-1 focus:ring-red-500 focus:border-red-500"
              />
            </div>
            <div className="relative flex-1 max-w-xs">
              <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                <MapPinIcon className="h-5 w-5 text-gray-400" />
              </div>
              <input
                type="text"
                placeholder="Város keresése..."
                value={cityFilter}
                onChange={(e) => setCityFilter(e.target.value)}
                className="block w-full pl-10 pr-3 py-2 border border-gray-300 rounded-md leading-5 bg-white placeholder-gray-500 focus:outline-none focus:placeholder-gray-400 focus:ring-1 focus:ring-red-500 focus:border-red-500"
              />
            </div>
          </div>
        </div>

        {/* Category Filters */}
        <div className="mb-8">
          <h3 className="text-lg font-medium text-gray-900 mb-4">Kategóriák</h3>
          <div className="flex flex-wrap gap-2">
            <button
              onClick={() => handleCategoryFilter('')}
              className={`px-4 py-2 rounded-full text-sm font-medium transition-colors ${
                !activeCategory
                  ? 'bg-red-600 text-white'
                  : 'bg-white text-gray-700 border border-gray-300 hover:bg-gray-50'
              }`}
            >
              Összes
            </button>
            {categories.map((category) => (
              <button
                key={category.value}
                onClick={() => handleCategoryFilter(category.value)}
                className={`px-4 py-2 rounded-full text-sm font-medium transition-colors ${
                  activeCategory === category.value
                    ? 'bg-red-600 text-white'
                    : 'bg-white text-gray-700 border border-gray-300 hover:bg-gray-50'
                }`}
              >
                {category.label}
              </button>
            ))}
          </div>
        </div>

        {/* Results Count */}
        <div className="mb-6">
          <p className="text-gray-600">
            {filteredServices.length} szolgáltatás található
            {activeCategory && ` a(z) "${getCategoryName(activeCategory)}" kategóriában`}
            {searchTerm && ` "${searchTerm}" keresésre`}
            {cityFilter && ` "${cityFilter}" városban`}
          </p>
        </div>

        {/* Services Grid */}
        {filteredServices.length > 0 ? (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {filteredServices.map((service) => (
              <div key={service.id} className="bg-white rounded-lg shadow-sm border border-gray-200 overflow-hidden hover:shadow-md transition-shadow">
                <div className="p-6">
                  {/* Service Header */}
                  <div className="flex justify-between items-start mb-4">
                    <div>
                      <h3 className="text-lg font-semibold text-gray-900">{service.name}</h3>
                      <span className="inline-block px-2 py-1 text-xs font-medium bg-red-100 text-red-600 rounded-full mt-1">
                        {getCategoryName(service.category)}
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

                  {/* Service Description */}
                  <p className="text-gray-600 text-sm mb-4 line-clamp-2">{service.description}</p>

                  {/* Provider Info */}
                  <div className="border-t pt-4">
                    <div className="flex items-center justify-between mb-3">
                      <div>
                        <h4 className="font-medium text-gray-900">
                          {service.serviceProvider?.businessName ||
                           `${service.serviceProvider?.userFirstName || service.serviceProvider?.firstName || ''} ${service.serviceProvider?.userLastName || service.serviceProvider?.lastName || ''}`}
                        </h4>
                        {service.serviceProvider?.address && (
                          <div className="flex items-center text-sm text-gray-500 mt-1">
                            <MapPinIcon className="h-4 w-4 mr-1" />
                            {service.serviceProvider.address}
                          </div>
                        )}
                      </div>
                      {service.serviceProvider?.rating && (
                        <div className="flex items-center">
                          <StarIcon className="h-4 w-4 text-red-400 fill-current" />
                          <span className="text-sm font-medium text-gray-900 ml-1">
                            {service.serviceProvider.rating.toFixed(1)}
                          </span>
                        </div>
                      )}
                    </div>

                    {/* Action Buttons */}
                    <div className="flex gap-2">
                      <button
                        onClick={() => handleProviderProfile(service.serviceProviderId)}
                        className="flex-1 py-2 px-3 text-sm border border-gray-300 rounded-md text-gray-700 hover:bg-gray-50"
                      >
                        Profil megtekintése
                      </button>
                      <button
                        onClick={() => handleBookService(service.id, service.serviceProviderId)}
                        className="flex-1 py-2 px-3 text-sm bg-red-600 text-white rounded-md hover:bg-red-700"
                      >
                        Foglalás
                      </button>
                    </div>
                  </div>
                </div>
              </div>
            ))}
          </div>
        ) : (
          <div className="text-center py-12">
            <div className="text-gray-400 mb-4">
              <MagnifyingGlassIcon className="h-12 w-12 mx-auto" />
            </div>
            <h3 className="text-lg font-medium text-gray-900 mb-2">Nincs találat</h3>
            <p className="text-gray-600">
              {searchTerm || activeCategory
                ? 'Próbáljon meg más keresési feltételekkel.'
                : 'Jelenleg nincsenek elérhető szolgáltatások.'}
            </p>
            {(searchTerm || activeCategory || cityFilter) && (
              <button
                onClick={() => {
                  setSearchTerm('');
                  setActiveCategory('');
                  setCityFilter('');
                  router.push('/services');
                }}
                className="mt-4 inline-flex items-center px-4 py-2 text-sm font-medium text-red-600 bg-red-50 rounded-md hover:bg-red-100"
              >
                Szűrők törlése
              </button>
            )}
          </div>
        )}

        {/* Back to Home */}
        <div className="mt-12 text-center">
          <button
            onClick={() => router.push('/')}
            className="text-red-600 hover:text-red-500 font-medium"
          >
            ← Vissza a főoldalra
          </button>
        </div>
      </div>
    </div>
  );
}