'use client';

import { useEffect, useState } from 'react';
import { teamApi } from '@/lib/api';
import { TeamMember, TeamMemberStatus, CreateTeamMemberDto } from '@/lib/types/team';
import { UserPlusIcon, PencilIcon, TrashIcon, UsersIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

export default function TeamPage() {
  const [teamMembers, setTeamMembers] = useState<TeamMember[]>([]);
  const [loading, setLoading] = useState(true);
  const [showInviteModal, setShowInviteModal] = useState(false);
  const [editingMember, setEditingMember] = useState<TeamMember | null>(null);
  const [formData, setFormData] = useState<CreateTeamMemberDto>({
    email: '',
    firstName: '',
    lastName: '',
  });

  useEffect(() => {
    fetchTeamMembers();
  }, []);

  const fetchTeamMembers = async () => {
    try {
      const response = await teamApi.getMyTeam();
      const members = response.data.data || [];

      interface TeamMemberData {
        isInvitationAccepted?: boolean;
        isActive?: boolean;
        [key: string]: unknown;
      }

      // Add computed status to each member
      const membersWithStatus = members.map((member: TeamMemberData) => ({
        ...member,
        status: !member.isInvitationAccepted
          ? TeamMemberStatus.PendingInvitation
          : !member.isActive
            ? TeamMemberStatus.PendingApproval
            : member.isActive
              ? TeamMemberStatus.Active
              : TeamMemberStatus.Inactive,
      }));

      setTeamMembers(membersWithStatus);
    } catch (error) {
      console.error('Failed to fetch team members:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await teamApi.inviteTeamMember(formData);
      setShowInviteModal(false);
      setFormData({ email: '', firstName: '', lastName: '' });
      fetchTeamMembers();
      toast.success('Meghívás sikeresen elküldve!');
    } catch (error: unknown) {
      const apiError = error as { response?: { data?: { message?: string } } };
      toast.error(apiError.response?.data?.message || 'Hiba történt a meghívás során');
    }
  };

  const handleUpdate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingMember) return;

    try {
      await teamApi.updateTeamMember(editingMember.id, {
        firstName: formData.firstName,
        lastName: formData.lastName,
      });
      setEditingMember(null);
      setFormData({ email: '', firstName: '', lastName: '' });
      fetchTeamMembers();
      toast.success('Munkatárs adatai frissítve!');
    } catch (error: unknown) {
      const apiError = error as { response?: { data?: { message?: string } } };
      toast.error(apiError.response?.data?.message || 'Hiba történt a frissítés során');
    }
  };

  const handleDelete = async (id: string) => {
    if (!confirm('Biztosan törölni szeretnéd ezt a munkatársat?')) return;

    try {
      await teamApi.deleteTeamMember(id);
      fetchTeamMembers();
      toast.success('Munkatárs törölve!');
    } catch (error: unknown) {
      const apiError = error as { response?: { data?: { message?: string } } };
      toast.error(apiError.response?.data?.message || 'Hiba történt a törlés során');
    }
  };

  const getStatusBadge = (status: TeamMemberStatus) => {
    const badges = {
      [TeamMemberStatus.PendingInvitation]: 'bg-yellow-100 text-yellow-800',
      [TeamMemberStatus.PendingApproval]: 'bg-blue-100 text-blue-800',
      [TeamMemberStatus.Active]: 'bg-green-100 text-green-800',
      [TeamMemberStatus.Inactive]: 'bg-gray-100 text-gray-800',
    };

    const labels = {
      [TeamMemberStatus.PendingInvitation]: 'Meghívás küldve',
      [TeamMemberStatus.PendingApproval]: 'Jóváhagyásra vár',
      [TeamMemberStatus.Active]: 'Aktív',
      [TeamMemberStatus.Inactive]: 'Inaktív',
    };

    return (
      <span className={`px-2 inline-flex text-xs leading-5 font-semibold rounded-full ${badges[status]}`}>
        {labels[status]}
      </span>
    );
  };

  if (loading) {
    return <div className="animate-pulse">Betöltés...</div>;
  }

  return (
    <div>
      <div className="md:flex md:items-center md:justify-between mb-6">
        <div className="min-w-0 flex-1">
          <h2 className="text-2xl font-bold leading-7 text-gray-900 sm:truncate sm:text-3xl">
            Munkatársak
          </h2>
          <p className="mt-1 text-sm text-gray-500">
            Hívd meg munkatársaidat, hogy együtt kezeljétek a foglalásokat
          </p>
        </div>
        <div className="mt-4 flex md:mt-0 md:ml-4">
          <button
            onClick={() => setShowInviteModal(true)}
            className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
          >
            <UserPlusIcon className="h-5 w-5 mr-2" />
            Munkatárs meghívása
          </button>
        </div>
      </div>

      <div className="bg-white shadow overflow-hidden sm:rounded-md">
        <ul className="divide-y divide-gray-200">
          {teamMembers.length === 0 ? (
            <li className="px-6 py-8 text-center">
              <UsersIcon className="mx-auto h-12 w-12 text-gray-400" />
              <h3 className="mt-2 text-sm font-medium text-gray-900">Még nincs munkatársad</h3>
              <p className="mt-1 text-sm text-gray-500">Kezdj el munkatársakat meghívni!</p>
            </li>
          ) : (
            teamMembers.map((member) => (
              <li key={member.id} className="px-6 py-4 hover:bg-gray-50 transition">
                <div className="flex items-center justify-between">
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center space-x-3">
                      <div className="flex-shrink-0">
                        <div className="h-10 w-10 rounded-full bg-red-100 flex items-center justify-center">
                          <span className="text-red-600 font-medium text-sm">
                            {member.firstName[0]}{member.lastName[0]}
                          </span>
                        </div>
                      </div>
                      <div className="flex-1 min-w-0">
                        <div className="flex items-center space-x-2">
                          <p className="text-sm font-medium text-gray-900 truncate">
                            {member.firstName} {member.lastName}
                          </p>
                          {getStatusBadge(member.status)}
                        </div>
                        <p className="mt-1 text-sm text-gray-600">{member.email}</p>
                        {member.joinedAt && (
                          <p className="mt-1 text-xs text-gray-500">
                            Csatlakozott: {new Date(member.joinedAt).toLocaleDateString('hu-HU')}
                          </p>
                        )}
                      </div>
                    </div>
                  </div>
                  <div className="flex items-center space-x-2 ml-4">
                    <button
                      onClick={() => {
                        setEditingMember(member);
                        setFormData({
                          email: member.email,
                          firstName: member.firstName,
                          lastName: member.lastName,
                        });
                      }}
                      className="p-2 text-red-600 hover:text-red-700 hover:bg-red-50 rounded-md transition"
                      title="Szerkesztés"
                    >
                      <PencilIcon className="h-5 w-5" />
                    </button>
                    <button
                      onClick={() => handleDelete(member.id)}
                      className="p-2 text-gray-600 hover:text-red-600 hover:bg-gray-50 rounded-md transition"
                      title="Törlés"
                    >
                      <TrashIcon className="h-5 w-5" />
                    </button>
                  </div>
                </div>
              </li>
            ))
          )}
        </ul>
      </div>

      {/* Invite Modal */}
      {showInviteModal && (
        <div className="fixed z-50 inset-0 overflow-y-auto" aria-labelledby="modal-title" role="dialog" aria-modal="true">
          <div className="flex items-center justify-center min-h-screen pt-4 px-4 pb-20 text-center sm:block sm:p-0">
            {/* Background overlay */}
            <div
              className="fixed inset-0 bg-gray-500 bg-opacity-75 transition-opacity"
              onClick={() => setShowInviteModal(false)}
              aria-hidden="true"
            ></div>

            {/* Center modal */}
            <span className="hidden sm:inline-block sm:align-middle sm:h-screen" aria-hidden="true">&#8203;</span>

            <div className="relative inline-block align-bottom bg-white rounded-lg px-4 pt-5 pb-4 text-left overflow-hidden shadow-xl transform transition-all sm:my-8 sm:align-middle sm:max-w-lg sm:w-full sm:p-6">
              <form onSubmit={handleInvite}>
                <div className="mb-6">
                  <h3 className="text-xl leading-6 font-bold text-gray-900" id="modal-title">
                    Munkatárs meghívása
                  </h3>
                  <p className="mt-1 text-sm text-gray-600">
                    Add meg a munkatárs adatait, és email-ben küldjük el a meghívót
                  </p>
                </div>

                <div className="space-y-4">
                  <div>
                    <label htmlFor="email" className="block text-sm font-medium text-gray-900">Email cím</label>
                    <input
                      id="email"
                      type="email"
                      required
                      value={formData.email}
                      onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                      className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 text-gray-900 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-red-500 sm:text-sm"
                      placeholder="pelda@email.com"
                    />
                  </div>

                  <div>
                    <label htmlFor="firstName" className="block text-sm font-medium text-gray-900">Keresztnév</label>
                    <input
                      id="firstName"
                      type="text"
                      required
                      value={formData.firstName}
                      onChange={(e) => setFormData({ ...formData, firstName: e.target.value })}
                      className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 text-gray-900 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-red-500 sm:text-sm"
                      placeholder="János"
                    />
                  </div>

                  <div>
                    <label htmlFor="lastName" className="block text-sm font-medium text-gray-900">Vezetéknév</label>
                    <input
                      id="lastName"
                      type="text"
                      required
                      value={formData.lastName}
                      onChange={(e) => setFormData({ ...formData, lastName: e.target.value })}
                      className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 text-gray-900 placeholder-gray-400 focus:outline-none focus:ring-2 focus:ring-red-500 focus:border-red-500 sm:text-sm"
                      placeholder="Kovács"
                    />
                  </div>
                </div>

                <div className="mt-6 flex flex-col-reverse sm:flex-row sm:justify-end sm:space-x-3 space-y-3 space-y-reverse sm:space-y-0">
                  <button
                    type="button"
                    onClick={() => {
                      setShowInviteModal(false);
                      setFormData({ email: '', firstName: '', lastName: '' });
                    }}
                    className="w-full sm:w-auto inline-flex justify-center items-center px-4 py-2 border border-gray-300 shadow-sm text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 transition"
                  >
                    Mégse
                  </button>
                  <button
                    type="submit"
                    className="w-full sm:w-auto inline-flex justify-center items-center px-4 py-2 border border-transparent shadow-sm text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 transition"
                  >
                    <UserPlusIcon className="h-5 w-5 mr-2" />
                    Meghívás küldése
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {/* Edit Modal */}
      {editingMember && (
        <div className="fixed z-50 inset-0 overflow-y-auto" aria-labelledby="edit-modal-title" role="dialog" aria-modal="true">
          <div className="flex items-center justify-center min-h-screen pt-4 px-4 pb-20 text-center sm:block sm:p-0">
            <div className="fixed inset-0 bg-gray-500 bg-opacity-75 transition-opacity" onClick={() => setEditingMember(null)} aria-hidden="true"></div>

            <span className="hidden sm:inline-block sm:align-middle sm:h-screen" aria-hidden="true">&#8203;</span>

            <div className="relative inline-block align-bottom bg-white rounded-lg px-4 pt-5 pb-4 text-left overflow-hidden shadow-xl transform transition-all sm:my-8 sm:align-middle sm:max-w-lg sm:w-full sm:p-6">
              <form onSubmit={handleUpdate}>
                <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4">
                  Munkatárs szerkesztése
                </h3>

                <div className="space-y-4">
                  <div>
                    <label className="block text-sm font-medium text-gray-700">Email (nem módosítható)</label>
                    <input
                      type="email"
                      disabled
                      value={formData.email}
                      className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 bg-gray-100 cursor-not-allowed"
                    />
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700">Keresztnév</label>
                    <input
                      type="text"
                      required
                      value={formData.firstName}
                      onChange={(e) => setFormData({ ...formData, firstName: e.target.value })}
                      className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-red-500 focus:border-red-500"
                    />
                  </div>

                  <div>
                    <label className="block text-sm font-medium text-gray-700">Vezetéknév</label>
                    <input
                      type="text"
                      required
                      value={formData.lastName}
                      onChange={(e) => setFormData({ ...formData, lastName: e.target.value })}
                      className="mt-1 block w-full border border-gray-300 rounded-md shadow-sm py-2 px-3 focus:outline-none focus:ring-red-500 focus:border-red-500"
                    />
                  </div>
                </div>

                <div className="mt-5 sm:mt-6 sm:grid sm:grid-cols-2 sm:gap-3 sm:grid-flow-row-dense">
                  <button
                    type="submit"
                    className="w-full inline-flex justify-center rounded-md border border-transparent shadow-sm px-4 py-2 bg-red-600 text-base font-medium text-white hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 sm:col-start-2 sm:text-sm"
                  >
                    Mentés
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setEditingMember(null);
                      setFormData({ email: '', firstName: '', lastName: '' });
                    }}
                    className="mt-3 w-full inline-flex justify-center rounded-md border border-gray-300 shadow-sm px-4 py-2 bg-white text-base font-medium text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 sm:mt-0 sm:col-start-1 sm:text-sm"
                  >
                    Mégse
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
