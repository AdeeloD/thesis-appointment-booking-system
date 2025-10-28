'use client';

import { useState } from 'react';
import { useAuthStore } from '@/store/auth';
import { API_BASE_URL } from '@/lib/api';

interface ServiceProviderFormProps {
  serviceProvider?: {
    id: string;
    businessName: string;
    description: string;
    address: string;
    phone: string;
    website?: string;
  };
  onSuccess?: () => void;
  onCancel?: () => void;
}

export default function ServiceProviderForm({ serviceProvider, onSuccess, onCancel }: ServiceProviderFormProps) {
  const { token } = useAuthStore();
  const [loading, setLoading] = useState(false);
  const [formData, setFormData] = useState({
    businessName: serviceProvider?.businessName || '',
    description: serviceProvider?.description || '',
    address: serviceProvider?.address || '',
    phone: serviceProvider?.phone || '',
    website: serviceProvider?.website || ''
  });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);

    try {
      const url = serviceProvider 
        ? `${API_BASE_URL}/serviceproviders/${serviceProvider.id}`
        : `${API_BASE_URL}/serviceproviders`;
      
      const method = serviceProvider ? 'PUT' : 'POST';

      const response = await fetch(url, {
        method,
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify(formData)
      });

      if (response.ok) {
        alert(serviceProvider ? 'Profil sikeresen frissítve!' : 'Szolgáltató profil sikeresen létrehozva!');
        onSuccess?.();
      } else {
        const error = await response.json();
        alert(`Hiba: ${error.message}`);
      }
    } catch (error) {
      console.error('Error saving service provider:', error);
      alert('Hiba történt a mentés során');
    } finally {
      setLoading(false);
    }
  };

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    const { name, value } = e.target;
    setFormData(prev => ({ ...prev, [name]: value }));
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        {/* Business Name */}
        <div className="md:col-span-2">
          <label className="block text-sm font-medium text-gray-700 mb-2">
            Üzlet neve *
          </label>
          <input
            type="text"
            name="businessName"
            value={formData.businessName}
            onChange={handleChange}
            required
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
            placeholder="pl. Szépségszalon Kft."
          />
        </div>

        {/* Description */}
        <div className="md:col-span-2">
          <label className="block text-sm font-medium text-gray-700 mb-2">
            Leírás *
          </label>
          <textarea
            name="description"
            value={formData.description}
            onChange={handleChange}
            required
            rows={4}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
            placeholder="Írja le az üzletét, szolgáltatásait..."
          />
        </div>

        {/* Address */}
        <div className="md:col-span-2">
          <label className="block text-sm font-medium text-gray-700 mb-2">
            Cím *
          </label>
          <input
            type="text"
            name="address"
            value={formData.address}
            onChange={handleChange}
            required
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
            placeholder="1234 Budapest, Fő utca 1."
          />
        </div>

        {/* Phone */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-2">
            Telefonszám *
          </label>
          <input
            type="tel"
            name="phone"
            value={formData.phone}
            onChange={handleChange}
            required
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
            placeholder="+36 30 123 4567"
          />
        </div>

        {/* Website */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-2">
            Weboldal (opcionális)
          </label>
          <input
            type="url"
            name="website"
            value={formData.website}
            onChange={handleChange}
            className="w-full px-3 py-2 border border-gray-300 rounded-md focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-transparent"
            placeholder="https://www.example.com"
          />
        </div>
      </div>

      {/* Info Message */}
      {!serviceProvider && (
        <div className="bg-red-50 border border-red-200 rounded-md p-4">
          <div className="flex">
            <div className="flex-shrink-0">
              <svg className="h-5 w-5 text-red-400" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20" fill="currentColor">
                <path fillRule="evenodd" d="M18 10a8 8 0 11-16 0 8 8 0 0116 0zm-7-4a1 1 0 11-2 0 1 1 0 012 0zM9 9a1 1 0 000 2v3a1 1 0 001 1h1a1 1 0 100-2v-3a1 1 0 00-1-1H9z" clipRule="evenodd" />
              </svg>
            </div>
            <div className="ml-3">
              <h3 className="text-sm font-medium text-red-800">
                Fontos információ
              </h3>
              <div className="mt-2 text-sm text-red-700">
                <p>
                  A szolgáltató profil létrehozása után adminisztrátori jóváhagyásra lesz szükség 
                  a szolgáltatások létrehozásához és a foglalások fogadásához.
                </p>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Action Buttons */}
      <div className="flex justify-end space-x-3 pt-6 border-t border-gray-200">
        {onCancel && (
          <button
            type="button"
            onClick={onCancel}
            className="px-4 py-2 border border-gray-300 text-gray-700 rounded-md hover:bg-gray-50 transition-colors"
            disabled={loading}
          >
            Mégse
          </button>
        )}
        <button
          type="submit"
          disabled={loading}
          className="px-4 py-2 bg-red-600 text-white rounded-md hover:bg-red-700 transition-colors disabled:bg-gray-400"
        >
          {loading ? 'Mentés...' : serviceProvider ? 'Profil frissítése' : 'Profil létrehozása'}
        </button>
      </div>
    </form>
  );
}