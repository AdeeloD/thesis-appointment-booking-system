'use client';

import { ServiceProvider } from '@/lib/types';
import { BuildingStorefrontIcon, MapPinIcon, PhoneIcon } from '@heroicons/react/24/outline';

interface ProviderSelectionProps {
  providers: ServiceProvider[];
  selectedProvider?: ServiceProvider;
  onSelect: (provider: ServiceProvider) => void;
}

export default function ProviderSelection({ providers, selectedProvider, onSelect }: ProviderSelectionProps) {
  if (providers.length === 0) {
    return (
      <div className="text-center py-12">
        <p className="text-gray-500">Nincsenek elérhető szolgáltatók.</p>
      </div>
    );
  }

  return (
    <div>
      <h2 className="text-lg font-medium text-gray-900 mb-6">Válasszon szolgáltatót</h2>
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        {providers.map((provider) => (
          <div
            key={provider.id}
            onClick={() => onSelect(provider)}
            className={`relative rounded-lg border p-4 cursor-pointer hover:border-red-500 ${
              selectedProvider?.id === provider.id ? 'border-red-500 ring-2 ring-red-200' : 'border-gray-300'
            }`}
          >
            <div className="flex items-start space-x-4">
              <div className="flex-shrink-0">
                <div className="h-10 w-10 rounded-full bg-red-100 flex items-center justify-center">
                  <BuildingStorefrontIcon className="h-5 w-5 text-red-600" />
                </div>
              </div>
              <div className="flex-1">
                <h3 className="text-sm font-medium text-gray-900">{provider.businessName}</h3>
                <p className="text-sm text-gray-500 mt-1">{provider.description}</p>
                <div className="mt-2 space-y-1">
                  <div className="flex items-center text-xs text-gray-500">
                    <MapPinIcon className="h-3 w-3 mr-1" />
                    {provider.address}
                  </div>
                  <div className="flex items-center text-xs text-gray-500">
                    <PhoneIcon className="h-3 w-3 mr-1" />
                    {provider.phone}
                  </div>
                </div>
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}