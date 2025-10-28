'use client';

import { TeamMember } from '@/lib/types/team';
import { CheckIcon, XMarkIcon, InformationCircleIcon } from '@heroicons/react/24/outline';

interface TeamMemberTableProps {
  members: TeamMember[];
  onMemberAction: (memberId: string, action: 'approve' | 'reject') => void;
  onViewDetails: (member: TeamMember) => void;
  showActions?: boolean;
}

export default function TeamMemberTable({ members, onMemberAction, onViewDetails, showActions = true }: TeamMemberTableProps) {
  const formatDate = (dateString?: string) => {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleDateString('hu-HU');
  };

  const getStatusBadge = (member: TeamMember) => {
    if (member.isActive) {
      return (
        <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-green-100 text-green-800">
          Aktív
        </span>
      );
    }
    if (member.isInvitationAccepted && !member.isActive) {
      return (
        <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-yellow-100 text-yellow-800">
          Jóváhagyásra vár
        </span>
      );
    }
    return (
      <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-gray-100 text-gray-800">
        Meghívva
      </span>
    );
  };

  if (members.length === 0) {
    return (
      <div className="bg-white px-6 py-14">
        <div className="text-center">
          <p className="text-gray-500">Nincsenek munkatársak.</p>
        </div>
      </div>
    );
  }

  return (
    <table className="min-w-full divide-y divide-gray-300">
      <thead className="bg-gray-50">
        <tr>
          <th scope="col" className="py-3.5 pl-4 pr-3 text-left text-sm font-semibold text-gray-900 sm:pl-6">
            Név
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            E-mail
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Szolgáltató
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Státusz
          </th>
          <th scope="col" className="px-3 py-3.5 text-left text-sm font-semibold text-gray-900">
            Meghívva
          </th>
          <th scope="col" className="relative py-3.5 pl-3 pr-4 sm:pr-6">
            <span className="sr-only">Műveletek</span>
          </th>
        </tr>
      </thead>
      <tbody className="divide-y divide-gray-200 bg-white">
        {members.map((member) => (
          <tr key={member.id}>
            <td className="whitespace-nowrap py-4 pl-4 pr-3 text-sm sm:pl-6">
              <div className="font-medium text-gray-900">
                {member.firstName} {member.lastName}
              </div>
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {member.email}
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {member.serviceProviderName}
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {getStatusBadge(member)}
            </td>
            <td className="whitespace-nowrap px-3 py-4 text-sm text-gray-500">
              {formatDate(member.invitedAt)}
            </td>
            <td className="relative whitespace-nowrap py-4 pl-3 pr-4 text-right text-sm font-medium sm:pr-6">
              <div className="flex items-center justify-end space-x-2">
                <button
                  onClick={() => onViewDetails(member)}
                  className="inline-flex items-center px-2.5 py-1.5 border border-gray-300 text-xs font-medium rounded text-gray-700 bg-white hover:bg-gray-50"
                >
                  <InformationCircleIcon className="h-4 w-4 mr-1" />
                  Részletek
                </button>
                {showActions && member.isInvitationAccepted && !member.isActive && (
                  <>
                    <button
                      onClick={() => onMemberAction(member.id, 'approve')}
                      className="inline-flex items-center px-2.5 py-1.5 border border-transparent text-xs font-medium rounded text-white bg-red-600 hover:bg-red-700"
                    >
                      <CheckIcon className="h-4 w-4 mr-1" />
                      Jóváhagyás
                    </button>
                    <button
                      onClick={() => onMemberAction(member.id, 'reject')}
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
