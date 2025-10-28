using BookingSystem.API.Models;

namespace BookingSystem.API.DTOs
{
    public class BookingTrendsDto
    {
        public string ServiceProviderId { get; set; } = string.Empty;
        public List<DailyBookingTrendDto> DailyTrends { get; set; } = new();
        public List<WeeklyBookingTrendDto> WeeklyTrends { get; set; } = new();
        public List<MonthlyBookingTrendDto> MonthlyTrends { get; set; } = new();
        public List<ServicePopularityDto> ServicePopularity { get; set; } = new();
        public PeakHoursDto PeakHours { get; set; } = new();
    }

    public class DailyBookingTrendDto
    {
        public DateTime Date { get; set; }
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class WeeklyBookingTrendDto
    {
        public int Year { get; set; }
        public int Week { get; set; }
        public DateTime WeekStartDate { get; set; }
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageBookingsPerDay { get; set; }
    }

    public class MonthlyBookingTrendDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal GrowthPercentage { get; set; }
    }

    public class ServicePopularityDto
    {
        public string ServiceId { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public int CancellationCount { get; set; }
        public double CancellationRate { get; set; }
    }

    public class PeakHoursDto
    {
        public List<HourlyBookingDto> HourlyDistribution { get; set; } = new();
        public List<string> BusiestHours { get; set; } = new();
        public List<string> QuietestHours { get; set; } = new();
    }

    public class HourlyBookingDto
    {
        public int Hour { get; set; }
        public int BookingCount { get; set; }
    }

    public class CustomerAnalyticsDto
    {
        public string ServiceProviderId { get; set; } = string.Empty;
        public int TotalCustomers { get; set; }
        public int NewCustomersThisMonth { get; set; }
        public int ReturningCustomers { get; set; }
        public decimal CustomerRetentionRate { get; set; }
        public List<TopCustomerDto> TopCustomers { get; set; } = new();
        public List<CustomerSegmentDto> CustomerSegments { get; set; } = new();
        public CustomerBehaviorDto CustomerBehavior { get; set; } = new();
    }

    public class TopCustomerDto
    {
        public string CustomerId { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime LastBookingDate { get; set; }
        public DateTime FirstBookingDate { get; set; }
        public List<string> FavoriteServices { get; set; } = new();
    }

    public class CustomerSegmentDto
    {
        public string SegmentName { get; set; } = string.Empty;
        public int CustomerCount { get; set; }
        public decimal AverageSpending { get; set; }
        public double Percentage { get; set; }
    }

    public class CustomerBehaviorDto
    {
        public double AverageBookingsPerCustomer { get; set; }
        public double AverageTimeBetweenBookings { get; set; } // in days
        public Dictionary<string, int> PreferredDays { get; set; } = new();
        public Dictionary<string, int> PreferredTimeSlots { get; set; } = new();
        public double CancellationRate { get; set; }
    }

    public class AnalyticsFiltersDto
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? ServiceId { get; set; }
        public BookingStatus? Status { get; set; }
    }
}
