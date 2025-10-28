'use client';

import { useEffect } from 'react';

export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    console.error('Global error:', error);
  }, [error]);

  return (
    <html>
      <body>
        <div className="min-h-screen flex items-center justify-center bg-red-50">
          <div className="max-w-lg w-full text-center px-4">
            <div className="mb-8">
              <div className="mx-auto flex items-center justify-center h-16 w-16 rounded-full bg-red-100">
                <svg
                  className="h-8 w-8 text-red-600"
                  xmlns="http://www.w3.org/2000/svg"
                  fill="none"
                  viewBox="0 0 24 24"
                  stroke="currentColor"
                >
                  <path
                    strokeLinecap="round"
                    strokeLinejoin="round"
                    strokeWidth={2}
                    d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z"
                  />
                </svg>
              </div>
            </div>
            
            <h1 className="text-4xl font-bold text-gray-900 mb-4">
              Kritikus rendszerhiba
            </h1>
            
            <p className="text-gray-700 mb-8">
              Sajnáljuk, de egy súlyos hiba lépett fel az alkalmazásban. 
              Kérjük, frissítse az oldalt vagy próbálja meg később.
            </p>
            
            <div className="space-y-4">
              <button
                onClick={reset}
                className="w-full bg-red-600 text-white px-6 py-3 rounded-md hover:bg-red-700 transition-colors font-medium"
              >
                Alkalmazás újraindítása
              </button>
              
              <button
                onClick={() => window.location.reload()}
                className="w-full bg-gray-600 text-white px-6 py-3 rounded-md hover:bg-gray-700 transition-colors font-medium"
              >
                Oldal frissítése
              </button>
            </div>
            
            {error.digest && (
              <div className="mt-8 p-4 bg-gray-100 rounded-md">
                <p className="text-sm text-gray-600">
                  <strong>Hiba azonosító:</strong> {error.digest}
                </p>
                <p className="text-xs text-gray-500 mt-2">
                  Kérjük, mentse el ezt az azonosítót a hibajelentéshez.
                </p>
              </div>
            )}
          </div>
        </div>
      </body>
    </html>
  );
}