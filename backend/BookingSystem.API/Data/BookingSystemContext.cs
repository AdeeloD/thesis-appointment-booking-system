using BookingSystem.API.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookingSystem.API.Data
{
    public class BookingSystemContext : IdentityDbContext<User>
    {
        public BookingSystemContext(DbContextOptions<BookingSystemContext> options) : base(options)
        {
        }

        public DbSet<Models.ServiceProvider> ServiceProviders { get; set; }
        public DbSet<Service> Services { get; set; }
        public DbSet<WorkingHours> WorkingHours { get; set; }
        public DbSet<GuestBooking> GuestBookings { get; set; }
        public DbSet<DataProcessingLog> DataProcessingLogs { get; set; }
        public DbSet<DataExportRequest> DataExportRequests { get; set; }
        public DbSet<ConsentRecord> ConsentRecords { get; set; }
        public DbSet<ServicePriceHistory> ServicePriceHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<User>(entity =>
            {
                entity.Property(e => e.Role).HasConversion<string>();
                entity.HasIndex(e => e.Email).IsUnique();
                entity.HasIndex(e => e.ServiceProviderId);
                entity.HasIndex(e => e.InvitationToken).IsUnique();
                entity.HasIndex(e => e.IsDeleted);
                entity.HasIndex(e => new { e.IsDeleted, e.IsActive });

                // User → ServiceProvider: Many:1 relationship (több User, egy ServiceProvider)
                entity.HasOne(u => u.ServiceProvider)
                    .WithMany(sp => sp.TeamMembers)
                    .HasForeignKey(u => u.ServiceProviderId)
                    .OnDelete(DeleteBehavior.SetNull);

                // User → GuestBooking: Assigned guest bookings (1:N)
                entity.HasMany(u => u.AssignedGuestBookings)
                    .WithOne(gb => gb.AssignedToUser)
                    .HasForeignKey(gb => gb.AssignedToUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<Models.ServiceProvider>(entity =>
            {
                entity.HasIndex(sp => sp.BusinessName);
                entity.HasIndex(sp => sp.City);
                entity.HasIndex(sp => sp.IsApproved);
                entity.HasIndex(sp => sp.TaxNumber).IsUnique();
                entity.HasIndex(sp => sp.IsDeleted);
                entity.HasIndex(sp => new { sp.IsDeleted, sp.IsApproved });
                entity.HasIndex(sp => new { sp.BusinessName, sp.City });

                // ServiceProvider → User (Owner): 1:1 relationship
                entity.HasOne(sp => sp.Owner)
                    .WithOne()
                    .HasForeignKey<Models.ServiceProvider>(sp => sp.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // ServiceProvider → User (TeamMembers): 1:N relationship (configured in User entity)

                entity.HasMany(sp => sp.Services)
                    .WithOne(s => s.ServiceProvider)
                    .HasForeignKey(s => s.ServiceProviderId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(sp => sp.WorkingHours)
                    .WithOne(wh => wh.ServiceProvider)
                    .HasForeignKey(wh => wh.ServiceProviderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });


            builder.Entity<Service>(entity =>
            {
                entity.HasIndex(s => s.Name);
                entity.HasIndex(s => s.Category);
                entity.HasIndex(s => s.IsActive);
                entity.HasIndex(s => s.IsDeleted);
                entity.HasIndex(s => new { s.IsDeleted, s.IsActive });
                entity.HasIndex(s => new { s.ServiceProviderId, s.IsActive, s.IsDeleted });

                // Price history relationship
                entity.HasMany(s => s.PriceHistory)
                    .WithOne(ph => ph.Service)
                    .HasForeignKey(ph => ph.ServiceId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Database constraint for price precision
                entity.ToTable(t => t.HasCheckConstraint("CK_Service_PricePositive",
                    "\"Price\" > 0"));
            });

            builder.Entity<WorkingHours>(entity =>
            {
                // Removed unique constraint to allow multiple working hour intervals per day
                entity.HasIndex(wh => new { wh.ServiceProviderId, wh.DayOfWeek });
                entity.HasIndex(wh => new { wh.ServiceProviderId, wh.IsActive });

                // Check constraint: EndTime must be after StartTime
                entity.ToTable(t => t.HasCheckConstraint("CK_WorkingHours_EndTimeAfterStartTime",
                    "\"EndTime\" > \"StartTime\""));
            });

            builder.Entity<GuestBooking>(entity =>
            {
                entity.Property(e => e.Status).HasConversion<string>();

                entity.HasIndex(gb => gb.AppointmentDate);
                entity.HasIndex(gb => gb.Status);
                entity.HasIndex(gb => gb.CustomerEmail);
                entity.HasIndex(gb => gb.AssignedToUserId);
                entity.HasIndex(gb => gb.IsDeleted);
                entity.HasIndex(gb => new { gb.ServiceId, gb.AppointmentDate, gb.StartTime });
                entity.HasIndex(gb => new { gb.ServiceId, gb.Status, gb.AppointmentDate });
                entity.HasIndex(gb => new { gb.IsDeleted, gb.Status, gb.AppointmentDate });

                entity.HasOne(gb => gb.Service)
                    .WithMany()
                    .HasForeignKey(gb => gb.ServiceId)
                    .OnDelete(DeleteBehavior.Restrict);

                // GuestBooking → User: Assigned to relationship (configured in User entity)

                entity.ToTable(t => t.HasCheckConstraint("CK_GuestBooking_EndTimeAfterStartTime",
                    "\"EndTime\" > \"StartTime\""));

                entity.ToTable(t => t.HasCheckConstraint("CK_GuestBooking_AppointmentDateInFuture",
                    "\"AppointmentDate\" >= CURRENT_DATE"));

                entity.ToTable(t => t.HasCheckConstraint("CK_GuestBooking_BookedPricePositive",
                    "\"BookedPrice\" > 0"));
            });

            builder.Entity<ServicePriceHistory>(entity =>
            {
                entity.HasIndex(ph => ph.ServiceId);
                entity.HasIndex(ph => ph.EffectiveFrom);
                entity.HasIndex(ph => new { ph.ServiceId, ph.EffectiveFrom });

                // Database constraint for price precision
                entity.ToTable(t => t.HasCheckConstraint("CK_ServicePriceHistory_PricePositive",
                    "\"Price\" > 0"));
            });

            builder.Entity<DataProcessingLog>(entity =>
            {
                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasIndex(d => d.UserId);
                entity.HasIndex(d => d.Timestamp);
                entity.HasIndex(d => new { d.UserId, d.Action });
                entity.HasIndex(d => new { d.Timestamp, d.Action });
            });

            builder.Entity<DataExportRequest>(entity =>
            {
                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasIndex(d => d.UserId);
                entity.HasIndex(d => d.Status);
                entity.HasIndex(d => d.ExpiresAt);
                entity.HasIndex(d => new { d.Status, d.ExpiresAt });
            });

            builder.Entity<ConsentRecord>(entity =>
            {
                entity.HasOne(c => c.User)
                    .WithMany()
                    .HasForeignKey(c => c.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(c => c.UserId);
                entity.HasIndex(c => new { c.UserId, c.ConsentType });
                entity.HasIndex(c => c.ConsentedAt);
            });
        }

        public override int SaveChanges()
        {
            UpdateTimestamps();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTimestamps();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void UpdateTimestamps()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                if (entry.Entity is User user)
                {
                    if (entry.State == EntityState.Added)
                        user.CreatedAt = DateTime.UtcNow;
                    user.UpdatedAt = DateTime.UtcNow;
                }
                else if (entry.Entity is Models.ServiceProvider serviceProvider)
                {
                    if (entry.State == EntityState.Added)
                        serviceProvider.CreatedAt = DateTime.UtcNow;
                    serviceProvider.UpdatedAt = DateTime.UtcNow;
                }
                else if (entry.Entity is Service service)
                {
                    if (entry.State == EntityState.Added)
                        service.CreatedAt = DateTime.UtcNow;
                    service.UpdatedAt = DateTime.UtcNow;
                }
                else if (entry.Entity is GuestBooking guestBooking)
                {
                    if (entry.State == EntityState.Added)
                        guestBooking.CreatedAt = DateTime.UtcNow;
                    guestBooking.UpdatedAt = DateTime.UtcNow;
                }
            }
        }
    }
}