'use client';

import Link from 'next/link';

export default function RegistrationSuccessPage() {
  return (
    <div className="min-h-screen flex items-center justify-center py-12 px-4 sm:px-6 lg:px-8 bg-gray-50">
      <div className="bg-white overflow-hidden shadow rounded-lg max-w-md w-full">
        <div className="text-center px-6 py-8">
          <div className="mx-auto flex items-center justify-center h-12 w-12 rounded-full bg-green-100 mb-4">
            <svg className="h-6 w-6 text-green-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
            </svg>
          </div>
          <h1 className="text-xl font-medium text-gray-900 mb-2">
            Sikeres regisztráció!
          </h1>
          <p className="text-sm text-gray-600">
            Köszönjük, hogy szolgáltatóként regisztrált az online foglalási rendszerünkbe.
          </p>
        </div>

        <div className="px-6 pb-8 space-y-6">
          <div className="text-sm text-gray-700">
            <div className="flex items-center space-x-3 mb-3">
              <svg className="h-5 w-5 text-green-500 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              <span>Regisztrációja sikeresen létrejött</span>
            </div>
            <div className="flex items-center space-x-3 mb-3">
              <svg className="h-5 w-5 text-green-500 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 8l7.89 4.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
              </svg>
              <span>Megerősítő e-mail kiküldve</span>
            </div>
            <div className="flex items-center space-x-3 mb-3">
              <svg className="h-5 w-5 text-yellow-500 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              <span>Admin jóváhagyásra vár</span>
            </div>
          </div>

          <div className="bg-yellow-50 border border-yellow-200 rounded-lg p-4">
            <p className="text-sm text-yellow-800 font-semibold mb-2">
              Fontos információk:
            </p>
            <ul className="text-sm text-yellow-700 space-y-1 list-disc list-inside">
              <li>Fiókja jelenleg adminisztrátori jóváhagyásra vár</li>
              <li>Addig nem tud bejelentkezni, amíg az admin nem hagyja jóvá a fiókját</li>
              <li>E-mail értesítést kap, amikor a fiókját jóváhagyják</li>
              <li>A jóváhagyás után azonnal elkezdheti használni a rendszert</li>
            </ul>
          </div>

          <div className="bg-red-50 border border-red-200 rounded-lg p-4">
            <p className="text-sm text-red-700">
              <strong>Mi történik ezután?</strong>
            </p>
            <ul className="mt-2 text-sm text-red-600 space-y-1">
              <li>• Az adminok felülvizsgálják a regisztrációját</li>
              <li>• E-mail értesítést kap a döntésről</li>
              <li>• Jóváhagyás után bejelentkezhet és kezelheti szolgáltatásait</li>
              <li>• Létrehozhatja szolgáltatási kínálatát és fogadhatja a foglalásokat</li>
            </ul>
          </div>

          <div className="pt-4 space-y-3">
            <Link
              href="/auth/login"
              className="w-full block text-center bg-red-600 border border-red-600 rounded-md py-2 px-4 text-sm font-medium text-white hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
            >
              Vissza a bejelentkezéshez
            </Link>
            <Link
              href="/"
              className="w-full block text-center bg-white border border-gray-300 rounded-md py-2 px-4 text-sm font-medium text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
            >
              Vissza a főoldalra
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
