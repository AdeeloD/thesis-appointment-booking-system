'use client';

import { useEffect, useState } from 'react';
import { adminApi } from '@/lib/api';
import { TeamMember } from '@/lib/types/team';
import TeamMemberTable from '@/components/admin/TeamMemberTable';
import toast from 'react-hot-toast';
import { XMarkIcon } from '@heroicons/react/24/outline';

export default function TeamApprovalsPage() {
  const [pendingMembers, setPendingMembers] = useState<TeamMember[]>([]);
  const [approvedMembers, setApprovedMembers] = useState<TeamMember[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedMember, setSelectedMember] = useState<TeamMember | null>(null);
  const [showDetailsModal, setShowDetailsModal] = useState(false);

  useEffect(() => {
    fetchAllMembers();
  }, []);

  const fetchAllMembers = async () => {
    try {
      setLoading(true);

      // Fetch both pending and approved team members
      const [pendingResponse, approvedResponse] = await Promise.all([
        adminApi.getPendingTeamMembers(),
        adminApi.getApprovedTeamMembers(),
      ]);

      const pendingData = pendingResponse.data.data || [];
      const approvedData = approvedResponse.data.data || [];

      setPendingMembers(pendingData);
      setApprovedMembers(approvedData);
    } catch (error: unknown) {
      console.error('Failed to fetch team members:', error);
      const apiError = error as { response?: { status?: number; data?: { data?: null; message?: string } } };
      if (apiError.response?.status === 404 || apiError.response?.data?.data === null) {
        setPendingMembers([]);
        setApprovedMembers([]);
      } else {
        toast.error(apiError.response?.data?.message || 'Hiba történt a munkatársak betöltésekor');
      }
    } finally {
      setLoading(false);
    }
  };

  const handleMemberAction = async (memberId: string, action: 'approve' | 'reject') => {
    try {
      if (action === 'approve') {
        await adminApi.approveTeamMember(memberId);
        toast.success('Munkatárs sikeresen jóváhagyva!');
      } else {
        if (!confirm('Biztosan elutasítja ezt a munkatársat? Ez törli a munkatársat és a kapcsolódó felhasználói fiókot is.')) {
          return;
        }
        await adminApi.rejectTeamMember(memberId);
        toast.success('Munkatárs elutasítva!');
      }
      await fetchAllMembers();
    } catch (error) {
      console.error(`Failed to ${action} team member:`, error);
      toast.error(`Hiba történt a munkatárs ${action === 'approve' ? 'jóváhagyásakor' : 'elutasításakor'}`);
    }
  };

  const handleViewDetails = async (member: TeamMember) => {
    try {
      // Fetch detailed member info if needed, or just use the member data we have
      const response = await adminApi.getTeamMemberDetails(member.id);
      setSelectedMember(response.data.data);
      setShowDetailsModal(true);
    } catch (error) {
      console.error('Failed to fetch team member details:', error);
      // If the endpoint doesn't exist, just use the member data we have
      setSelectedMember(member);
      setShowDetailsModal(true);
    }
  };

  const closeModal = () => {
    setShowDetailsModal(false);
    setSelectedMember(null);
  };

  const formatDateTime = (dateString?: string) => {
    if (!dateString) return 'N/A';
    const date = new Date(dateString);
    return `${date.toLocaleDateString('hu-HU')} ${date.toLocaleTimeString('hu-HU')}`;
  };

  return (
    <div>
      <div className="sm:flex sm:items-center">
        <div className="sm:flex-auto">
          <h1 className="text-2xl font-semibold text-gray-900">Munkatársak kezelése</h1>
          <p className="mt-2 text-sm text-gray-700">
            Meghívott munkatársak kezelése és jóváhagyása.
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
          {/* Section 1: Pending Team Members */}
          <div className="mt-8">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">
              Meghívott munkatársak - Jóváhagyásra vár ({pendingMembers.length})
            </h2>
            <div className="flex flex-col">
              <div className="-my-2 -mx-4 overflow-x-auto sm:-mx-6 lg:-mx-8">
                <div className="inline-block min-w-full py-2 align-middle md:px-6 lg:px-8">
                  <div className="overflow-hidden shadow ring-1 ring-black ring-opacity-5 md:rounded-lg">
                    {pendingMembers.length === 0 ? (
                      <div className="bg-white px-6 py-14">
                        <div className="text-center">
                          <p className="text-gray-500">Nincsenek jóváhagyásra váró munkatársak.</p>
                        </div>
                      </div>
                    ) : (
                      <TeamMemberTable
                        members={pendingMembers}
                        onMemberAction={handleMemberAction}
                        onViewDetails={handleViewDetails}
                        showActions={true}
                      />
                    )}
                  </div>
                </div>
              </div>
            </div>
          </div>

          {/* Section 2: Approved Team Members */}
          <div className="mt-12">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">
              Jóváhagyott munkatársak ({approvedMembers.length})
            </h2>
            <div className="flex flex-col">
              <div className="-my-2 -mx-4 overflow-x-auto sm:-mx-6 lg:-mx-8">
                <div className="inline-block min-w-full py-2 align-middle md:px-6 lg:px-8">
                  <div className="overflow-hidden shadow ring-1 ring-black ring-opacity-5 md:rounded-lg">
                    {approvedMembers.length === 0 ? (
                      <div className="bg-white px-6 py-14">
                        <div className="text-center">
                          <p className="text-gray-500">Nincsenek jóváhagyott munkatársak.</p>
                        </div>
                      </div>
                    ) : (
                      <TeamMemberTable
                        members={approvedMembers}
                        onMemberAction={handleMemberAction}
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
      {showDetailsModal && selectedMember && (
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
                    Munkatárs részletei
                  </h3>

                  <div className="mt-4 space-y-4">
                    {/* Personal Information */}
                    <div className="border-b border-gray-200 pb-4">
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Személyes adatok</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-2">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Név</dt>
                          <dd className="mt-1 text-sm text-gray-900">
                            {selectedMember.firstName} {selectedMember.lastName}
                          </dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">E-mail</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedMember.email}</dd>
                        </div>
                      </dl>
                    </div>

                    {/* Service Provider Information */}
                    <div className="border-b border-gray-200 pb-4">
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Szolgáltató</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Szolgáltató neve</dt>
                          <dd className="mt-1 text-sm text-gray-900">{selectedMember.serviceProviderName}</dd>
                        </div>
                      </dl>
                    </div>

                    {/* Status Information */}
                    <div>
                      <h4 className="text-sm font-semibold text-gray-700 mb-2">Státusz információk</h4>
                      <dl className="grid grid-cols-1 gap-x-4 gap-y-3 sm:grid-cols-2">
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Meghívva</dt>
                          <dd className="mt-1 text-sm text-gray-900">{formatDateTime(selectedMember.invitedAt)}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Csatlakozott</dt>
                          <dd className="mt-1 text-sm text-gray-900">{formatDateTime(selectedMember.joinedAt)}</dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Meghívás elfogadva</dt>
                          <dd className="mt-1">
                            <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                              selectedMember.isInvitationAccepted ? 'bg-green-100 text-green-800' : 'bg-gray-100 text-gray-800'
                            }`}>
                              {selectedMember.isInvitationAccepted ? 'Igen' : 'Nem'}
                            </span>
                          </dd>
                        </div>
                        <div>
                          <dt className="text-sm font-medium text-gray-500">Státusz</dt>
                          <dd className="mt-1">
                            <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                              selectedMember.isActive ? 'bg-green-100 text-green-800' : 'bg-yellow-100 text-yellow-800'
                            }`}>
                              {selectedMember.isActive ? 'Aktív' : 'Jóváhagyásra vár'}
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
