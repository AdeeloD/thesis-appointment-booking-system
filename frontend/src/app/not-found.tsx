'use client';

import Link from 'next/link';
import { useTranslations } from 'next-intl';

export default function NotFound() {
  const t = useTranslations('NotFoundPage');

  return (
    <div className="min-h-screen flex items-center justify-center bg-gray-50">
      <div className="max-w-md w-full text-center">
        <div className="mb-8">
          <div className="mx-auto flex items-center justify-center h-16 w-16 rounded-full bg-red-100">
            <span className="text-3xl font-bold text-red-600">404</span>
          </div>
        </div>

        <h1 className="text-4xl font-bold text-gray-900 mb-4">{t('title')}</h1>

        <p className="text-gray-600 mb-8">
          {t('description')}
        </p>

        <div className="space-y-4">
          <Link
            href="/"
            className="inline-block w-full bg-red-600 text-white px-6 py-3 rounded-md hover:bg-red-700 transition-colors font-medium"
          >
            {t('backToHome')}
          </Link>

          <Link
            href="/services"
            className="inline-block w-full bg-gray-200 text-gray-900 px-6 py-3 rounded-md hover:bg-gray-300 transition-colors font-medium"
          >
            {t('viewServices')}
          </Link>
        </div>

        <div className="mt-12 text-sm text-gray-500">
          <p>{t('contactSupport')}</p>
        </div>
      </div>
    </div>
  );
}