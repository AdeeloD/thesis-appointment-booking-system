'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuthStore } from '@/store/auth';
import { adminApi } from '@/lib/api';
import DataTable from '@/components/tables/DataTable';
import toast from 'react-hot-toast';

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
    isApproved: boolean;
  };
}

interface PaginationData {
  totalCount: number;
  totalPages: number;
  currentPage: number;
  pageSize: number;
}

const roleMap: Record<string, { label: string; color: string }> = {
  'Admin': { label: 'Adminisztrátor', color: 'bg-red-100 text-red-800' },
  'ServiceProvider': { label: 'Szolgáltató', color: 'bg-red-100 text-red-800' }
};

export default function AdminUsersPage() {
  const router = useRouter();
  const { token, isAuthenticated, user: currentUser } = useAuthStore();
  const [users, setUsers] = useState<User[]>([]);
  const [loading, setLoading] = useState(true);
  const [pagination, setPagination] = useState<PaginationData>({
    totalCount: 0,
    totalPages: 0,
    currentPage: 1,
    pageSize: 10
  });
  const [selectedRole, setSelectedRole] = useState('');
  const [showOnlyProviders, setShowOnlyProviders] = useState(false);
  const [showOnlyPending, setShowOnlyPending] = useState(false);

  useEffect(() => {
    if (!isAuthenticated || currentUser?.role !== 'Admin') {
      router.push('/');
      return;
    }

    fetchUsers();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isAuthenticated, currentUser, router, pagination.currentPage, selectedRole, showOnlyProviders, showOnlyPending]);

  const fetchUsers = async () => {
    try {
      setLoading(true);

      const response = await adminApi.getUsers(
        pagination.currentPage,
        pagination.pageSize,
        selectedRole || undefined,
        showOnlyProviders || undefined,
        showOnlyPending || undefined
      );

      console.log('Admin Users API response:', response.data);

      if (response.data.success && response.data.data) {
        const { data: users, totalCount, totalPages } = response.data.data;

        // Filter out admin users from the list - admins shouldn't see themselves or other admins
        const filteredUsers = users.filter((u: User) => u.role !== 'Admin');

        setUsers(filteredUsers);
        setPagination(prev => ({
          ...prev,
          totalCount,
          totalPages
        }));
      } else {
        console.error('Failed to fetch users:', response.data.message);
        setUsers([]);
        toast.error('Hiba történt a felhasználók betöltésekor');
      }
    } catch (error) {
      console.error('Error fetching users:', error);
      setUsers([]);
      toast.error('Hiba történt a felhasználók betöltésekor');
    } finally {
      setLoading(false);
    }
  };

  const handlePageChange = (page: number) => {
    setPagination(prev => ({ ...prev, currentPage: page }));
  };

  const handleApproveServiceProvider = async (providerId: string) => {
    try {
      await adminApi.approveProvider(providerId);
      toast.success('Szolgáltató sikeresen jóváhagyva!');
      fetchUsers();
    } catch (error) {
      console.error('Error approving service provider:', error);
      toast.error('Hiba történt a jóváhagyás során');
    }
  };

  const handleRejectServiceProvider = async (providerId: string) => {
    try {
      await adminApi.rejectProvider(providerId);
      toast.success('Szolgáltató elutasítva!');
      fetchUsers();
    } catch (error) {
      console.error('Error rejecting service provider:', error);
      toast.error('Hiba történt az elutasítás során');
    }
  };

  const handleSendEmail = async (userId: string, email: string) => {
    const subject = prompt('E-mail tárgy:');
    if (!subject) return;

    const message = prompt('E-mail üzenet:');
    if (!message) return;

    try {
      const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/send-email`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify({
          userId,
          email,
          subject,
          message
        })
      });

      if (response.ok) {
        toast.success('E-mail sikeresen elküldve!');
      } else {
        toast.error('Hiba történt az e-mail küldésekor');
      }
    } catch (error) {
      console.error('Error sending email:', error);
      toast.error('Hiba történt az e-mail küldésekor');
    }
  };

  const handleDeleteUser = async (userId: string, userName: string) => {
    if (!confirm(`Biztosan törölni szeretné a következő felhasználót: ${userName}?`)) {
      return;
    }

    try {
      const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/admin/users/${userId}`, {
        method: 'DELETE',
        headers: {
          'Authorization': `Bearer ${token}`
        }
      });

      if (response.ok) {
        toast.success('Felhasználó sikeresen törölve!');
        fetchUsers();
      } else {
        toast.error('Hiba történt a felhasználó törlésekor');
      }
    } catch (error) {
      console.error('Error deleting user:', error);
      toast.error('Hiba történt a felhasználó törlésekor');
    }
  };


  const columns = [
    {
      key: 'name',
      title: 'Név',
      render: (_: string, row: User) => (
        <div>
          <div className="font-medium text-gray-900">
            {row.firstName} {row.lastName}
          </div>
          <div className="text-sm text-gray-500">{row.email}</div>
        </div>
      ),
      sortable: true
    },
    {
      key: 'role',
      title: 'Szerep',
      render: (value: string) => (
        <span className={`px-2 py-1 rounded-full text-xs font-medium ${roleMap[value]?.color || 'bg-gray-100 text-gray-800'}`}>
          {roleMap[value]?.label || value}
        </span>
      )
    },
    {
      key: 'serviceProvider',
      title: 'Szolgáltató státusz',
      render: (serviceProvider: User['serviceProvider']) => {
        if (!serviceProvider) return '-';
        
        return (
          <div>
            <div className="font-medium text-gray-900">{serviceProvider.businessName}</div>
            <span className={`inline-flex px-2 py-1 text-xs font-medium rounded-full ${
              serviceProvider.isApproved 
                ? 'bg-red-100 text-red-800' 
                : 'bg-red-100 text-red-800'
            }`}>
              {serviceProvider.isApproved ? 'Jóváhagyva' : 'Jóváhagyásra vár'}
            </span>
          </div>
        );
      }
    },
    {
      key: 'createdAt',
      title: 'Regisztráció',
      render: (value: string) => new Date(value).toLocaleDateString('hu-HU'),
      sortable: true
    },
    {
      key: 'actions',
      title: 'Műveletek',
      render: (_: string, row: User) => (
        <div className="flex flex-col space-y-1">
          {row.serviceProvider && !row.serviceProvider.isApproved && (
            <>
              <button
                onClick={(e) => {
                  e.stopPropagation();
                  handleApproveServiceProvider(row.serviceProvider!.id);
                }}
                className="text-green-600 hover:text-green-900 text-xs font-medium text-left"
              >
                Jóváhagyás
              </button>
              <button
                onClick={(e) => {
                  e.stopPropagation();
                  handleRejectServiceProvider(row.serviceProvider!.id);
                }}
                className="text-red-600 hover:text-red-900 text-xs font-medium text-left"
              >
                Elutasítás
              </button>
            </>
          )}
          <button
            onClick={(e) => {
              e.stopPropagation();
              handleSendEmail(row.id, row.email);
            }}
            className="text-blue-600 hover:text-blue-900 text-xs font-medium text-left"
          >
            E-mail küldése
          </button>
          <button
            onClick={(e) => {
              e.stopPropagation();
              handleDeleteUser(row.id, `${row.firstName} ${row.lastName}`);
            }}
            className="text-red-600 hover:text-red-900 text-xs font-medium text-left"
          >
            Törlés
          </button>
        </div>
      )
    }
  ];

  const paginationData = {
    currentPage: pagination.currentPage,
    totalPages: pagination.totalPages,
    totalCount: pagination.totalCount,
    pageSize: pagination.pageSize,
    onPageChange: handlePageChange
  };

  const pendingProviders = users.filter(u => u.serviceProvider && !u.serviceProvider.isApproved).length;

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Felhasználók</h1>
          <p className="text-gray-600">Kezelje a rendszer felhasználóit és szolgáltatóit</p>
          {pendingProviders > 0 && (
            <div className="mt-2 p-2 bg-yellow-50 border border-yellow-200 rounded-md">
              <p className="text-sm text-yellow-800">
                {pendingProviders} szolgáltató vár jóváhagyásra
              </p>
            </div>
          )}
        </div>
      </div>

      {/* Filters */}
      <div className="bg-white p-4 rounded-lg shadow space-y-4">
        <h3 className="text-lg font-medium text-gray-900">Szűrők</h3>
        <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">
              Szerep
            </label>
            <select
              value={selectedRole}
              onChange={(e) => setSelectedRole(e.target.value)}
              className="w-full border border-gray-300 rounded-md px-3 py-2 text-sm"
            >
              <option value="">Összes szerep</option>
              <option value="ServiceProvider">Szolgáltatók</option>
              <option value="TeamMember">Szolgáltatói munkatársak</option>
            </select>
          </div>
          <div className="flex items-center space-x-4">
            <label className="flex items-center">
              <input
                type="checkbox"
                checked={showOnlyProviders}
                onChange={(e) => setShowOnlyProviders(e.target.checked)}
                className="mr-2"
              />
              <span className="text-sm text-gray-700">Csak szolgáltatók</span>
            </label>
          </div>
          <div className="flex items-center space-x-4">
            <label className="flex items-center">
              <input
                type="checkbox"
                checked={showOnlyPending}
                onChange={(e) => setShowOnlyPending(e.target.checked)}
                className="mr-2"
              />
              <span className="text-sm text-gray-700">Jóváhagyásra várók</span>
            </label>
          </div>
          <div className="flex items-center">
            <button
              onClick={() => {
                setSelectedRole('');
                setShowOnlyProviders(false);
                setShowOnlyPending(false);
              }}
              className="text-sm text-blue-600 hover:text-blue-800"
            >
              Szűrők törlése
            </button>
          </div>
        </div>
      </div>

      {/* Users Table */}
      <DataTable
        columns={columns}
        data={users}
        loading={loading}
        pagination={paginationData}
        emptyMessage="Nincs felhasználó a rendszerben."
      />
    </div>
  );
}