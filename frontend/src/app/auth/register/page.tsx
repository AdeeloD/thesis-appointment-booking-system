'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { useAuthStore } from '@/store/auth';
import { UserRole } from '@/lib/types';
import Link from 'next/link';
import { EyeIcon, EyeSlashIcon } from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';
import { getAllCities } from '@/lib/cities';
import { getCategoryOptions } from '@/lib/categories';

export default function RegisterPage() {
  const router = useRouter();
  const { register, isLoading } = useAuthStore();
  const [showPassword, setShowPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const cities = getAllCities();
  const categories = getCategoryOptions();
  const [formData, setFormData] = useState({
    email: '',
    password: '',
    confirmPassword: '',
    firstName: '',
    lastName: '',
    role: UserRole.ServiceProvider,
    companyName: '',
    companyCity: '',
    companyAddress: '',
    companyPhone: '',
    companyCategory: '',
    taxNumber: '',
    legalForm: '',
    acceptTerms: false,
    acceptDataProcessing: false,
    acceptDataProcessingAgreement: false
  });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    // Prevent double submission
    if (isSubmitting || isLoading) {
      console.warn('Form submission already in progress');
      return;
    }

    if (!formData.email || !formData.password || !formData.firstName || !formData.lastName ||
        !formData.companyName || !formData.companyCity || !formData.companyAddress ||
        !formData.companyPhone || !formData.companyCategory || !formData.taxNumber || !formData.legalForm) {
      toast.error('Kérjük töltse ki az összes kötelező mezőt');
      return;
    }

    if (!formData.acceptTerms || !formData.acceptDataProcessing || !formData.acceptDataProcessingAgreement) {
      toast.error('Minden jognyilatkozat elfogadása kötelező');
      return;
    }

    if (formData.password !== formData.confirmPassword) {
      toast.error('A jelszavak nem egyeznek');
      return;
    }

    if (formData.password.length < 12) {
      toast.error('A jelszó legalább 12 karakter hosszú legyen');
      return;
    }


    if (!/\d/.test(formData.password)) {
      toast.error('A jelszónak tartalmaznia kell legalább egy számot');
      return;
    }

    if (!/[A-Z]/.test(formData.password)) {
      toast.error('A jelszónak tartalmaznia kell legalább egy nagybetűt');
      return;
    }

    if (!/[a-z]/.test(formData.password)) {
      toast.error('A jelszónak tartalmaznia kell legalább egy kisbetűt');
      return;
    }

    if(!/[!@#$%^&*(),.?":{}|<>]/.test(formData.password)) {
      toast.error('A jelszónak tartalmaznia kell legalább egy speciális karaktert');
      return;
    }

    setIsSubmitting(true);
    try {
      await register({
        email: formData.email,
        password: formData.password,
        firstName: formData.firstName,
        lastName: formData.lastName,
        role: formData.role,
        companyName: formData.companyName,
        companyCity: formData.companyCity,
        companyAddress: formData.companyAddress,
        companyPhone: formData.companyPhone,
        companyCategory: formData.companyCategory,
        taxNumber: formData.taxNumber,
        legalForm: formData.legalForm
      });
      toast.success('Sikeres regisztráció! A fiókja jóváhagyásra vár.');

      // ServiceProvider goes to registration success page
      // They cannot login until admin approval
      router.push('/auth/registration-success');
    } catch (error: unknown) {
      setIsSubmitting(false); // Re-enable submission only on error

      let errorMessage = 'Regisztráció sikertelen';

      if (error instanceof Error) {
        if (error.message.includes('security token') || error.message.includes('CSRF')) {
          errorMessage = 'Biztonsági hiba történt. Kérjük frissítse az oldalt és próbálja újra.';
        } else if (error.message.includes('already in progress')) {
          errorMessage = 'Regisztráció már folyamatban van. Kérjük várjon.';
          return; // Don't show error toast for duplicate requests
        } else if ('response' in error &&
          typeof error.response === 'object' && error.response !== null &&
          'data' in error.response && typeof error.response.data === 'object' &&
          error.response.data !== null && 'message' in error.response.data) {
          errorMessage = String(error.response.data.message);
        }
      }

      toast.error(errorMessage);
    }
  };

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) => {
    const { name, type, value } = e.target;

    if (type === 'checkbox') {
      const checked = (e.target as HTMLInputElement).checked;
      setFormData(prev => ({
        ...prev,
        [name]: checked
      }));
    } else {
      setFormData(prev => ({
        ...prev,
        [name]: value
      }));
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-gray-50 py-12 px-4 sm:px-6 lg:px-8">
      <div className="max-w-md w-full space-y-8">
        <div>
          <h2 className="mt-6 text-center text-3xl font-extrabold text-gray-900">
            Regisztráció
          </h2>
          <p className="mt-2 text-center text-sm text-gray-600">
            Már van fiókja?{' '}
            <Link
              href="/auth/login"
              className="font-medium text-red-600 hover:text-red-500"
            >
              Bejelentkezés
            </Link>
          </p>
        </div>
        
        <form className="mt-8 space-y-6" onSubmit={handleSubmit}>
          <div className="space-y-4">
            <div className="space-y-4 pb-4 border-b">
              <h3 className="text-lg font-medium text-gray-900">Kapcsolattartó adatok</h3>

              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label htmlFor="firstName" className="block text-sm font-medium text-gray-700">
                    Keresztnév *
                  </label>
                  <input
                    id="firstName"
                    name="firstName"
                    type="text"
                    required
                    className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                    placeholder="Keresztnév"
                    value={formData.firstName}
                    onChange={handleChange}
                    disabled={isLoading}
                  />
                </div>

                <div>
                  <label htmlFor="lastName" className="block text-sm font-medium text-gray-700">
                    Vezetéknév *
                  </label>
                  <input
                    id="lastName"
                    name="lastName"
                    type="text"
                    required
                    className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                    placeholder="Vezetéknév"
                    value={formData.lastName}
                    onChange={handleChange}
                    disabled={isLoading}
                  />
                </div>
              </div>

              <div>
                <label htmlFor="email" className="block text-sm font-medium text-gray-700">
                  Kapcsolattartó e-mail (belépéshez, értesítésekhez) *
                </label>
                <input
                  id="email"
                  name="email"
                  type="email"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  placeholder="E-mail cím"
                  value={formData.email}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>

              <div>
                <label htmlFor="password" className="block text-sm font-medium text-gray-700">
                  Jelszó (A jelszó legalább 12 karakter hosszú legyen, tartalmaznia kell számot, nagybetűt, kisbetűt és speciális karaktert) *
                </label>
                <div className="mt-1 relative">
                  <input
                    id="password"
                    name="password"
                    type={showPassword ? 'text' : 'password'}
                    required
                    className="appearance-none relative block w-full px-3 py-2 pr-10 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                    placeholder="Jelszó"
                    value={formData.password}
                    onChange={handleChange}
                    disabled={isLoading}
                  />
                  <button
                    type="button"
                    className="absolute inset-y-0 right-0 pr-3 flex items-center"
                    onClick={() => setShowPassword(!showPassword)}
                  >
                    {showPassword ? (
                      <EyeSlashIcon className="h-5 w-5 text-gray-400" />
                    ) : (
                      <EyeIcon className="h-5 w-5 text-gray-400" />
                    )}
                  </button>
                </div>
              </div>

              <div>
                <label htmlFor="confirmPassword" className="block text-sm font-medium text-gray-700">
                  Jelszó megerősítése *
                </label>
                <input
                  id="confirmPassword"
                  name="confirmPassword"
                  type={showPassword ? 'text' : 'password'}
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  placeholder="Jelszó megerősítése"
                  value={formData.confirmPassword}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>
            </div>

            <div>
              <input type="hidden" name="role" value={UserRole.ServiceProvider} />
              <p className="text-sm text-gray-600 bg-gray-50 p-3 rounded-md">
                <strong>Szolgáltatói regisztráció</strong><br />
                A regisztráció után az adminisztrátor jóváhagyása szükséges a rendszer használatához.
              </p>
            </div>

            <div className="space-y-4 pt-4 border-t">
              <h3 className="text-lg font-medium text-gray-900">Vállalkozás azonosítása</h3>

              <div>
                <label htmlFor="legalForm" className="block text-sm font-medium text-gray-700">
                  Jogállás/cégforma *
                </label>
                <select
                  id="legalForm"
                  name="legalForm"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  value={formData.legalForm}
                  onChange={handleChange}
                  disabled={isLoading}
                >
                  <option value="">Válasszon jogállást</option>
                  <option value="egyeni">Egyéni vállalkozó</option>
                  <option value="bt">Betéti társaság (Bt.)</option>
                  <option value="kft">Korlátolt felelősségű társaság (Kft.)</option>
                  <option value="zrt">Zártkörűen működő részvénytársaság (Zrt.)</option>
                  <option value="nyrt">Nyilvánosan működő részvénytársaság (Nyrt.)</option>
                  <option value="egyeb">Egyéb</option>
                </select>
              </div>

              <div>
                <label htmlFor="companyName" className="block text-sm font-medium text-gray-700">
                  Vállalkozás neve (számlázási név) *
                </label>
                <input
                  id="companyName"
                  name="companyName"
                  type="text"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  placeholder="Például: Minta Kft."
                  value={formData.companyName}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>

              <div>
                <label htmlFor="companyCity" className="block text-sm font-medium text-gray-700">
                  Város *
                </label>
                <select
                  id="companyCity"
                  name="companyCity"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  value={formData.companyCity}
                  onChange={handleChange}
                  disabled={isLoading}
                >
                  <option value="">Válasszon várost</option>
                  {cities.map((city) => (
                    <option key={city} value={city}>
                      {city}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label htmlFor="companyAddress" className="block text-sm font-medium text-gray-700">
                  Számlázási cím ( Település ,utca, irányítószám) *
                </label>
                <input
                  id="companyAddress"
                  name="companyAddress"
                  type="text"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  placeholder="Például: Fő utca 123, 1051"
                  value={formData.companyAddress}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>

              <div>
                <label htmlFor="taxNumber" className="block text-sm font-medium text-gray-700">
                  Adószám (HU) / Közösségi adószám (EU VAT ID) *
                </label>
                <input
                  id="taxNumber"
                  name="taxNumber"
                  type="text"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  placeholder="Például: 12345678-1-23"
                  value={formData.taxNumber}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>

              <div>
                <label htmlFor="companyPhone" className="block text-sm font-medium text-gray-700">
                  Telefonszám *
                </label>
                <input
                  id="companyPhone"
                  name="companyPhone"
                  type="tel"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  placeholder="Például: +36 30 123 4567"
                  value={formData.companyPhone}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>

              <div>
                <label htmlFor="companyCategory" className="block text-sm font-medium text-gray-700">
                  Szolgáltatási kategória *
                </label>
                <select
                  id="companyCategory"
                  name="companyCategory"
                  required
                  className="mt-1 appearance-none relative block w-full px-3 py-2 border border-gray-300 rounded-md placeholder-gray-500 text-gray-900 focus:outline-none focus:ring-red-500 focus:border-red-500 sm:text-sm"
                  value={formData.companyCategory}
                  onChange={handleChange}
                  disabled={isLoading}
                >
                  <option value="">Válasszon kategóriát</option>
                  {categories.map((category) => (
                    <option key={category.value} value={category.value}>
                      {category.label}
                    </option>
                  ))}
                </select>
              </div>
            </div>
          </div>

          <div className="space-y-4 pt-4 border-t">
            <h3 className="text-lg font-medium text-gray-900">Jognyilatkozatok</h3>

            <div className="flex items-start space-x-3">
              <div className="flex-shrink-0">
                <input
                  id="acceptTerms"
                  name="acceptTerms"
                  type="checkbox"
                  required
                  className="h-4 w-4 text-red-600 focus:ring-red-500 border-gray-300 rounded"
                  checked={formData.acceptTerms}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>
              <div className="min-w-0 flex-1 text-sm">
                <label htmlFor="acceptTerms" className="font-medium text-gray-700">
                  ÁSZF elfogadása (szerződéses jogalap) *
                </label>
                <p className="text-gray-500 text-xs mt-1">
                  Elfogadom a{' '}
                  <Link
                    href="/legal/terms"
                    className="text-red-600 hover:text-red-500 underline"
                    target="_blank"
                    rel="noopener noreferrer"
                  >
                    Általános Szerződési Feltételeket
                  </Link>
                  .
                </p>
              </div>
            </div>

            <div className="flex items-start space-x-3">
              <div className="flex-shrink-0">
                <input
                  id="acceptDataProcessing"
                  name="acceptDataProcessing"
                  type="checkbox"
                  required
                  className="h-4 w-4 text-red-600 focus:ring-red-500 border-gray-300 rounded"
                  checked={formData.acceptDataProcessing}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>
              <div className="min-w-0 flex-1 text-sm">
                <label htmlFor="acceptDataProcessing" className="font-medium text-gray-700">
                  Adatkezelési tájékoztató tudomásul vétele *
                </label>
                <p className="text-gray-500 text-xs mt-1">
                  Tudomásul veszem az{' '}
                  <Link
                    href="/legal/privacy"
                    className="text-red-600 hover:text-red-500 underline"
                    target="_blank"
                    rel="noopener noreferrer"
                  >
                    adatkezelési tájékoztatót
                  </Link>
                  {' '}és hozzájárulok személyes adataim kezeléséhez.
                </p>
              </div>
            </div>

            <div className="flex items-start space-x-3">
              <div className="flex-shrink-0">
                <input
                  id="acceptDataProcessingAgreement"
                  name="acceptDataProcessingAgreement"
                  type="checkbox"
                  required
                  className="h-4 w-4 text-red-600 focus:ring-red-500 border-gray-300 rounded"
                  checked={formData.acceptDataProcessingAgreement}
                  onChange={handleChange}
                  disabled={isLoading}
                />
              </div>
              <div className="min-w-0 flex-1 text-sm">
                <label htmlFor="acceptDataProcessingAgreement" className="font-medium text-gray-700">
                  Adatfeldolgozói megállapodás elfogadása *
                </label>
                <p className="text-gray-500 text-xs mt-1">
                  Elfogadom az adatfeldolgozói megállapodást az ügyfélvég felhasználói adatainak kezelésére vonatkozóan.
                </p>
              </div>
            </div>
          </div>

          <div>
            <button
              type="submit"
              disabled={isLoading || isSubmitting}
              className="group relative w-full flex justify-center py-2 px-4 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-red-500 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              {isLoading || isSubmitting ? 'Regisztráció...' : 'Regisztráció'}
            </button>
          </div>

          <div className="text-center">
            <Link
              href="/"
              className="text-sm text-red-600 hover:text-red-500"
            >
              ← Vissza a főoldalra
            </Link>
          </div>
        </form>
      </div>
    </div>
  );
}