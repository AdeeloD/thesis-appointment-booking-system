'use client';

import { useState } from 'react';
import { Service } from '@/lib/types';
import { PencilIcon, TrashIcon, ClockIcon, CurrencyDollarIcon } from '@heroicons/react/24/outline';

interface ServiceCardProps {
  service: Service;
  onEdit: (serviceId: string, serviceData: Partial<Service>) => Promise<void>;
  onDelete: (serviceId: string) => Promise<void>;
}

export default function ServiceCard({ service, onEdit, onDelete }: ServiceCardProps) {
  const [isEditing, setIsEditing] = useState(false);
  const [editData, setEditData] = useState({
    name: service.name,
    description: service.description,
    duration: service.duration,
    price: service.price,
    category: service.category,
  });

  const handleEdit = async () => {
    try {
      await onEdit(service.id, editData);
      setIsEditing(false);
    } catch (error) {
      console.error('Failed to update service:', error);
    }
  };

  const handleDelete = async () => {
    if (window.confirm('Biztosan törölni szeretné ezt a szolgáltatást?')) {
      try {
        await onDelete(service.id);
      } catch (error) {
        console.error('Failed to delete service:', error);
      }
    }
  };

  const handleCancel = () => {
    setEditData({
      name: service.name,
      description: service.description,
      duration: service.duration,
      price: service.price,
      category: service.category,
    });
    setIsEditing(false);
  };

  if (isEditing) {
    return (
      <div className="bg-white overflow-hidden shadow rounded-lg border border-red-200">
        <div className="p-6">
          <div className="space-y-4">
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">Szolgáltatás neve</label>
              <input
                type="text"
                value={editData.name}
                onChange={(e) => setEditData({ ...editData, name: e.target.value })}
                className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
              />
            </div>
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">Leírás</label>
              <textarea
                value={editData.description}
                onChange={(e) => setEditData({ ...editData, description: e.target.value })}
                rows={2}
                className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
              />
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">Időtartam (perc)</label>
                <input
                  type="number"
                  value={editData.duration}
                  onChange={(e) => setEditData({ ...editData, duration: parseInt(e.target.value) || 0 })}
                  className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">Ár (Ft)</label>
                <input
                  type="number"
                  value={editData.price}
                  onChange={(e) => setEditData({ ...editData, price: parseInt(e.target.value)})}
                  className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
                />
              </div>
            </div>
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">Kategória</label>
              <input
                type="text"
                value={editData.category}
                onChange={(e) => setEditData({ ...editData, category: e.target.value })}
                className="block w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-red-500 focus:border-red-500"
              />
            </div>
            <div className="flex space-x-3 pt-4">
              <button
                onClick={handleEdit}
                className="flex-1 inline-flex justify-center items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-red-600 hover:bg-red-700"
              >
                Mentés
              </button>
              <button
                onClick={handleCancel}
                className="flex-1 inline-flex justify-center items-center px-4 py-2 border border-gray-300 text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50"
              >
                Mégse
              </button>
            </div>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="bg-white overflow-hidden shadow rounded-lg hover:shadow-md transition-shadow">
      <div className="p-6">
        <div className="flex items-center justify-between mb-4">
          <div className="flex items-center space-x-2">
            <h3 className="text-lg font-medium text-gray-900">{service.name}</h3>
            <span className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
              service.isActive ? 'bg-red-100 text-red-800' : 'bg-gray-100 text-gray-800'
            }`}>
              {service.isActive ? 'Aktív' : 'Inaktív'}
            </span>
          </div>
          <div className="flex space-x-2">
            <button
              onClick={() => setIsEditing(true)}
              className="p-2 text-gray-400 hover:text-red-600 transition-colors"
              title="Szerkesztés"
            >
              <PencilIcon className="h-4 w-4" />
            </button>
            <button
              onClick={handleDelete}
              className="p-2 text-gray-400 hover:text-red-600 transition-colors"
              title="Törlés"
            >
              <TrashIcon className="h-4 w-4" />
            </button>
          </div>
        </div>

        <p className="text-sm text-gray-600 mb-4">{service.description}</p>

        <div className="space-y-2">
          <div className="flex items-center text-sm text-gray-500">
            <ClockIcon className="h-4 w-4 mr-2" />
            {service.duration} perc
          </div>
          <div className="flex items-center text-sm text-gray-500">
            <CurrencyDollarIcon className="h-4 w-4 mr-2" />
            {service.price.toLocaleString('hu-HU')} Ft
          </div>
        </div>

        <div className="mt-4 pt-4 border-t border-gray-200">
          <div className="flex items-center justify-between">
            <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-red-100 text-red-800">
              {service.category}
            </span>
            <div className="text-xs text-gray-500">
              Létrehozva: {new Date(service.createdAt).toLocaleDateString('hu-HU')}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}