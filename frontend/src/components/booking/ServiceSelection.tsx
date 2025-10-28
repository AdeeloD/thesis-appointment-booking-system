'use client';

import { Service } from '@/lib/types';
import { ClockIcon, CurrencyDollarIcon } from '@heroicons/react/24/outline';

interface ServiceSelectionProps {
  services: Service[];
  selectedService?: Service;
  onSelect: (service: Service) => void;
}

export default function ServiceSelection({ services, selectedService, onSelect }: ServiceSelectionProps) {
  if (services.length === 0) {
    return (
      <div className="text-center py-12">
        <p className="text-gray-500">Nincsenek elérhető szolgáltatások.</p>
      </div>
    );
  }

  return (
    <div>
      <h2 className="text-lg font-medium text-gray-900 mb-6">Válasszon szolgáltatást</h2>
      <div className="grid grid-cols-1 gap-4">
        {services.map((service) => (
          <div
            key={service.id}
            onClick={() => onSelect(service)}
            className={`relative rounded-lg border p-4 cursor-pointer hover:border-red-500 ${
              selectedService?.id === service.id ? 'border-red-500 ring-2 ring-red-200' : 'border-gray-300'
            }`}
          >
            <div className="flex items-center justify-between">
              <div className="flex-1">
                <h3 className="text-sm font-medium text-gray-900">{service.name}</h3>
                <p className="text-sm text-gray-500 mt-1">{service.description}</p>
                <div className="flex items-center space-x-4 mt-2">
                  <div className="flex items-center text-xs text-gray-500">
                    <ClockIcon className="h-3 w-3 mr-1" />
                    {service.duration} perc
                  </div>
                  <div className="flex items-center text-xs text-gray-500">
                    <CurrencyDollarIcon className="h-3 w-3 mr-1" />
                    {service.price.toLocaleString('hu-HU')} Ft
                  </div>
                </div>
                {service.category && (
                  <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-red-100 text-red-800 mt-2">
                    {service.category}
                  </span>
                )}
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}