using BookingSystem.API.DTOs;

namespace BookingSystem.API.Services
{
    public interface IAnalyticsService
    {
        Task<BookingTrendsDto> GetBookingTrendsAsync(string serviceProviderId, DateTime? startDate, DateTime? endDate);
        Task<CustomerAnalyticsDto> GetCustomerAnalyticsAsync(string serviceProviderId, DateTime? startDate, DateTime? endDate);
    }
}
