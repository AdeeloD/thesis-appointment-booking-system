import AdminSidebar from '@/components/admin/AdminSidebar';
import RoleProtection from '@/components/auth/RoleProtection';
import { UserRole } from '@/lib/types';

export default function AdminLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <RoleProtection allowedRoles={[UserRole.Admin]}>
      <div className="min-h-screen bg-gray-100">
        <AdminSidebar />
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