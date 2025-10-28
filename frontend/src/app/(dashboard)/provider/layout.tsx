import ProviderSidebar from '@/components/provider/ProviderSidebar';
import RoleProtection from '@/components/auth/RoleProtection';
import { UserRole } from '@/lib/types';

export default function ProviderLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <RoleProtection allowedRoles={[UserRole.ServiceProvider, UserRole.TeamMember]}>
      <div className="min-h-screen bg-gray-100">
        <ProviderSidebar />
        <div className="lg:pl-72">
          <main className="py-10">
            <div className="px-4 sm:px-6 lg:px-8">
              {children}
            </div>
          </main>
        </div>
      </div>
    </RoleProtection>
  );
}