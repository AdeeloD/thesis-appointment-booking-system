'use client';

import { useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuthStore } from '@/store/auth';
import { UserRole } from '@/lib/types';

interface RoleProtectionProps {
  children: React.ReactNode;
  allowedRoles: UserRole[];
  redirectTo?: string;
}

export default function RoleProtection({
  children,
  allowedRoles,
  redirectTo = '/'
}: RoleProtectionProps) {
  const { user, isAuthenticated, isInitialized } = useAuthStore();
  const router = useRouter();

  useEffect(() => {
    if (!isInitialized) return;

    if (!isAuthenticated || !user) {
      router.push('/auth/login');
      return;
    }

    // Check if service provider is not approved (treat null/undefined as not approved)
    if (user.role === 'ServiceProvider' && user.isApproved !== true) {
      router.push('/pending-approval');
      return;
    }

    // Check if team member's service provider is not approved (treat null/undefined as not approved)
    if (user.role === 'TeamMember' && user.serviceProvider?.isApproved !== true) {
      router.push('/pending-approval');
      return;
    }

    if (!allowedRoles.includes(user.role as UserRole)) {
      router.push(redirectTo);
      return;
    }
  }, [user, isAuthenticated, isInitialized, allowedRoles, redirectTo, router]);

  // Show loading while checking auth
  if (!isInitialized) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-gray-50">
        <div className="text-center">
          <div className="inline-block animate-spin rounded-full h-8 w-8 border-b-2 border-red-600"></div>
          <p className="mt-2 text-gray-600">Betöltés...</p>
        </div>
      </div>
    );
  }

  // Don't render content if not authenticated, not authorized, or service provider not approved
  if (!isAuthenticated || !user || !allowedRoles.includes(user.role as UserRole) ||
      (user.role === 'ServiceProvider' && user.isApproved !== true) ||
      (user.role === 'TeamMember' && user.serviceProvider?.isApproved !== true)) {
    return null;
  }

  return <>{children}</>;
}