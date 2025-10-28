'use client';

import { useState, useEffect } from 'react';
import { useAuthStore } from '@/store/auth';
import { serviceProviderApi } from '@/lib/api';
import { getCategoryOptions } from '@/lib/categories';
import { ServiceProvider } from '@/lib/types';
import {
  MapPinIcon,
  PhoneIcon,
  BuildingStorefrontIcon,
  EnvelopeIcon,
  TrashIcon,
  ExclamationTriangleIcon
} from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

export default function ProviderSettingsPage() {
  const { user, logout, updateUser } = useAuthStore();
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [serviceProvider, setServiceProvider] = useState<ServiceProvider | null>(null);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const categories = getCategoryOptions();
  const [formData, setFormData] = useState({
    businessName: '',
    description: '',
    address: '',
    phone: '',
    website: '',
    category: ''
  });

  useEffect(() => {
    fetchProviderData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user]);

  const fetchProviderData = async () => {
    try {
      // For TeamMember, use the serviceProvider from user object
      // For ServiceProvider, fetch from API using userId
      let userProvider: ServiceProvider | null = null;

      if (user?.serviceProvider) {
        // User already has serviceProvider data (ServiceProvider or TeamMember)
        userProvider = user.serviceProvider;
      } else if (user?.role === 'ServiceProvider') {
        // Fallback: fetch provider data from API
        const response = await serviceProviderApi.getAll(1, 10);
        const providers = response.data.data.data || response.data.data;
        userProvider = providers.find((p: ServiceProvider) => p.userId === user?.id) || null;
      }

      if (userProvider) {
        setServiceProvider(userProvider);
        setFormData({
          businessName: userProvider.businessName || '',
          description: userProvider.description || '',
          address: userProvider.address || '',
          phone: userProvider.phone || '',
          website: userProvider.website || '',
          category: userProvider.category || ''
        });
      }
    } catch (error) {
      console.error('Failed to fetch provider data:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    // TeamMembers cannot modify settings
    if (user?.role === 'TeamMember') {
      toast.error('Munkatársak nem módosíthatják a vállalkozás beállításait');
      return;
    }

    setSaving(true);

    try {
      if (serviceProvider) {
        const response = await serviceProviderApi.update(serviceProvider.id, formData);
        const updatedProvider = response.data.data || response.data;
        setServiceProvider(updatedProvider);
        // Update formData with the response to ensure consistency
        setFormData({
          businessName: updatedProvider.businessName || '',
          description: updatedProvider.description || '',
          address: updatedProvider.address || '',
          phone: updatedProvider.phone || '',
          website: updatedProvider.website || '',
          category: updatedProvider.category || ''
        });

        // Update the user in the auth store to persist the changes
        if (user) {
          updateUser({
            ...user,
            serviceProvider: updatedProvider
          });
        }

        toast.success('Beállítások sikeresen mentve!');
      } else {
        // Create a new service provider profile
        const createData = {
          ...formData,
          userId: user?.id
        };
        const response = await serviceProviderApi.create(createData);
        const newProvider = response.data.data || response.data;
        setServiceProvider(newProvider);

        // Update the user in the auth store
        if (user) {
          updateUser({
            ...user,
            serviceProvider: newProvider
          });
        }

        toast.success('Szolgáltató profil sikeresen létrehozva!');
      }
    } catch (error) {
      console.error('Failed to save settings:', error);
      const errorMessage = (error as { response?: { data?: { message?: string } } }).response?.data?.message || 'Hiba történt a mentés során!';
      toast.error(errorMessage);
    } finally {
      setSaving(false);
    }
  };

  const handleInputChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => {
    const { name, value } = e.target;
    setFormData(prev => ({
      ...prev,
      [name]: value
    }));
  };

  const handleSendGdprEmail = async () => {
    if (!serviceProvider) return;

    if (!confirm('Biztos hogy GDPR tájékoztató emailt küld minden ügyfélnek?')) {
      return;
    }

    setSaving(true);
    try {
      const response = await fetch(
        `${process.env.NEXT_PUBLIC_API_URL}/service-providers/${serviceProvider.id}/send-gdpr-notice`,
        {
          method: 'POST',
          headers: {
            'Authorization': `Bearer ${localStorage.getItem('token')}`,
            'Content-Type': 'application/json',
          },
        }
      );

      const data = await response.json();

      if (response.ok) {
        toast.success(data.message || 'GDPR tájékoztató emailek kiküldve!');
      } else {
        toast.error(data.message || 'Hiba történt az email küldés során');
      }
    } catch (error) {
      console.error('Failed to send GDPR email:', error);
      toast.error('Hiba történt az email küldés során');
    } finally {
      setSaving(false);
    }
  };

  const handleDeleteAccount = async () => {
    if (!user?.id) return;

    setDeleting(true);
    try {
      // Delete the user account using the self-delete endpoint
      const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/auth/delete-account`, {
        method: 'DELETE',
        headers: {
          'Authorization': `Bearer ${localStorage.getItem('token')}`,
        },
      });

      if (response.ok) {
        toast.success('Fiók sikeresen törölve!');
        logout();
        window.location.href = '/';
      } else {
        const errorData = await response.json();
        toast.error(errorData.message || 'Hiba történt a fiók törlésekor');
      }
    } catch (error) {
      console.error('Failed to delete account:', error);
      toast.error('Hiba történt a fiók törlésekor');
    } finally {
      setDeleting(false);
      setShowDeleteConfirm(false);
    }
  };

  if (loading) {
    return (
      <div className="animate-pulse">
        <div className="space-y-8">
          <div className="h-8 rounded w-1/4"></div>
          <div className="grid grid-cols-1 gap-6">
            <div className="bg-white shadow rounded-lg p-6">
              <div className="space-y-4">
                <div className="h-6 rounded w-1/3"></div>
                <div className="h-10  rounded"></div>
                <div className="h-10  rounded"></div>
                <div className="h-24  rounded"></div>
              </div>
            </div>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="max-w-4xl mx-auto py-6">
      <div className="md:flex md:items-center md:justify-between">
        <div className="min-w-0 flex-1">
          <h1 className="text-2xl font-bold leading-7 text-gray-900 sm:truncate sm:text-3xl">
            Beállítások
          </h1>
          <p className="mt-1 text-sm text-gray-500">
            Szolgáltatói profil kezelése
          </p>
        </div>
      </div>

      <div className="mt-8 space-y-8">
        {/* Üzleti adatok */}
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4 flex items-center">
              <BuildingStorefrontIcon className="h-5 w-5 mr-2 text-red-600" />
              Üzleti adatok
            </h3>

            <form onSubmit={handleSubmit} className="space-y-6">
              <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
                <div>
                  <label htmlFor="businessName" className="block text-sm font-medium text-gray-700">
                    Vállalkozás neve
                  </label>
                  <input
                    type="text"
                    name="businessName"
                    id="businessName"
                    value={formData.businessName}
                    onChange={handleInputChange}
                    className="mt-1 block w-full border-gray-300 rounded-md shadow-sm focus:ring-red-500 focus:border-red-500 sm:text-sm"
                    required
                  />
                </div>

                <div>
                  <label htmlFor="category" className="block text-sm font-medium text-gray-700">
                    Kategória
                  </label>
                  <select
                    name="category"
                    id="category"
                    value={formData.category}
                    onChange={handleInputChange}
                    className="mt-1 block w-full border-gray-300 rounded-md shadow-sm focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  >
                    <option value="">Válasszon kategóriát</option>
                    {categories.map((category) => (
                      <option key={category.value} value={category.value}>
                        {category.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="sm:col-span-2">
                  <label htmlFor="address" className="flex items-center text-sm font-medium text-gray-700">
                    <MapPinIcon className="h-4 w-4 mr-1" />
                    Cím
                  </label>
                  <input
                    type="text"
                    name="address"
                    id="address"
                    value={formData.address}
                    onChange={handleInputChange}
                    className="mt-1 block w-full border-gray-300 rounded-md shadow-sm focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  />
                </div>

                <div>
                  <label htmlFor="phone" className="flex items-center text-sm font-medium text-gray-700">
                    <PhoneIcon className="h-4 w-4 mr-1" />
                    Telefonszám
                  </label>
                  <input
                    type="tel"
                    name="phone"
                    id="phone"
                    value={formData.phone}
                    onChange={handleInputChange}
                    className="mt-1 block w-full border-gray-300 rounded-md shadow-sm focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  />
                </div>

                <div>
                  <label htmlFor="website" className="block text-sm font-medium text-gray-700">
                    Weboldal
                  </label>
                  <input
                    type="url"
                    name="website"
                    id="website"
                    value={formData.website}
                    onChange={handleInputChange}
                    className="mt-1 block w-full border-gray-300 rounded-md shadow-sm focus:ring-red-500 focus:border-red-500 sm:text-sm"
                    placeholder="https://..."
                  />
                </div>

                <div className="sm:col-span-2">
                  <label htmlFor="description" className="block text-sm font-medium text-gray-700">
                    Leírás
                  </label>
                  <textarea
                    name="description"
                    id="description"
                    rows={4}
                    value={formData.description}
                    onChange={handleInputChange}
                    className="mt-1 block w-full border-gray-300 rounded-md shadow-sm focus:ring-red-500 focus:border-red-500 sm:text-sm"
                    placeholder="Rövid leírás a szolgáltatásról..."
                  />
                </div>
              </div>

              <div className="flex justify-end">
                <button
                  type="submit"
                  disabled={saving}
                  className="ml-3 inline-flex justify-center py-2 px-4 border border-transparent shadow-sm text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50"
                >
                  {saving ? 'Mentés...' : 'Mentés'}
                </button>
              </div>
            </form>
          </div>
        </div>

        {/* GDPR és Adatvédelmi beállítások */}
        <div className="bg-white shadow rounded-lg">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4 flex items-center">
              <EnvelopeIcon className="h-5 w-5 mr-2 text-red-600" />
              GDPR és Adatvédelmi beállítások
            </h3>

            <div className="space-y-6">
              <div className="bg-gray-50 p-4 rounded-md">
                <h4 className="text-md font-medium text-gray-900 mb-2">Adatvédelmi tájékoztató</h4>
                <p className="text-sm text-gray-600 mb-4">
                  Az európai uniós GDPR rendelet értelmében kötelező tájékoztatnia kell ügyfeleit az adatkezelési gyakorlatokról.
                </p>

                <div className="space-y-4">
                  <div>
                    <h5 className="text-sm font-medium text-gray-900 mb-2">Mit gyűjtünk és miért?</h5>
                    <ul className="text-sm text-gray-600 space-y-1">
                      <li>• Név, telefonszám, email cím - foglalás és kapcsolattartás céljából</li>
                      <li>• Foglalás részletei - szolgáltatás teljesítéséhez</li>
                      <li>• Egészségügyi információk (ha releváns) - biztonságos szolgáltatásnyújtáshoz</li>
                    </ul>
                  </div>

                  <div>
                    <h5 className="text-sm font-medium text-gray-900 mb-2">Adatok tárolása</h5>
                    <p className="text-sm text-gray-600">
                      Az adatokat csak a szükséges ideig tároljuk, általában 3 évig a könyvelési kötelezettségek miatt.
                    </p>
                  </div>

                  <div>
                    <h5 className="text-sm font-medium text-gray-900 mb-2">Ügyfél jogai</h5>
                    <ul className="text-sm text-gray-600 space-y-1">
                      <li>• Hozzáférés az adatokhoz</li>
                      <li>• Adatok helyesbítése</li>
                      <li>• Adatok törlése (&quot;elfeledtetéshez való jog&quot;)</li>
                      <li>• Adatkezelés korlátozása</li>
                      <li>• Adathordozhatóság</li>
                    </ul>
                  </div>
                </div>
              </div>

              <div className="bg-blue-50 p-4 rounded-md">
                <h4 className="text-md font-medium text-gray-900 mb-2">Adatvédelmi kapcsolat</h4>
                <p className="text-sm text-gray-600 mb-2">
                  Adatvédelmi kérdések esetén ügyfelei a következő elérhetőségeken kereshetik Önt:
                </p>
                <div className="text-sm text-gray-700">
                  <p><strong>Email:</strong> {user?.email || 'nincs megadva'}</p>
                  <p><strong>Telefon:</strong> {formData.phone || 'nincs megadva'}</p>
                  <p><strong>Cím:</strong> {formData.address || 'nincs megadva'}</p>
                </div>
              </div>

              <div className="bg-amber-50 p-4 rounded-md">
                <h4 className="text-md font-medium text-gray-900 mb-2">Fontos tudnivalók</h4>
                <ul className="text-sm text-gray-600 space-y-1">
                  <li>• Ez egy alapvető GDPR tájékoztató</li>
                  <li>• Javasoljuk, hogy konzultáljon jogi szakértővel a teljes megfelelőséghez</li>
                  <li>• A tájékoztatót tegye elérhetővé weboldalán és üzletében</li>
                  <li>• Dokumentálja az ügyfelek hozzájárulását az adatkezeléshez</li>
                </ul>
              </div>

              <div className="flex justify-between items-center pt-4 border-t">
                <a
                  href="/legal/privacy"
                  target="_blank"
                  className="text-sm text-blue-600 hover:text-blue-800"
                >
                  Teljes adatvédelmi tájékoztató megtekintése →
                </a>
                <button
                  type="button"
                  onClick={handleSendGdprEmail}
                  disabled={!serviceProvider || saving}
                  className="inline-flex items-center px-3 py-2 border border-gray-300 shadow-sm text-sm leading-4 font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  Email tájékoztató küldése
                </button>
              </div>
            </div>
          </div>
        </div>

        {/* Fiók törlése */}
        <div className="bg-white shadow rounded-lg border-l-4 border-red-400">
          <div className="px-4 py-5 sm:p-6">
            <h3 className="text-lg leading-6 font-medium text-gray-900 mb-4 flex items-center">
              <ExclamationTriangleIcon className="h-5 w-5 mr-2 text-red-600" />
              Veszélyes zóna
            </h3>

            <div className="bg-red-50 p-4 rounded-md">
              <div className="flex items-start">
                <div className="flex-shrink-0">
                  <TrashIcon className="h-5 w-5 text-red-400" />
                </div>
                <div className="ml-3">
                  <h4 className="text-sm font-medium text-red-800">
                    Fiók törlése
                  </h4>
                  <div className="mt-2 text-sm text-red-700">
                    <p>
                      <strong>Figyelem!</strong> A fiók törlése végérvényes és visszafordíthatatlan művelet.
                    </p>
                    <p className="mt-2">A törlés után elvesznek:</p>
                    <ul className="mt-1 ml-5 list-disc">
                      <li>Szolgáltatói profil és összes szolgáltatás</li>
                      <li>Minden foglalás és foglalási előzmény</li>
                      <li>Munkaidő beállítások</li>
                      <li>Összes személyes adat</li>
                    </ul>
                  </div>
                  <div className="mt-4">
                    <button
                      type="button"
                      onClick={() => setShowDeleteConfirm(true)}
                      className="inline-flex items-center px-3 py-2 border border-transparent text-sm leading-4 font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500"
                    >
                      <TrashIcon className="h-4 w-4 mr-2" />
                      Fiók törlése
                    </button>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Delete Confirmation Modal */}
      {showDeleteConfirm && (
        <div className="fixed inset-0 z-50 overflow-y-auto">
          <div className="flex items-end justify-center min-h-screen pt-4 px-4 pb-20 text-center sm:block sm:p-0">
            <div className="fixed inset-0 bg-white bg-opacity-50 transition-opacity" onClick={() => !deleting && setShowDeleteConfirm(false)}></div>
            <div className="inline-block align-bottom bg-white rounded-lg text-left overflow-hidden shadow-xl transform transition-all sm:my-8 sm:align-middle sm:max-w-lg sm:w-full relative z-50" onClick={(e) => e.stopPropagation()}>
              <div className="bg-white px-4 pt-5 pb-4 sm:p-6 sm:pb-4">
                <div className="sm:flex sm:items-start">
                  <div className="mx-auto flex-shrink-0 flex items-center justify-center h-12 w-12 rounded-full bg-red-100 sm:mx-0 sm:h-10 sm:w-10">
                    <ExclamationTriangleIcon className="h-6 w-6 text-red-600" />
                  </div>
                  <div className="mt-3 text-center sm:mt-0 sm:ml-4 sm:text-left">
                    <h3 className="text-lg leading-6 font-medium text-gray-900">
                      Fiók törlésének megerősítése
                    </h3>
                    <div className="mt-2">
                      <p className="text-sm text-gray-500">
                        Biztosan törölni szeretné a fiókját? Ez a művelet <strong>visszafordíthatatlan</strong>.
                      </p>
                      <p className="text-sm text-red-600 mt-2">
                        Minden adat, szolgáltatás és foglalás véglegesen törlésre kerül.
                      </p>
                    </div>
                  </div>
                </div>
              </div>
              <div className="bg-gray-50 px-4 py-3 sm:px-6 sm:flex sm:flex-row-reverse">
                <button
                  type="button"
                  onClick={handleDeleteAccount}
                  disabled={deleting}
                  className="w-full inline-flex justify-center rounded-md border border-transparent shadow-sm px-4 py-2 bg-red-600 text-base font-medium text-white hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 sm:ml-3 sm:w-auto sm:text-sm disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  {deleting ? 'Törlés...' : 'Igen, törlöm a fiókot'}
                </button>
                <button
                  type="button"
                  onClick={() => setShowDeleteConfirm(false)}
                  disabled={deleting}
                  className="mt-3 w-full inline-flex justify-center rounded-md border border-gray-300 shadow-sm px-4 py-2 bg-white text-base font-medium text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 sm:mt-0 sm:ml-3 sm:w-auto sm:text-sm disabled:cursor-not-allowed"
                >
                  Mégse
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}