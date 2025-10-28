import { notFound } from 'next/navigation';
import Link from 'next/link';

interface ServiceDetailProps {
  params: Promise<{
    id: string;
  }>;
}

async function getService(id: string) {
  try {
    const apiUrl = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5167/api';
    const res = await fetch(`${apiUrl}/services/${id}`, {
      cache: 'no-store'
    });
    
    if (!res.ok) {
      return null;
    }
    
    return res.json();
  } catch (error) {
    console.error('Error fetching service:', error);
    return null;
  }
}

export default async function ServiceDetail({ params }: ServiceDetailProps) {
  const resolvedParams = await params;
  const serviceResponse = await getService(resolvedParams.id);
  
  if (!serviceResponse?.data) {
    notFound();
  }

  const service = serviceResponse.data;

  return (
    <div className="min-h-screen bg-gray-50 py-8">
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
        {/* Breadcrumb */}
        <nav className="flex mb-8" aria-label="Breadcrumb">
          <ol className="inline-flex items-center space-x-1 md:space-x-3">
            <li className="inline-flex items-center">
              <Link href="/" className="text-gray-700 hover:text-gray-900">
                Főoldal
              </Link>
            </li>
            <li>
              <div className="flex items-center">
                <span className="mx-2 text-gray-400">/</span>
                <Link href="/services" className="text-gray-700 hover:text-gray-900">
                  Szolgáltatások
                </Link>
              </div>
            </li>
            <li aria-current="page">
              <div className="flex items-center">
                <span className="mx-2 text-gray-400">/</span>
                <span className="text-gray-500">{service.name}</span>
              </div>
            </li>
          </ol>
        </nav>

        <div className="bg-white shadow-lg rounded-lg overflow-hidden">
          {/* Service Header */}
          <div className="px-6 py-8 border-b border-gray-200">
            <div className="flex items-start justify-between">
              <div>
                <h1 className="text-3xl font-bold text-gray-900 mb-2">
                  {service.name}
                </h1>
                <p className="text-lg text-gray-600 mb-4">
                  {service.description}
                </p>
                <div className="flex items-center space-x-6">
                  <div className="flex items-center text-gray-600">
                    <svg className="h-5 w-5 mr-2" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
                    </svg>
                    <span>{service.duration} perc</span>
                  </div>
                  <div className="flex items-center text-gray-600">
                    <svg className="h-5 w-5 mr-2" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M7 7h.01M7 3h5c.512 0 1.024.195 1.414.586l7 7a2 2 0 010 2.828l-7 7a2 2 0 01-2.828 0l-7-7A1.998 1.998 0 013 12V7a4 4 0 014-4z" />
                    </svg>
                    <span>{service.category}</span>
                  </div>
                </div>
              </div>
              
              <div className="text-right">
                <div className="text-3xl font-bold text-red-600 mb-2">
                  {service.price.toLocaleString('hu-HU')} Ft
                </div>
                <Link
                  href={`/services/${service.id}/book`}
                  className="bg-red-600 text-white px-6 py-3 rounded-md hover:bg-red-700 transition-colors inline-block"
                >
                  Foglalás
                </Link>
              </div>
            </div>
          </div>

          {/* Service Provider Info */}
          <div className="px-6 py-6 border-b border-gray-200">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">
              Szolgáltató információi
            </h2>
            {service.serviceProvider && (
              <div className="flex items-start space-x-4">
                <div className="flex-shrink-0">
                  <div className="h-12 w-12 bg-red-100 rounded-full flex items-center justify-center">
                    <span className="text-red-600 font-medium">
                      {service.serviceProvider.businessName?.charAt(0) || 'S'}
                    </span>
                  </div>
                </div>
                <div>
                  <h3 className="text-lg font-medium text-gray-900">
                    {service.serviceProvider.businessName}
                  </h3>
                  <p className="text-gray-600 mt-1">
                    {service.serviceProvider.description}
                  </p>
                  {service.serviceProvider.address && (
                    <div className="flex items-center mt-2 text-gray-500">
                      <svg className="h-4 w-4 mr-1" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
                      </svg>
                      <span>{service.serviceProvider.address}</span>
                    </div>
                  )}
                  {service.serviceProvider.phone && (
                    <div className="flex items-center mt-1 text-gray-500">
                      <svg className="h-4 w-4 mr-1" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 5a2 2 0 012-2h3.28a1 1 0 01.948.684l1.498 4.493a1 1 0 01-.502 1.21l-2.257 1.13a11.042 11.042 0 005.516 5.516l1.13-2.257a1 1 0 011.21-.502l4.493 1.498a1 1 0 01.684.949V19a2 2 0 01-2 2h-1C9.716 21 3 14.284 3 6V5z" />
                      </svg>
                      <span>{service.serviceProvider.phone}</span>
                    </div>
                  )}
                </div>
              </div>
            )}
          </div>

          {/* Action Buttons */}
          <div className="px-6 py-6">
            <div className="flex space-x-4">
              <Link
                href={`/services/${service.id}/book`}
                className="flex-1 bg-red-600 text-white text-center px-4 py-3 rounded-md hover:bg-red-700 transition-colors font-medium"
              >
                Foglalás indítása
              </Link>
              <Link
                href={`/services/${service.id}/available-slots`}
                className="flex-1 bg-gray-200 text-gray-900 text-center px-4 py-3 rounded-md hover:bg-gray-300 transition-colors font-medium"
              >
                Elérhető időpontok
              </Link>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}