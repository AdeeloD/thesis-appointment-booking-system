using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AnalyticsController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly ILogger<AnalyticsController> _logger;
        private readonly BookingSystemContext _context;

        public AnalyticsController(IAnalyticsService analyticsService, ILogger<AnalyticsController> logger, BookingSystemContext context)
        {
            _analyticsService = analyticsService;
            _logger = logger;
            _context = context;
        }

        /// <summary>
        /// Get booking trends analytics for a service provider
        /// </summary>
        [HttpGet("booking-trends/{serviceProviderId}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<BookingTrendsDto>> GetBookingTrends(
            string serviceProviderId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Authorization check (unless admin)
                if (userRole != "Admin")
                {
                    // Verify the service provider belongs to the user
                    var isAuthorized = await IsServiceProviderOwner(serviceProviderId, userId);
                    if (!isAuthorized)
                    {
                        return Forbid();
                    }
                }

                var trends = await _analyticsService.GetBookingTrendsAsync(serviceProviderId, startDate, endDate);
                return Ok(new ApiResponseDto<BookingTrendsDto>
                {
                    Success = true,
                    Data = trends,
                    Message = "Booking trends retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting booking trends for provider {ProviderId}", serviceProviderId);
                return StatusCode(500, new ApiResponseDto<BookingTrendsDto>
                {
                    Success = false,
                    Message = "An error occurred while retrieving booking trends"
                });
            }
        }

        /// <summary>
        /// Get customer analytics for a service provider
        /// </summary>
        [HttpGet("customer-analytics/{serviceProviderId}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<CustomerAnalyticsDto>> GetCustomerAnalytics(
            string serviceProviderId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Authorization check (unless admin)
                if (userRole != "Admin")
                {
                    var isAuthorized = await IsServiceProviderOwner(serviceProviderId, userId);
                    if (!isAuthorized)
                    {
                        return Forbid();
                    }
                }

                var analytics = await _analyticsService.GetCustomerAnalyticsAsync(serviceProviderId, startDate, endDate);
                return Ok(new ApiResponseDto<CustomerAnalyticsDto>
                {
                    Success = true,
                    Data = analytics,
                    Message = "Customer analytics retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting customer analytics for provider {ProviderId}", serviceProviderId);
                return StatusCode(500, new ApiResponseDto<CustomerAnalyticsDto>
                {
                    Success = false,
                    Message = "An error occurred while retrieving customer analytics"
                });
            }
        }

        private async Task<bool> IsServiceProviderOwner(string serviceProviderId, string? userId)
        {
            if (string.IsNullOrEmpty(userId))
                return false;

            // Check if the service provider belongs to the current user
            return await _context.ServiceProviders.AnyAsync(sp => sp.Id == serviceProviderId && sp.UserId == userId);
        }
    }
}
