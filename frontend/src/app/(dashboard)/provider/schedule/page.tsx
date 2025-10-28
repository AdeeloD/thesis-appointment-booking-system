'use client';

import { useState, useEffect } from 'react';
import { useAuthStore } from '@/store/auth';
import { serviceProviderApi } from '@/lib/api';
import {
  PlusIcon,
  ChevronLeftIcon,
  ChevronRightIcon
} from '@heroicons/react/24/outline';
import toast from 'react-hot-toast';

interface TimeSlot {
  id: string;
  dayOfWeek: number; // 0 = Sunday, 1 = Monday, etc.
  startTime: string;
  endTime: string;
  isAvailable: boolean;
  serviceProviderId: string;
}

interface WorkingHours {
  monday: TimeSlot[];
  tuesday: TimeSlot[];
  wednesday: TimeSlot[];
  thursday: TimeSlot[];
  friday: TimeSlot[];
  saturday: TimeSlot[];
  sunday: TimeSlot[];
}

export default function SchedulePage() {
  const { user } = useAuthStore();
  const [currentDate, setCurrentDate] = useState(new Date());
  const [viewMode, setViewMode] = useState<'week' | 'month'>('week');
  const [workingHours, setWorkingHours] = useState<WorkingHours>({
    monday: [],
    tuesday: [],
    wednesday: [],
    thursday: [],
    friday: [],
    saturday: [],
    sunday: []
  });
  const [loading, setLoading] = useState(true);
  const [serviceProvider, setServiceProvider] = useState<{ id: string; userId?: string } | null>(null);

  const dayNames = [
    'Vasárnap', 'Hétfő', 'Kedd', 'Szerda', 'Csütörtök', 'Péntek', 'Szombat'
  ];

  const dayKeys = [
    'sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'
  ] as const;

  useEffect(() => {
    fetchScheduleData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user]);

  const fetchScheduleData = async () => {
    try {
      setLoading(true);

      // For TeamMember, use the serviceProvider from user object
      // For ServiceProvider, fetch from API using userId
      let userProvider: { id: string; userId?: string } | null = null;

      if (user?.serviceProvider) {
        // User already has serviceProvider data (ServiceProvider or TeamMember)
        userProvider = user.serviceProvider;
      } else if (user?.role === 'ServiceProvider') {
        // Fallback: fetch provider data from API
        const providerResponse = await serviceProviderApi.getAll(1, 10);
        const providers = providerResponse.data.data.data || providerResponse.data.data;
        userProvider = providers.find((p: { id: string; userId?: string }) => p.userId === user?.id);
      }

      if (userProvider) {
        setServiceProvider(userProvider);

        // Fetch existing working hours using the correct API
        try {
          const scheduleResponse = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/WorkingHours/provider/${userProvider.id}`, {
            headers: {
              'Authorization': `Bearer ${localStorage.getItem('token')}`,
              'Content-Type': 'application/json',
            },
          });

          if (scheduleResponse.ok) {
            const scheduleData = await scheduleResponse.json();
            const workingHoursArray = scheduleData.data || [];

            // Convert backend working hours to frontend format
            const convertedWorkingHours: WorkingHours = {
              sunday: [],
              monday: [],
              tuesday: [],
              wednesday: [],
              thursday: [],
              friday: [],
              saturday: []
            };

            interface WorkingHourData {
              id: string;
              dayOfWeek: number;
              startTime: string;
              endTime: string;
              isActive: boolean;
              serviceProviderId: string;
            }

            workingHoursArray.forEach((wh: WorkingHourData) => {
              const timeSlot: TimeSlot = {
                id: wh.id,
                dayOfWeek: wh.dayOfWeek,
                startTime: formatTimeSpan(wh.startTime),
                endTime: formatTimeSpan(wh.endTime),
                isAvailable: wh.isActive,
                serviceProviderId: wh.serviceProviderId
              };

              const dayKey = dayKeys[wh.dayOfWeek];
              convertedWorkingHours[dayKey].push(timeSlot);
            });

            setWorkingHours(convertedWorkingHours);
          }
        } catch (scheduleError) {
          console.error('Failed to fetch schedule:', scheduleError);
        }
      }
    } catch (error) {
      console.error('Failed to fetch schedule data:', error);
    } finally {
      setLoading(false);
    }
  };

  const formatTimeSpan = (timeSpan: string): string => {
    // Convert TimeSpan format (e.g., "09:00:00") to time input format (e.g., "09:00")
    if (timeSpan && timeSpan.includes(':')) {
      const parts = timeSpan.split(':');
      return `${parts[0]}:${parts[1]}`;
    }
    return timeSpan || '09:00';
  };

  const parseTimeToTimeSpan = (timeString: string): string => {
    // Convert time input format (e.g., "09:00") to TimeSpan format (e.g., "09:00:00")
    if (!timeString || !timeString.includes(':')) {
      return '09:00:00';
    }
    return timeString + ':00';
  };

  const addTimeSlot = (dayOfWeek: number) => {
    const dayKey = dayKeys[dayOfWeek];
    const newSlot: TimeSlot = {
      id: `new-${Date.now()}`,
      dayOfWeek,
      startTime: '09:00',
      endTime: '17:00',
      isAvailable: true,
      serviceProviderId: serviceProvider?.id || ''
    };

    setWorkingHours(prev => ({
      ...prev,
      [dayKey]: [...prev[dayKey], newSlot]
    }));
  };

  const updateTimeSlot = (dayOfWeek: number, slotId: string, field: string, value: string | boolean) => {
    const dayKey = dayKeys[dayOfWeek];

    setWorkingHours(prev => ({
      ...prev,
      [dayKey]: prev[dayKey].map(slot =>
        slot.id === slotId ? { ...slot, [field]: value } : slot
      )
    }));
  };

  const removeTimeSlot = async (dayOfWeek: number, slotId: string) => {
    const dayKey = dayKeys[dayOfWeek];

    // If it's an existing working hours record (not a new one), delete it from backend
    if (!slotId.startsWith('new-')) {
      try {
        const token = localStorage.getItem('token');
        const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/WorkingHours/${slotId}`, {
          method: 'DELETE',
          headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json',
          },
        });

        if (!response.ok) {
          console.error('Failed to delete working hours:', await response.text());
          toast.error('Hiba történt a munkaidő törlése során');
          return;
        }
      } catch (error) {
        console.error('Error deleting working hours:', error);
        toast.error('Hiba történt a munkaidő törlése során');
        return;
      }
    }

    // Remove from local state
    setWorkingHours(prev => ({
      ...prev,
      [dayKey]: prev[dayKey].filter(slot => slot.id !== slotId)
    }));
  };

  const saveSchedule = async () => {
    try {
      if (!serviceProvider) return;

      const token = localStorage.getItem('token');
      let hasErrors = false;

      // Process each day's working hours
      for (const [dayKey, timeSlots] of Object.entries(workingHours)) {
        const dayOfWeek = dayKeys.indexOf(dayKey as keyof typeof dayKeys);

        for (const slot of timeSlots) {
          try {
            // Only create if it's a temporary ID (starts with 'new-')
            if (slot.id.startsWith('new-')) {
              // Create new working hours
              const createData = {
                dayOfWeek: dayOfWeek,
                startTime: parseTimeToTimeSpan(slot.startTime),
                endTime: parseTimeToTimeSpan(slot.endTime),
                isActive: slot.isAvailable
              };

              const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/WorkingHours/provider/${serviceProvider.id}`, {
                method: 'POST',
                headers: {
                  'Authorization': `Bearer ${token}`,
                  'Content-Type': 'application/json',
                },
                body: JSON.stringify(createData)
              });

              if (!response.ok) {
                hasErrors = true;
                const errorText = await response.text();
                console.error(`Failed to create working hours for ${dayKey}:`, {
                  status: response.status,
                  statusText: response.statusText,
                  error: errorText,
                  requestData: createData
                });
                try {
                  const errorJson = JSON.parse(errorText);
                  const errorMsg = errorJson.errors?.[0] || errorJson.message || 'Hiba történt';
                  toast.error(`${dayKey}: ${errorMsg}`);
                } catch {
                  toast.error(`${dayKey}: ${response.status} - ${response.statusText}`);
                }
              } else {
                // Successfully created, update the slot ID with the new one from server
                const result = await response.json();
                if (result.data?.id) {
                  slot.id = result.data.id;
                }
              }
            } else {
              // Update existing working hours
              const updateData = {
                startTime: parseTimeToTimeSpan(slot.startTime),
                endTime: parseTimeToTimeSpan(slot.endTime),
                isActive: slot.isAvailable
              };

              const response = await fetch(`${process.env.NEXT_PUBLIC_API_URL}/WorkingHours/${slot.id}`, {
                method: 'PUT',
                headers: {
                  'Authorization': `Bearer ${token}`,
                  'Content-Type': 'application/json',
                },
                body: JSON.stringify(updateData)
              });

              if (!response.ok) {
                hasErrors = true;
                const errorText = await response.text();
                console.error(`Failed to update working hours for ${dayKey}:`, {
                  status: response.status,
                  statusText: response.statusText,
                  error: errorText
                });
              }
            }
          } catch (error) {
            hasErrors = true;
            console.error(`Error processing working hours for ${dayKey}:`, error);
          }
        }
      }

      if (hasErrors) {
        toast.error('Néhány változtatás mentése sikertelen volt. Ellenőrizze a konzolt a részletekért.');
      } else {
        toast.success('Munkaidő sikeresen mentve!');
        // Refresh the data
        await fetchScheduleData();
      }
    } catch (error) {
      console.error('Failed to save schedule:', error);
      toast.error('Hiba történt a mentés során');
    }
  };

  const getWeekDays = () => {
    const startOfWeek = new Date(currentDate);
    const day = startOfWeek.getDay();
    const diff = startOfWeek.getDate() - day;
    startOfWeek.setDate(diff);

    const days = [];
    for (let i = 0; i < 7; i++) {
      const date = new Date(startOfWeek);
      date.setDate(startOfWeek.getDate() + i);
      days.push(date);
    }
    return days;
  };

  const goToPreviousWeek = () => {
    const newDate = new Date(currentDate);
    newDate.setDate(currentDate.getDate() - 7);
    setCurrentDate(newDate);
  };

  const goToNextWeek = () => {
    const newDate = new Date(currentDate);
    newDate.setDate(currentDate.getDate() + 7);
    setCurrentDate(newDate);
  };

  const goToPreviousMonth = () => {
    const newDate = new Date(currentDate);
    newDate.setMonth(currentDate.getMonth() - 1);
    setCurrentDate(newDate);
  };

  const goToNextMonth = () => {
    const newDate = new Date(currentDate);
    newDate.setMonth(currentDate.getMonth() + 1);
    setCurrentDate(newDate);
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-600"></div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Időpontok és Munkaidő</h1>
          <p className="text-gray-600">Állítsa be az elérhető időpontokat és munkaidőt</p>
        </div>

        <div className="flex items-center space-x-4">
          <div className="flex rounded-md shadow-sm">
            <button
              onClick={() => setViewMode('week')}
              className={`px-4 py-2 text-sm font-medium rounded-l-md border ${
                viewMode === 'week'
                  ? 'bg-blue-600 text-white border-blue-600'
                  : 'bg-white text-gray-700 border-gray-300 hover:bg-gray-50'
              }`}
            >
              Heti nézet
            </button>
            <button
              onClick={() => setViewMode('month')}
              className={`px-4 py-2 text-sm font-medium rounded-r-md border-t border-r border-b ${
                viewMode === 'month'
                  ? 'bg-blue-600 text-white border-blue-600'
                  : 'bg-white text-gray-700 border-gray-300 hover:bg-gray-50'
              }`}
            >
              Havi nézet
            </button>
          </div>

          <button
            onClick={saveSchedule}
            className="inline-flex items-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700"
          >
            Mentés
          </button>
        </div>
      </div>

      {/* Navigation */}
      <div className="flex items-center justify-between bg-white p-4 rounded-lg shadow">
        <button
          onClick={viewMode === 'week' ? goToPreviousWeek : goToPreviousMonth}
          className="p-2 hover:bg-gray-100 rounded-md"
        >
          <ChevronLeftIcon className="h-5 w-5" />
        </button>

        <h2 className="text-lg font-semibold text-gray-900">
          {viewMode === 'week'
            ? `${getWeekDays()[0].toLocaleDateString('hu-HU')} - ${getWeekDays()[6].toLocaleDateString('hu-HU')}`
            : currentDate.toLocaleDateString('hu-HU', { year: 'numeric', month: 'long' })
          }
        </h2>

        <button
          onClick={viewMode === 'week' ? goToNextWeek : goToNextMonth}
          className="p-2 hover:bg-gray-100 rounded-md"
        >
          <ChevronRightIcon className="h-5 w-5" />
        </button>
      </div>

      {/* Weekly View */}
      {viewMode === 'week' && (
        <div className="bg-white rounded-lg shadow overflow-hidden">
          <div className="grid grid-cols-7 gap-0">
            {getWeekDays().map((date, index) => (
              <div key={index} className="border-r border-gray-200 last:border-r-0">
                <div className="bg-gray-50 p-4 text-center border-b border-gray-200">
                  <div className="font-medium text-gray-900">{dayNames[date.getDay()]}</div>
                  <div className="text-sm text-gray-500">{date.getDate()}</div>
                </div>

                <div className="p-4 space-y-2">
                  <div className="flex items-center justify-between mb-2">
                    <span className="text-sm font-medium text-gray-700">Munkaidő</span>
                    <button
                      onClick={() => addTimeSlot(date.getDay())}
                      className="text-blue-600 hover:text-blue-800"
                    >
                      <PlusIcon className="h-4 w-4" />
                    </button>
                  </div>

                  {workingHours[dayKeys[date.getDay()]].map((slot) => (
                    <div key={slot.id} className="bg-gray-50 p-2 rounded space-y-2">
                      <div className="flex items-center space-x-2">
                        <input
                          type="time"
                          value={slot.startTime}
                          onChange={(e) => updateTimeSlot(date.getDay(), slot.id, 'startTime', e.target.value)}
                          className="text-xs border border-gray-300 rounded px-2 py-1"
                        />
                        <span className="text-xs text-gray-500">-</span>
                        <input
                          type="time"
                          value={slot.endTime}
                          onChange={(e) => updateTimeSlot(date.getDay(), slot.id, 'endTime', e.target.value)}
                          className="text-xs border border-gray-300 rounded px-2 py-1"
                        />
                      </div>
                      <div className="flex items-center justify-between">
                        <label className="flex items-center">
                          <input
                            type="checkbox"
                            checked={slot.isAvailable}
                            onChange={(e) => updateTimeSlot(date.getDay(), slot.id, 'isAvailable', e.target.checked)}
                            className="mr-1"
                          />
                          <span className="text-xs text-gray-600">Elérhető</span>
                        </label>
                        <button
                          onClick={() => removeTimeSlot(date.getDay(), slot.id)}
                          className="text-red-600 hover:text-red-800 text-xs"
                        >
                          Törlés
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Monthly View - Calendar Grid */}
      {viewMode === 'month' && <MonthlyCalendarView currentDate={currentDate} workingHours={workingHours} />}
    </div>
  );
}

function MonthlyCalendarView({ currentDate, workingHours }: { currentDate: Date; workingHours: WorkingHours }) {
  const getDaysInMonth = () => {
    const year = currentDate.getFullYear();
    const month = currentDate.getMonth();
    const firstDay = new Date(year, month, 1);
    const lastDay = new Date(year, month + 1, 0);
    const daysInMonth = lastDay.getDate();
    const startingDayOfWeek = firstDay.getDay();

    const days = [];

    // Add empty cells for days before the first day of the month
    for (let i = 0; i < startingDayOfWeek; i++) {
      days.push(null);
    }

    // Add all days of the month
    for (let day = 1; day <= daysInMonth; day++) {
      days.push(new Date(year, month, day));
    }

    return days;
  };

  const dayKeys = ['sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'] as const;
  const dayNames = ['Vas', 'Hét', 'Kedd', 'Szer', 'Csüt', 'Pén', 'Szo'];

  const hasWorkingHours = (date: Date | null) => {
    if (!date) return false;
    const dayKey = dayKeys[date.getDay()];
    return workingHours[dayKey].length > 0;
  };

  const days = getDaysInMonth();

  return (
    <div className="bg-white rounded-lg shadow overflow-hidden">
      <div className="grid grid-cols-7 gap-0">
        {/* Header with day names */}
        {dayNames.map((day, index) => (
          <div key={index} className="bg-gray-50 p-2 text-center border-r border-b border-gray-200 last:border-r-0">
            <span className="text-sm font-medium text-gray-700">{day}</span>
          </div>
        ))}

        {/* Calendar days */}
        {days.map((date, index) => (
          <div
            key={index}
            className={`min-h-[80px] p-2 border-r border-b border-gray-200 last:border-r-0 ${
              !date ? 'bg-gray-50' : ''
            } ${date && hasWorkingHours(date) ? 'bg-green-50' : ''}`}
          >
            {date && (
              <div>
                <div className="text-sm font-medium text-gray-900 mb-1">
                  {date.getDate()}
                </div>
                {hasWorkingHours(date) && (
                  <div className="space-y-1">
                    {workingHours[dayKeys[date.getDay()]].map((slot, slotIndex) => (
                      <div key={slotIndex} className="text-xs text-gray-600 bg-white rounded px-1 py-0.5">
                        {slot.startTime} - {slot.endTime}
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>
        ))}
      </div>
    </div>
  );
}