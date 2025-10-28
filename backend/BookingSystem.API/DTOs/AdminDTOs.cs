namespace BookingSystem.API.DTOs
{
    public class AdminStatsDto
    {
        public int TotalUsers { get; set; }
        public int TotalProviders { get; set; }
        public int TotalBookings { get; set; }
        public int PendingApprovals { get; set; }
        public int TotalServices { get; set; }
        public int BookingsThisMonth { get; set; }
        public int BookingsLastMonth { get; set; }
        public int NewUsersThisMonth { get; set; }
        public int NewProvidersThisMonth { get; set; }
    }

    public class CreateAdminRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }

    public class SendEmailRequestDto
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}