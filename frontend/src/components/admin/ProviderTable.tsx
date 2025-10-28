'use client';

import { ServiceProvider } from '@/lib/types';
import { CheckIcon, XMarkIcon, InformationCircleIcon } from '@heroicons/react/24/outline';

interface ProviderTableProps {
  providers: ServiceProvider[];
  onProviderAction: (providerId: string, action: 'approve' | 'reject') => void;
  onViewDetails: (provider: ServiceProvider) => void;
  showActions?: boolean;
}

export default function ProviderTable({ providers, onProviderAction, onViewDetails, showActions = true }: ProviderTableProps) {
  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('hu-HU');
  };

  const getStatusBadge = (isApproved: boolean) => {
    if (isApproved) {
      return (
        <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-red-100 text-red-800">
          Jóváhagyva
        </span>
      );
    }
    return (
      <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-red-100 text-red-800">
        Jóváhagyásra vár
      </span>
    );
  };

  if (providers.length === 0) {
    return (
      <div className="bg-white px-6 py-14">
        <div className="text-center">
          <p className="text-gray-500">Nincsenek regisztrált szolgáltatók.</p>
        </div>
      </div>
    );
  }

  return (
    <table className="min-w-full divide-y divide-gray-300">
      <thead className="bg-gray-50">
        <tr>
          <th scope="col" className="py-3.5 pl-4 pr-3 text-left text-sm font-semibold text-gray-900 sm:pl-6">
            Vállalkozás neve
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Cím
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Telefon
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Státusz
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Regisztráció dátuma
          </th>
          <th scope="col" className="relative py-3.5 pl-3 pr-4 sm:pr-6">
            <span className="sr-only">Műveletek</span>
          </th>
        </tr>
      </thead>
      <tbody className="divide-y divide-gray-200 bg-white">
        {providers.map((provider) => (
          <tr key={provider.id}>
            <td className="whitespace-nowrap py-4 pl-4 pr-3 text-sm sm:pl-6">
              <div>
                <div className="font-medium text-gray-900">{provider.businessName}</div>
                <div className="text-gray-500">{provider.description}</div>
              </div>
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {provider.address}
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {provider.phone}
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {getStatusBadge(provider.isApproved)}
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {formatDate(provider.createdAt)}
            </td>
            <td className="relative whitespace-nowrap py-4 pl-3 pr-4 text-right text-sm font-medium sm:pr-6">
              <div className="flex items-center justify-end space-x-2">
                <button
                  onClick={() => onViewDetails(provider)}
                  className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
                >
                  <InformationCircleIcon className="h-4 w-4 mr-1" />
                  Részletek
                </button>
                {showActions && !provider.isApproved && (
                  <>
                    <button
                      onClick={() => onProviderAction(provider.id, 'approve')}
                      className="inline-flex items-center px-2.5 py-1.5 border border-transparent text-xs font-medium rounded text-white bg-red-600 hover:bg-red-700"
                    >
                      <CheckIcon className="h-4 w-4 mr-1" />
                      Elfogadás
                    </button>
                    <button
                      onClick={() => onProviderAction(provider.id, 'reject')}
                      className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
                    >
                      <XMarkIcon className="h-4 w-4 mr-1" />
                      Elutasítás
                    </button>
                  </>
                )}
              </div>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}