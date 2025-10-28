using BookingSystem.API.Data;
using BookingSystem.API.Models;
using Microsoft.EntityFrameworkCore;

namespace BookingSystem.API.Services
{
    public class BookingValidationService : IBookingValidationService
    {
        private readonly BookingSystemContext _context;
        private static readonly TimeZoneInfo HungaryTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");

        public BookingValidationService(BookingSystemContext context)
        {
            _context = context;
        }

        public async Task<ValidationResult> ValidateBookingAsync(
            string serviceId,
            DateTime appointmentDate,
            TimeSpan startTime,
            string? excludeBookingId = null)
        {
            // Get service with provider and working hours
            var service = await _context.Services
                .Include(s => s.ServiceProvider)
                    .ThenInclude(sp => sp.WorkingHours)
                .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

            if (service == null)
            {
                return ValidationResult.Failure("Service not found or inactive");
            }

            if (!service.ServiceProvider.IsApproved)
            {
                return ValidationResult.Failure("Service provider is not approved");
            }

            // Convert appointment date to Hungary timezone for validation
            var hungaryDate = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(appointmentDate, DateTimeKind.Utc),
                HungaryTimeZone);

            var dayOfWeek = (int)hungaryDate.DayOfWeek;
            var endTime = startTime.Add(TimeSpan.FromMinutes(service.Duration));

            // Check working hours
            var workingHours = service.ServiceProvider.WorkingHours
                .FirstOrDefault(wh => wh.DayOfWeek == dayOfWeek && wh.IsActive);

            if (workingHours == null)
            {
                // For testing purposes, allow bookings without working hours during business hours (9-17)
                if (startTime < new TimeSpan(9, 0, 0) || endTime > new TimeSpan(17, 0, 0))
                {
                    return ValidationResult.Failure("Booking time must be between 9:00 AM and 5:00 PM for testing");
                }
            }
            else
            {
                if (startTime < workingHours.StartTime || endTime > workingHours.EndTime)
                {
                    return ValidationResult.Failure(
                        $"Booking time ({startTime:hh\\:mm} - {endTime:hh\\:mm}) is outside working hours " +
                        $"({workingHours.StartTime:hh\\:mm} - {workingHours.EndTime:hh\\:mm})");
                }
            }

            // Check for conflicts in guest bookings
            // CRITICAL FIX: Check ALL services for this provider, not just the same service!
            // This ensures time slot conflicts are checked across all service types
            // Ensure date is UTC for PostgreSQL compatibility
            var appointmentDateOnly = DateTime.SpecifyKind(appointmentDate.Date, DateTimeKind.Utc);

            // Check guest bookings for ALL services of this provider
            var guestBookingConflict = await _context.GuestBookings
                .Include(gb => gb.Service)
                .Where(gb => gb.Service.ServiceProviderId == service.ServiceProviderId &&
                            gb.AppointmentDate.Date == appointmentDateOnly &&
                            gb.Status != BookingStatus.Cancelled &&
                            (excludeBookingId == null || gb.Id != excludeBookingId) &&
                            ((gb.StartTime < endTime && gb.EndTime > startTime)))
                .FirstOrDefaultAsync();

            if (guestBookingConflict != null)
            {
                return ValidationResult.Failure(
                    $"Time slot conflicts with existing booking at {guestBookingConflict.StartTime:hh\\:mm} - {guestBookingConflict.EndTime:hh\\:mm}");
            }

            return ValidationResult.Success(endTime);
        }

        // KP-03: Check if a user (ServiceProvider owner or TeamMember) can manage a ServiceProvider's bookings
        public async Task<bool> CanUserManageServiceProviderAsync(string userId, string serviceProviderId)
        {
            // Get the user to check their role and relationships
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);

            if (user == null)
            {
                return false;
            }

            // Admins can manage all ServiceProviders
            if (user.Role == UserRole.Admin)
            {
                return true;
            }

            // Check if user is the ServiceProvider owner
            if (user.Role == UserRole.ServiceProvider)
            {
                var isOwner = await _context.ServiceProviders
                    .AnyAsync(sp => sp.Id == serviceProviderId && sp.UserId == userId);

                return isOwner;
            }

            // Check if user is a TeamMember assigned to this ServiceProvider
            if (user.Role == UserRole.TeamMember)
            {
                // TeamMembers have ServiceProviderId property linking them to their provider
                return user.ServiceProviderId == serviceProviderId;
            }

            return false;
        }
    }
}