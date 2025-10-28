'use client';

import { useEffect} from 'react';
import { useRouter } from 'next/navigation'; 
import { useAuthStore } from '@/store/auth';
import { CalendarIcon, ClockIcon, UserGroupIcon } from '@heroicons/react/24/outline';

export default function HomePage() {
  const router = useRouter();
  const { isAuthenticated, user, isInitialized, initialize, logout } = useAuthStore();

  useEffect(() => {
    initialize();
  }, [initialize]);

 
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

  const features = [
    {
      name: ' Online időpontfoglalás',
      description: 'Pár kattintással lefoglalhatja az időpontot',
      icon: CalendarIcon,
    },
    {
      name: 'Emlékeztetők',
      description: 'Email-es értesítések a foglalás előtt.',
      icon: ClockIcon,
    },
    {
      name: 'Regisztráció nélkül',
      description: 'Név, email és telefonszám megadásával foglalhat',
      icon: UserGroupIcon,
    },
  ];

  return (
    <div className="min-h-screen">
      <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
        {/* Header */}
        <header className="flex items-center justify-between py-6">
          <div className="flex items-center">
            <h1 className="text-2xl font-bold text-gray-900">Időpontfoglalás</h1>
          </div>
          <div className="flex items-center space-x-6">
            {isAuthenticated && user ? (
              <>
                <span className="text-gray-700 font-bold">
                  Üdvözöljük, {user.firstName} {user.lastName}!
                </span>
                <button
                  onClick={() => {
                    switch (user.role) {
                      case 'Admin':
                        router.push('/admin/dashboard');
                        break;
                      case 'ServiceProvider':
                        router.push('/provider/dashboard');
                        break;
                      default:
                        router.push('/');
                        break;
                    }
                  }}
                  className="rounded-md bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
                >
                  Dashboard
                </button>
                <button
                  onClick={() => {
                    logout();
                    router.refresh();
                  }}
                  className="rounded-md bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
                >
                  Kilépés
                </button>
              </>
            ) : (
              <>
                <button
                  onClick={() => router.push('/auth/login')}
                  className="rounded-md bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
                >
                  Bejelentkezés
                </button>
                <button
                  onClick={() => router.push('/auth/register')}
                  className="rounded-md bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
                >
                  Regisztráció
                </button>
              </>
            )}
          </div>
        </header>

        {/* Hero Section */}
        <div className="py-16 sm:py-24">
          <div className="text-center">
            <h1 className="text-4xl font-bold tracking-tight text-gray-900 sm:text-6xl">Időpontfoglaló Rendszer</h1>
            <p className="mt-6 text-lg leading-8 text-gray-600 max-w-3xl mx-auto">Kezelje foglalásait vagy találja meg a megfelelő szakembert</p>
            <div className="mt-10 flex items-center justify-center gap-x-6">
              <button
                onClick={() => router.push('/services')}
                className="rounded-md bg-red-600 px-3.5 py-2.5 text-sm font-semibold text-white shadow-sm hover:bg-red-500 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-red-600"
              >
                Szolgáltatások böngészése
              </button>
              <button
                onClick={() => router.push('/auth/register')}
                className="text-sm font-semibold leading-6 text-gray-900 hover:text-red-600"
              >
                Szolgáltató regisztráció <span aria-hidden="true">→</span>
              </button>
            </div>
          </div>
        </div>

        {/* Popular Categories Section */}
        <div className="py-16 sm:py-24 bg-red-600 rounded-2xl px-6 ">
          <div className="text-center mb-12">
            <h2 className="text-3xl font-bold tracking-tight text-white sm:text-4xl">Népszerű kategóriák</h2>
            <p className="mt-4 text-lg text-white">Fedezze fel szolgáltatásainkat kategóriák szerint</p>
          </div>

          <div className="grid grid-cols-2 md:grid-cols-4 gap-6">
            {[
              { name: 'Fodrászat', icon: '✂️', color: 'bg-white', category: 'szepsegipar' },
              { name: 'Kozmetika', icon: '💄', color: 'bg-white', category: 'szepsegipar' },
              { name: 'Masszázs', icon: '💆', color: 'bg-white', category: 'spa_wellness_masszazs'},
              { name: 'Fitnesz', icon: '💪', color: 'bg-white', category: 'fitnesz_edzes'},
              { name: 'Orvosi', icon: '🩺', color: 'bg-white', category: 'egeszsegugyi_rendeles'},
              { name: 'Tetoválás', icon: '💉', color: 'bg-white', category: 'tetovalas_piercing'},
              { name: 'Oktatás', icon: '📚', color: 'bg-white', category: 'oktatas'},
              { name: 'Egyéb', icon: '⭐', color: 'bg-white', category: 'egyeb' }
            ].map((item) => (
              <button
                key={item.name}
                onClick={() => router.push(`/services?category=${encodeURIComponent(item.category)}`)}
                className={`${item.color} rounded-lg p-6 text-center hover:scale-105 transition-transform duration-200`}
              >
                <div className="text-3xl mb-2">{item.icon}</div>
                <div className="font-semibold">{item.name}</div>
              </button>
            ))}
          </div>
        </div>

        {/* Features Section */}
        <div className="py-16 sm:py-24">
          <div className="text-center">
            <h2 className="text-3xl font-bold tracking-tight text-gray-900 sm:text-4xl">Funkciók</h2>
            <p className="mt-4 text-lg text-gray-600">Minden, amire szüksége van egy hatékony foglalási rendszerhez</p>
          </div>

          <div className="mt-16 grid grid-cols-1 gap-8 sm:grid-cols-2 lg:grid-cols-3 justify-items-center max-w-4xl mx-auto">
            {features.map((feature) => (
              <div key={feature.name} className="bg-red-500 rounded-lg p-6 shadow-sm border border-red-500 w-full max-w-sm">
                <div className="flex items-center justify-center w-12 h-12 bg-white rounded-lg mb-4 mx-auto">
                  <feature.icon className="w-6 h-6 text-red-600" />
                </div>
                <h3 className="text-lg font-semibold text-white text-center">{feature.name}</h3>
                <p className=" font-bold text-white text-center">{feature.description}</p>
              </div>
            ))}
          </div>
        </div>

        {/* CTA Section */}
        <div className="py-16 sm:py-24">
          <div className="bg-red-600 rounded-2xl px-6 py-16 sm:px-12 sm:py-20">
            <div className="text-center">
              <h2 className="text-3xl font-bold tracking-tight text-white sm:text-4xl">Készen áll?</h2>
              <div className="mt-8 flex flex-col sm:flex-row gap-4 justify-center">
                <button
                  onClick={() => router.push('/services')}
                  className="rounded-md bg-white px-6 py-3 text-base font-semibold text-red-600 hover:bg-gray-50"
                >
                  Időpontfoglalás
                </button>
                <button
                  onClick={() => router.push('/auth/register')}
                  className="rounded-md border border-white px-6 py-3 text-base font-semibold text-white hover:bg-red-700"
                >
                  Szolgáltató regisztráció
                </button>
              </div>
            </div>
          </div>
        </div>

        {/* Footer */}
        <footer className="py-12 border-t border-gray-200">
          <div className="text-center text-gray-600">
            <p>© 2025 Időpontfoglaló Kapcsolat: <a href="mailto:info@idopontfoglaló.hu">info@idopontfoglaló.hu</a> Telefonszám: <a href="tel:+36123456789">+36 1 234 5678</a>  1234 Budapest, Fő utca 1.
            </p>
            <p>
              Jogi információk | <button onClick={() => router.push('/legal/privacy')} >Adatvédelem</button>| <button onClick={() => router.push('/legal/terms')} >Felhasználási feltételek</button>
            </p>
          </div>
        </footer>
      </div>
    </div>
  );
}
