'use client';

import { useAuthStore } from '@/store/auth';
import Link from 'next/link';
import { usePathname, useRouter } from 'next/navigation';
import {
  HomeIcon,
  CalendarIcon,
  BuildingStorefrontIcon,
  ClockIcon,
  ChartBarIcon,
  Cog6ToothIcon,
  ArrowRightOnRectangleIcon,
  UsersIcon
} from '@heroicons/react/24/outline';
import { UserRole } from '@/lib/types';

const navigation = [
  { name: 'Dashboard', href: '/provider/dashboard', icon: HomeIcon },
  { name: 'Szolgáltatások', href: '/provider/services', icon: BuildingStorefrontIcon },
  { name: 'Foglalások', href: '/provider/bookings', icon: CalendarIcon },
  { name: 'Munkaidő', href: '/provider/schedule', icon: ClockIcon, hideForTeamMember: true },
  { name: 'Munkatársak', href: '/provider/team', icon: UsersIcon, hideForTeamMember: true },
  { name: 'Jelentések', href: '/provider/reports', icon: ChartBarIcon },
  { name: 'Beállítások', href: '/provider/settings', icon: Cog6ToothIcon },
];

export default function ProviderSidebar() {
  const pathname = usePathname();
  const router = useRouter();
  const { user, logout } = useAuthStore();

  const handleLogout = () => {
    logout();
    router.push('/');
  };

  return (
    <div className="hidden lg:fixed lg:inset-y-0 lg:flex lg:w-72 lg:flex-col">
      <div className="flex min-h-0 flex-1 flex-col border-r border-gray-200 bg-white">
        <div className="flex flex-1 flex-col overflow-y-auto pt-5 pb-4">
          <div className="flex flex-shrink-0 items-center px-4">
            <h2 className="text-lg font-semibold text-gray-900">Szolgáltató Panel</h2>
          </div>
          <nav className="mt-5 flex-1 space-y-1 bg-white px-2" aria-label="Sidebar">
            {navigation
              .filter((item) => {
                // Hide items marked as hideForTeamMember when user is a TeamMember
                if (item.hideForTeamMember && user?.role === UserRole.TeamMember) {
                  return false;
                }
                return true;
              })
              .map((item) => {
                const isActive = pathname === item.href;
                return (
                  <Link
                    key={item.name}
                    href={item.href}
                    className={`group flex items-center px-2 py-2 text-sm font-medium rounded-md ${
                      isActive
                        ? 'bg-gray-100 text-gray-900'
                        : 'text-gray-600 hover:bg-gray-50 hover:text-gray-900'
                    }`}
                  >
                    <item.icon
                      className={`mr-3 flex-shrink-0 h-6 w-6 ${
                        isActive ? 'text-gray-500' : 'text-gray-400 group-hover:text-gray-500'
                      }`}
                      aria-hidden="true"
                    />
                    {item.name}
                  </Link>
                );
              })}
          </nav>
        </div>
        <div className="flex flex-shrink-0 border-t border-gray-200 p-4">
          <div className="flex w-full items-center">
            <div className="flex-1 min-w-0">
              <p className="text-sm font-medium text-gray-900 truncate">
                {user?.firstName} {user?.lastName}
              </p>
              <p className="text-xs text-gray-500 truncate">{user?.email}</p>
            </div>
            <button
              onClick={handleLogout}
              className="ml-3 inline-flex items-center px-2 py-1 border border-transparent text-xs font-medium rounded text-gray-700 bg-gray-100 hover:bg-gray-200"
            >
              <ArrowRightOnRectangleIcon className="h-4 w-4 mr-1" />
              Kilépés
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}