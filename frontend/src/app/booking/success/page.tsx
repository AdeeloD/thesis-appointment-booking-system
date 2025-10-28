'use client';

import { useRouter } from 'next/navigation';
import { CheckCircleIcon } from '@heroicons/react/24/outline';

export default function BookingSuccessPage() {
  const router = useRouter();

  return (
    <div className="min-h-screen bg-gray-50 flex items-center justify-center py-12 px-4 sm:px-6 lg:px-8">
      <div className="max-w-md w-full">
        <div className="bg-white shadow rounded-lg p-8 text-center">
          <div className="mx-auto flex items-center justify-center h-16 w-16 rounded-full bg-red-100 mb-6">
            <CheckCircleIcon className="h-8 w-8 text-red-600" />
          </div>
          
          <h1 className="text-2xl font-bold text-gray-900 mb-4">
            Foglalás sikeres!
          </h1>
          
          <p className="text-gray-600 mb-6">
            Köszönjük foglalását! E-mail értesítést küldtünk a megadott címre a foglalás részleteivel.
            A szolgáltató hamarosan visszajelzést ad a foglalás státuszáról.
          </p>

          <div className="bg-red-50 border border-red-200 rounded-md p-4 mb-6">
            <p className="text-sm text-red-800">
              <strong>Fontos:</strong> A foglalás még nem végleges. A szolgáltató jóváhagyása szükséges.
            </p>
          </div>

          <div className="flex flex-col space-y-3">
            <button
              onClick={() => router.push('/booking')}
              className="w-full bg-red-600 text-white py-2 px-4 rounded-md hover:bg-red-700 transition-colors"
            >
              Új foglalás
            </button>
            
            <button
              onClick={() => router.push('/')}
              className="w-full border border-gray-300 text-gray-700 py-2 px-4 rounded-md hover:bg-gray-50 transition-colors"
            >
              Vissza a főoldalra
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}