'use client';

import { useEffect, useState } from 'react';
import { adminApi } from '@/lib/api';
import { ServiceProvider } from '@/lib/types';
import ProviderTable from '@/components/admin/ProviderTable';
import toast from 'react-hot-toast';
import { XMarkIcon } from '@heroicons/react/24/outline';

export default function ProvidersPage() {
  const [pendingProviders, setPendingProviders] = useState<ServiceProvider[]>([]);
  const [approvedProviders, setApprovedProviders] = useState<ServiceProvider[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedProvider, setSelectedProvider] = useState<ServiceProvider | null>(null);
  const [showDetailsModal, setShowDetailsModal] = useState(false);

  useEffect(() => {
    fetchAllProviders();
  }, []);

  const fetchAllProviders = async () => {
    try {
      setLoading(true);

      // Fetch both pending and approved providers
      const [pendingResponse, approvedResponse] = await Promise.all([
        adminApi.getPendingProviders(),
        adminApi.getApprovedProviders(),
      ]);

      const pendingData = pendingResponse.data.data || [];
      const approvedData = approvedResponse.data.data || [];

      setPendingProviders(pendingData);
      setApprovedProviders(approvedData);
    } catch (error: unknown) {
      console.error('Failed to fetch providers:', error);
      const apiError = error as { response?: { status?: number; data?: { data?: null; message?: string } } };
      if (apiError.response?.status === 404 || apiError.response?.data?.data === null) {
        setPendingProviders([]);
        setApprovedProviders([]);
      } else {
        toast.error(apiError.response?.data?.message || 'Hiba történt a szolgáltatók betöltésekor');
      }
    } finally {
      setLoading(false);
    }
  };

  const handleProviderAction = async (providerId: string, action: 'approve' | 'reject') => {
    try {
      if (action === 'approve') {
        await adminApi.approveProvider(providerId);
        toast.success('Szolgáltató sikeresen jóváhagyva!');
      } else {
        if (!confirm('Biztosan elutasítja ezt a szolgáltatót? Ez törli a szolgáltatót és a kapcsolódó felhasználói fiókot is.')) {
          return;
        }
        await adminApi.rejectProvider(providerId);
        toast.success('Szolgáltató elutasítva!');
      }
      await fetchAllProviders();
    } catch (error) {
      console.error(`Failed to ${action} provider:`, error);
      toast.error(`Hiba történt a szolgáltató ${action === 'approve' ? 'jóváhagyásakor' : 'elutasításakor'}`);
    }
  };

  const handleViewDetails = async (provider: ServiceProvider) => {
    try {
      // Fetch detailed provider info
      const response = await adminApi.getProviderDetails(provider.id);
      setSelectedProvider(response.data.data);
      setShowDetailsModal(true);
    } catch (error) {
      console.error('Failed to fetch provider details:', error);
      toast.error('Hiba történt a szolgáltató részleteinek betöltésekor');
    }
  };

  const closeModal = () => {
    setShowDetailsModal(false);
    setSelectedProvider(null);
  };

  const formatDate = (dateString?: string) => {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleDateString('hu-HU');
  };

  return (
    <div>
      <div className="sm:flex sm:items-center">
        <div className="sm:flex-auto">
          <h1 className="text-2xl font-semibold text-gray-900">Szolgáltatók kezelése</h1>
          <p className="mt-2 text-sm text-gray-700">
            Regisztrált szolgáltatók kezelése és jóváhagyása.
          </p>
        </div>
      </div>

      {loading ? (
        <div className="mt-8 bg-white px-6 py-14 rounded-lg shadow">
          <div className="text-center">
            <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-red-600"></div>
            <p className="mt-2 text-gray-600">Betöltés...</p>
          </div>
        </div>
      ) : (
        <>
          {/* Section 1: Pending Providers */}
          <div className="mt-8">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">
              Csatlakozni kívánó szolgáltatók ({pendingProviders.length})
            </h2>
            <div className="flex flex-col">
              <div className="-my-2 -mx-4 overflow-x-auto sm:-mx-6 lg:-mx-8">
                <div className="inline-block min-w-full py-2 align-middle md:px-6 lg:px-8">
                  <div className="overflow-hidden shadow ring-1 ring-black ring-opacity-5 md:rounded-lg">
                    {pendingProviders.length === 0 ? (
                      <div className="bg-white px-6 py-14">
                        <div className="text-center">
                          <p className="text-gray-500">Nincsenek jóváhagyásra váró szolgáltatók.</p>
                        </div>
                      </div>
                    ) : (
                      <ProviderTable
                        providers={pendingProviders}
                        onProviderAction={handleProviderAction}
                        onViewDetails={handleViewDetails}
                        showActions={true}
                      />
                    )}
                  </div>
                </div>
              </div>
            </div>
          </div>

          {/* Section 2: Approved Providers */}
          <div className="mt-12">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">
              Jóváhagyott szolgáltatók ({approvedProviders.length})
            </h2>
            <div className="flex flex-col">
              <div className="-my-2 -mx-4 overflow-x-auto sm:-mx-6 lg:-mx-8">
                <div className="inline-block min-w-full py-2 align-middle md:px-6 lg:px-8">
                  <div className="overflow-hidden shadow ring-1 ring-black ring-opacity-5 md:rounded-lg">
                    {approvedProviders.length === 0 ? (
                      <div className="bg-white px-6 py-14">
                        <div className="text-center">
                          <p className="text-gray-500">Nincsenek jóváhagyott szolgáltatók.</p>
                        </div>
                      </div>
                    ) : (
                      <ProviderTable
                        providers={approvedProviders}
                        onProviderAction={handleProviderAction}
                        onViewDetails={handleViewDetails}
                        showActions={false}
                      />
                    )}
                  </div>
                </div>
              </div>
            </div>
          </div>
        </>
      )}

      {/* Details Modal */}
      {showDetailsModal && selectedProvider && (
        <div className="fixed inset-0 z-50 overflow-y-auto" aria-labelledby="modal-title" role="dialog" aria-modal="true">
          <div className="flex items-end justify-center min-h-screen pt-4 px-4 pb-20 text-center sm:block sm:p-0">
            <div className="fixed inset-0 bg-gray-500 bg-opacity-75 transition-opacity" aria-hidden="true" onClick={closeModal}></div>

            <span className="hidden sm:inline-block sm:align-middle sm:h-screen" aria-hidden="true">&#8203;</span>

            <div className="relative inline-block align-bottom bg-white rounded-lg px-4 pt-5 pb-4 text-left overflow-hidden shadow-xl transform transition-all sm:my-8 sm:align-middle sm:max-w-2xl sm:w-full sm:p-6 z-10">
              <div className="absolute top-0 right-0 pt-4 pr-4">
                <button
                  type="button"
                  className="bg-white rounded-md text-gray-400 hover:text-gray-500 focus:outline-none"
                  onClick={closeModal}
                >
                  <span className="sr-only">Bezárás</span>
                  <XMarkIcon className="h-6 w-6" aria-hidden="true" />
                </button>
              </div>

              <div className="sm:flex sm:items-start">
                <div className="mt-3 text-center sm:mt-0 sm:text-left w-full">
                  <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4" id="modal-title">
                    Szolgáltató részletei
                  </h3>

                  <div className="mt-4 space-y-4">
                    {/* Business Information */}
                    <div className="border-b border-gray-200 pb-4">
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Vállalkozás adatai</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-2">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Vállalkozás neve</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.businessName}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Kategória</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.category || 'N/A'}</dd>
                        </div>
                        <div className="sm:col-span-2">
                          <dt className="text-sm font-medium text-gray-500">Leírás</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.description || 'N/A'}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Adószám</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.taxNumber || 'N/A'}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Jogi forma</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.legalForm || 'N/A'}</dd>
                        </div>
                      </dl>
                    </div>

                    {/* Contact Information */}
                    <div className="border-b border-gray-200 pb-4">
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Kapcsolat</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-2">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Telefon</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.phone}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Weboldal</dt>
                          <dd className="mt-1 text-sm text-gray-900">
                            {selectedProvider.website ? (
                              <a href={selectedProvider.website} target="_blank" rel="noopener noreferrer" className="text-red-600 hover:text-red-700">
                                {selectedProvider.website}
                              </a>
                            ) : 'N/A'}
                          </dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Város</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.city || 'N/A'}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Cím</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.address}</dd>
                        </div>
                      </dl>
                    </div>

                    {/* Owner Information */}
                    <div className="border-b border-gray-200 pb-4">
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Tulajdonos adatai</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-2">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">E-mail</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedProvider.userEmail || 'N/A'}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Név</dt>
                          <dd className="mt-1 text-sm text-gray-900">
                            {selectedProvider.userFirstName} {selectedProvider.userLastName}
                          </dd>
                        </div>
                      </dl>
                    </div>

                    {/* Status Information */}
                    <div>
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Státusz információk</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-2">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Regisztráció dátuma</dt>
                          <dd className="mt-1 text-sm text-gray-900">{formatDate(selectedProvider.createdAt)}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Státusz</dt>
                          <dd className="mt-1">
                            <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                              selectedProvider.isApproved ? 'bg-green-100 text-green-800' : 'bg-yellow-100 text-yellow-800'
                            }`}>
                              {selectedProvider.isApproved ? 'Jóváhagyva' : 'Jóváhagyásra vár'}
                            </span>
                          </dd>
                        </div>
                      </dl>
                    </div>
                  </div>
                </div>
              </div>

              <div className="mt-5 sm:mt-4 sm:flex sm:flex-row-reverse">
                <button
                  type="button"
                  className="mt-3 w-full inline-flex justify-center rounded-md border border-gray-300 shadow-sm px-4 py-2 bg-white text-base font-medium text-gray-700 hover:bg-gray-50 focus:outline-none sm:mt-0 sm:w-auto sm:text-sm"
                  onClick={closeModal}
                >
                  Bezárás
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
