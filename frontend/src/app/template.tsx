'use client';

import { useEffect } from 'react';
import { useAuthStore } from '@/store/auth';

export default function Template({ children }: { children: React.ReactNode }) {
  const initialize = useAuthStore((state) => state.initialize);

  useEffect(() => {
    initialize();
  }, [initialize]);

  return (
    <div className="template-wrapper">
      <div className="page-transition">
        {children}
      </div>
    </div>
  );
}