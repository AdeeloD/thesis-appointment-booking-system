using BookingSystem.API.Models;

namespace BookingSystem.API.Services
{
    public interface IBookingValidationService
    {
        Task<ValidationResult> ValidateBookingAsync(
            string serviceId,
            DateTime appointmentDate,
            TimeSpan startTime,
            string? excludeBookingId = null);

        // KP-03: Authorization check for TeamMembers and ServiceProviders
        Task<bool> CanUserManageServiceProviderAsync(string userId, string serviceProviderId);
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public TimeSpan? EndTime { get; set; }

        public static ValidationResult Success(TimeSpan endTime) => new()
        {
            IsValid = true,
            EndTime = endTime
        };

        public static ValidationResult Failure(string errorMessage) => new()
        {
            IsValid = false,
            ErrorMessage = errorMessage
        };
    }
}