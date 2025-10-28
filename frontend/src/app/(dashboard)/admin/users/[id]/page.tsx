'use client';

import { useState, useEffect, use } from 'react';
import { useRouter } from 'next/navigation';
import { useAuthStore } from '@/store/auth';
import { API_BASE_URL } from '@/lib/api';
import Link from 'next/link';

interface UserDetailProps {
  params: Promise<{
    id: string;
  }>;
}

interface User {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  role: string;
  createdAt: string;
  serviceProvider?: {
    id: string;
    businessName: string;
    description: string;
    address: string;
    phone: string;
    isApproved: boolean;
    services: Array<{
      id: string;
      name: string;
      category: string;
      price: number;
      isActive: boolean;
    }>;
  };
}

export default function UserDetail({ params }: UserDetailProps) {
  const router = useRouter();
  const { token, isAuthenticated, user: currentUser } = useAuthStore();
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const [updating, setUpdating] = useState(false);
  const unwrappedParams = use(params);

  useEffect(() => {
    if (!isAuthenticated || currentUser?.role !== 'Admin') {
      router.push('/');
      return;
    }

    fetchUser();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isAuthenticated, currentUser, router, unwrappedParams.id]);

  const fetchUser = async () => {
    try {
      const response = await fetch(`${API_BASE_URL}/auth/user/${unwrappedParams.id}`, {
        headers: {
          'Authorization': `Bearer ${token}`
        }
      });

      if (response.ok) {
        const data = await response.json();
        setUser(data.data);
      } else {
        router.push('/admin/dashboard');
      }
    } catch (error) {
      console.error('Error fetching user:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleApproveServiceProvider = async () => {
    if (!user?.serviceProvider) return;

    setUpdating(true);
    try {
      const response = await fetch(`${API_BASE_URL}/serviceproviders/${user.serviceProvider.id}/approve`, {
        method: 'POST',
        headers: {
          'Authorization': `Bearer ${token}`
        }
      });

      if (response.ok) {
        await fetchUser(); // Refresh user data
        alert('Szolgáltató sikeresen jóváhagyva!');
      } else {
        const error = await response.json();
        alert(`Hiba a jóváhagyás során: ${error.message}`);
      }
    } catch (error) {
      console.error('Error approving service provider:', error);
      alert('Hiba történt a jóváhagyás során');
    } finally {
      setUpdating(false);
    }
  };

  const handleRejectServiceProvider = async () => {
    if (!user?.serviceProvider) return;

    setUpdating(true);
    try {
      const response = await fetch(`${API_BASE_URL}/serviceproviders/${user.serviceProvider.id}/reject`, {
        method: 'POST',
        headers: {
          'Authorization': `Bearer ${token}`
        }
      });

      if (response.ok) {
        await fetchUser(); // Refresh user data
        alert('Szolgáltató elutasítva!');
      } else {
        const error = await response.json();
        alert(`Hiba az elutasítás során: ${error.message}`);
      }
    } catch (error) {
      console.error('Error rejecting service provider:', error);
      alert('Hiba történt az elutasítás során');
    } finally {
      setUpdating(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center min-h-96">
        <div className="animate-spin rounded-full h-12 w-12 border-4 border-red-200 border-t-red-600"></div>
      </div>
    );
  }

  if (!user) {
    return (
      <div className="text-center py-12">
        <h2 className="text-2xl font-bold text-gray-900 mb-4">Felhasználó nem található</h2>
        <Link
          href="/admin/dashboard"
          className="text-red-600 hover:text-red-500"
        >
          Vissza a dashboard-ra
        </Link>
      </div>
    );
  }

  const roleMap: Record<string, string> = {
    'Admin': 'Adminisztrátor',
    'ServiceProvider': 'Szolgáltató',
    'Customer': 'Ügyfél'
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">
            {user.firstName} {user.lastName}
          </h1>
          <p className="text-gray-600">{user.email}</p>
        </div>
        <div className="flex items-center space-x-3">
          <span className={`px-3 py-1 rounded-full text-sm font-medium ${
            user.role === 'Admin' ? 'bg-red-100 text-red-800' :
            user.role === 'ServiceProvider' ? 'bg-red-100 text-red-800' :
            'bg-red-100 text-red-800'
          }`}>
            {roleMap[user.role] || user.role}
          </span>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        {/* User Information */}
        <div className="bg-white shadow-sm rounded-lg p-6">
          <h2 className="text-lg font-medium text-gray-900 mb-4">Felhasználói adatok</h2>
          
          <div className="space-y-4">
            <div>
              <label className="text-sm font-medium text-gray-700">Név</label>
              <p className="text-gray-900">{user.firstName} {user.lastName}</p>
            </div>

            <div>
              <label className="text-sm font-medium text-gray-700">E-mail cím</label>
              <p className="text-gray-900">{user.email}</p>
            </div>

            <div>
              <label className="text-sm font-medium text-gray-700">Szerep</label>
              <p className="text-gray-900">{roleMap[user.role] || user.role}</p>
            </div>

            <div>
              <label className="text-sm font-medium text-gray-700">Regisztráció időpontja</label>
              <p className="text-gray-900">
                {new Date(user.createdAt).toLocaleString('hu-HU')}
              </p>
            </div>
          </div>
        </div>

        {/* Service Provider Information */}
        {user.serviceProvider && (
          <div className="bg-white shadow-sm rounded-lg p-6">
            <div className="flex items-center justify-between mb-4">
              <h2 className="text-lg font-medium text-gray-900">Szolgáltató adatok</h2>
              <span className={`px-2 py-1 rounded-full text-xs font-medium ${
                user.serviceProvider.isApproved 
                  ? 'bg-red-100 text-red-800' 
                  : 'bg-red-100 text-red-800'
              }`}>
                {user.serviceProvider.isApproved ? 'Jóváhagyva' : 'Jóváhagyásra vár'}
              </span>
            </div>
            
            <div className="space-y-4">
              <div>
                <label className="text-sm font-medium text-gray-700">Üzlet neve</label>
                <p className="text-gray-900">{user.serviceProvider.businessName}</p>
              </div>

              <div>
                <label className="text-sm font-medium text-gray-700">Leírás</label>
                <p className="text-gray-900">{user.serviceProvider.description}</p>
              </div>

              <div>
                <label className="text-sm font-medium text-gray-700">Cím</label>
                <p className="text-gray-900">{user.serviceProvider.address}</p>
              </div>

              <div>
                <label className="text-sm font-medium text-gray-700">Telefon</label>
                <p className="text-gray-900">{user.serviceProvider.phone}</p>
              </div>
            </div>

            {/* Approval Actions */}
            {!user.serviceProvider.isApproved && (
              <div className="mt-6 flex space-x-3">
                <button
                  onClick={handleApproveServiceProvider}
                  disabled={updating}
                  className="flex-1 px-4 py-2 bg-red-600 text-white rounded-md hover:bg-red-700 transition-colors disabled:bg-gray-300"
                >
                  {updating ? 'Frissítés...' : 'Jóváhagyás'}
                </button>
                <button
                  onClick={handleRejectServiceProvider}
                  disabled={updating}
                  className="flex-1 px-4 py-2 bg-red-600 text-white rounded-md hover:bg-red-700 transition-colors disabled:bg-gray-300"
                >
                  {updating ? 'Frissítés...' : 'Elutasítás'}
                </button>
              </div>
            )}
          </div>
        )}
      </div>

      {/* Services */}
      {user.serviceProvider?.services && user.serviceProvider.services.length > 0 && (
        <div className="bg-white shadow-sm rounded-lg p-6">
          <h2 className="text-lg font-medium text-gray-900 mb-4">
            Szolgáltatások ({user.serviceProvider.services.length})
          </h2>
          
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {user.serviceProvider.services.map((service) => (
              <div key={service.id} className="border border-gray-200 rounded-lg p-4">
                <div className="flex items-start justify-between mb-2">
                  <h3 className="font-medium text-gray-900">{service.name}</h3>
                  <span className={`px-2 py-1 rounded-full text-xs font-medium ${
                    service.isActive 
                      ? 'bg-red-100 text-red-800' 
                      : 'bg-gray-100 text-gray-800'
                  }`}>
                    {service.isActive ? 'Aktív' : 'Inaktív'}
                  </span>
                </div>
                <p className="text-sm text-gray-600 mb-2">{service.category}</p>
                <p className="text-lg font-bold text-red-600">
                  {service.price.toLocaleString('hu-HU')} Ft
                </p>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Actions */}
      <div className="flex space-x-3">
        <Link
          href="/admin/dashboard"
          className="px-4 py-2 bg-gray-200 text-gray-900 rounded-md hover:bg-gray-300 transition-colors font-medium"
        >
          Vissza a dashboard-ra
        </Link>
      </div>
    </div>
  );
}