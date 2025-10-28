export enum TeamMemberStatus {
  PendingInvitation = 'PendingInvitation',
  PendingApproval = 'PendingApproval',
  Active = 'Active',
  Inactive = 'Inactive'
}

export interface TeamMember {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  serviceProviderId: string;
  serviceProviderName: string;
  invitedAt?: string;
  joinedAt?: string;
  isActive: boolean;
  isInvitationAccepted: boolean;
  createdAt: string;
  updatedAt: string;
  // Computed status property
  status: TeamMemberStatus;
}

export interface CreateTeamMemberDto {
  email: string;
  firstName: string;
  lastName: string;
}

export interface UpdateTeamMemberDto {
  firstName: string;
  lastName: string;
}

export interface AcceptTeamInvitationDto {
  token: string;
  password: string;
  confirmPassword: string;
}
