'use client';

import { CheckIcon } from '@heroicons/react/24/solid';
import { UserIcon, CogIcon, CalendarIcon, CheckCircleIcon } from '@heroicons/react/24/outline';

type BookingStep = 'provider' | 'service' | 'datetime' | 'confirmation';

interface BookingStepsProps {
  currentStep: BookingStep;
}

const steps = [
  {
    id: 'provider',
    name: 'Szolgáltató',
    description: 'Válasszon szolgáltatót',
    icon: UserIcon,
  },
  {
    id: 'service',
    name: 'Szolgáltatás',
    description: 'Válasszon szolgáltatást',
    icon: CogIcon,
  },
  {
    id: 'datetime',
    name: 'Időpont',
    description: 'Válasszon dátumot és időt',
    icon: CalendarIcon,
  },
  {
    id: 'confirmation',
    name: 'Megerősítés',
    description: 'Ellenőrizze a részleteket',
    icon: CheckCircleIcon,
  },
];

export default function BookingSteps({ currentStep }: BookingStepsProps) {
  const currentStepIndex = steps.findIndex(step => step.id === currentStep);

  return (
    <nav aria-label="Progress">
      <ol className="flex items-center">
        {steps.map((step, stepIdx) => {
          const isCompleted = stepIdx < currentStepIndex;
          const isCurrent = step.id === currentStep;

          return (
            <li key={step.name} className={`${stepIdx !== steps.length - 1 ? 'pr-8 sm:pr-20' : ''} relative`}>
              {/* Step Connector */}
              {stepIdx !== steps.length - 1 && (
                <div className="absolute inset-0 flex items-center" aria-hidden="true">
                  <div className={`h-0.5 w-full ${
                    isCompleted ? 'bg-red-600' : 'bg-gray-200'
                  }`} />
                </div>
              )}
              
              {/* Step Content */}
              <div className="relative flex items-center justify-center">
                <div className={`h-8 w-8 rounded-full flex items-center justify-center ${
                  isCompleted
                    ? 'bg-red-600 text-white'
                    : isCurrent
                    ? 'border-2 border-red-600 bg-white text-red-600'
                    : 'border-2 border-gray-300 bg-white text-gray-400'
                }`}>
                  {isCompleted ? (
                    <CheckIcon className="h-5 w-5" aria-hidden="true" />
                  ) : (
                    <step.icon className="h-5 w-5" aria-hidden="true" />
                  )}
                </div>
              </div>
              
              {/* Step Label */}
              <div className="absolute top-10 left-1/2 transform -translate-x-1/2 w-20 text-center">
                <p className={`text-xs font-medium ${
                  isCurrent ? 'text-red-600' : isCompleted ? 'text-gray-900' : 'text-gray-500'
                }`}>
                  {step.name}
                </p>
              </div>
            </li>
          );
        })}
      </ol>
    </nav>
  );
}