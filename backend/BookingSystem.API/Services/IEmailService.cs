namespace BookingSystem.API.Services
{
    public interface IEmailService
    {
        Task SendBookingConfirmationAsync(string customerEmail, string customerName, BookingEmailData booking);
        Task SendBookingCancellationAsync(string customerEmail, string customerName, BookingEmailData booking, string reason);
        Task SendBookingRejectionAsync(string customerEmail, string customerName, BookingEmailData booking, string reason);
        Task SendBookingStatusUpdateAsync(string customerEmail, string customerName, BookingEmailData booking, string newStatus);
        Task SendServiceProviderNotificationAsync(string providerEmail, string providerName, BookingEmailData booking, string action);
        Task SendServiceProviderApprovalAsync(string providerEmail, string providerName, string businessName, bool isApproved);
        Task SendWelcomeEmailAsync(string email, string firstName, string role);
        Task SendTeamMemberInvitationAsync(string email, string firstName, string businessName, string invitationToken);
        Task SendTeamMemberApprovalRequestAsync(string firstName, string lastName, string businessName);
        Task SendTeamMemberApprovedAsync(string email, string firstName, string businessName);
        Task SendTeamMemberRejectedAsync(string email, string firstName, string businessName);
        Task SendCustomEmailAsync(string email, string subject, string message);
        Task SendAdminNewProviderNotificationAsync(string providerEmail, string providerName, string businessName);
    }

    public class BookingEmailData
    {
        public string BookingId { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string ServiceProviderName { get; set; } = string.Empty;
        public string ServiceProviderAddress { get; set; } = string.Empty;
        public string ServiceProviderPhone { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Duration { get; set; }
        public string? Notes { get; set; }
    }
}