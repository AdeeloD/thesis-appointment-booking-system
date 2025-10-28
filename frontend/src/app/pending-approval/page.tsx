'use client';

import { useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuthStore } from '@/store/auth';

export default function PendingApprovalPage() {
  const { user, logout } = useAuthStore();
  const router = useRouter();

  useEffect(() => {
    if (!user) {
      router.push('/auth/login');
      return;
    }

    // If user is approved or not a service provider/team member, redirect to appropriate page
    if (user.role === 'ServiceProvider') {
      // Only redirect if explicitly approved
      if (user.isApproved === true) {
        router.push('/provider/dashboard');
        return;
      }
    } else if (user.role === 'TeamMember') {
      // Only redirect if service provider is explicitly approved
      if (user.serviceProvider?.isApproved === true) {
        router.push('/provider/dashboard');
        return;
      }
    } else {
      // Not a service provider or team member
      router.push('/dashboard');
      return;
    }
  }, [user, router]);

  if (!user) {
    return null;
  }

  return (
    <div className="min-h-screen flex items-center justify-center py-12 px-4 sm:px-6 lg:px-8">
      <div className="bg-white overflow-hidden shadow rounded-lg max-w-md w-full">
        <div className="text-center px-6 py-8">
          <div className="mx-auto flex items-center justify-center h-12 w-12 rounded-full bg-yellow-100 mb-4">
            <svg className="h-6 w-6 text-yellow-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
          <h1 className="text-xl font-medium">
            Regisztráció jóváhagyás alatt
          </h1>
          <p className="text-sm">
            Köszönjük a regisztrációját! {user.role === 'ServiceProvider' ? 'Szolgáltatói fiókja' : 'A szolgáltatói profil, amelyhez tartozol'} jelenleg admin jóváhagyásra vár.
          </p>
        </div>

        <div className="px-6 pb-8 space-y-6">
          <div className="text-sm text-black">
            <div className="flex items-center space-x-3 mb-3">
              <svg className="h-5 w-5 text-green-500" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              <span>Sikeres regisztráció</span>
            </div>
            <div className="flex items-center space-x-3 mb-3">
              <svg className="h-5 w-5 text-red-500" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 8l7.89 4.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
              </svg>
              <span>E-mail értesítés elküldve az adminnak</span>
            </div>
            <div className="flex items-center space-x-3 mb-3">
              <svg className="h-5 w-5 text-yellow-500" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              <span>Admin jóváhagyásra vár</span>
            </div>
          </div>

          <div className="bg-red-50 border border-red-200 rounded-lg p-4">
            <p className="text-sm text-red-700">
              <strong>Mi történik ezután?</strong>
            </p>
            <ul className="mt-2 text-sm text-red-600 space-y-1">
              <li>• Az adminok felülvizsgálják a regisztrációját</li>
              <li>• E-mail értesítést kap a döntésről</li>
              <li>• Jóváhagyás után hozzáférhet a szolgáltatói funkciókhéz</li>
            </ul>
          </div>

          <div className="pt-4">
            <button
              onClick={logout}
              className="w-full bg-white border rounded-md py-2 px-4 text-sm font-medium  hover:bg-red-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
            >
              Kijelentkezés
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}