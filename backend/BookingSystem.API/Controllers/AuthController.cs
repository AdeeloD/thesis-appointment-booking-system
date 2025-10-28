using BookingSystem.API.DTOs;
using BookingSystem.API.Services;
using BookingSystem.API.Data;
using BookingSystem.API.Models;
using BookingSystem.API.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [ValidateApiAntiForgeryToken]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly UserManager<User> _userManager;
        private readonly BookingSystemContext _context;
        private readonly IAntiforgery _antiforgery;

        public AuthController(IAuthService authService, UserManager<User> userManager, BookingSystemContext context, IAntiforgery antiforgery)
        {
            _authService = authService;
            _userManager = userManager;
            _context = context;
            _antiforgery = antiforgery;
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login([FromBody] LoginRequestDto loginRequest)
        {
            try
            {
                // KR-07: Extract IP address and User Agent for GDPR logging
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
                var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();

                var response = await _authService.LoginAsync(loginRequest, ipAddress, userAgent);
                return Ok(ApiResponseDto<AuthResponseDto>.SuccessResponse(response, "Login successful"));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponseDto<AuthResponseDto>.ErrorResponse(ex.Message, "Login failed"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(ex.Message, "Login failed"));
            }
        }

        [HttpGet("csrf-token")]
        [IgnoreAntiforgeryToken]
        public IActionResult GetCsrfToken()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new { token = tokens.RequestToken });
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Register([FromBody] RegisterRequestDto registerRequest)
        {
            try
            {
                // KR-07: Extract IP address and User Agent for GDPR logging
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
                var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();

                var response = await _authService.RegisterAsync(registerRequest, ipAddress, userAgent);
                return Ok(ApiResponseDto<AuthResponseDto>.SuccessResponse(response, "Registration successful"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(ex.Message, "Registration failed"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(ex.Message, "Registration failed"));
            }
        }

        [HttpGet("me")]
        [Authorize]
        [IgnoreAntiforgeryToken]
        public async Task<ActionResult<ApiResponseDto<UserDto>>> GetCurrentUser()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<UserDto>.ErrorResponse("User not authenticated"));
                }

                var user = await _authService.GetCurrentUserAsync(userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<UserDto>.ErrorResponse("User not found"));
                }

                // KP-01: Use helper method to map user to DTO
                var userDto = await MapUserToDtoAsync(user);
                return Ok(ApiResponseDto<UserDto>.SuccessResponse(userDto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<UserDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("logout")]
        [Authorize]
        public ActionResult<ApiResponseDto<object>> Logout()
        {
            return Ok(ApiResponseDto<object>.SuccessResponse(new { }, "Logout successful"));
        }

        [HttpPost("refresh")]
        [Authorize]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> RefreshToken()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<AuthResponseDto>.ErrorResponse("User not authenticated"));
                }

                var user = await _authService.GetCurrentUserAsync(userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<AuthResponseDto>.ErrorResponse("User not found"));
                }

                // KP-01: Use helper method to map user to DTO
                var token = await _authService.GenerateJwtTokenAsync(user);
                var userDto = await MapUserToDtoAsync(user);

                var response = new AuthResponseDto
                {
                    Token = token,
                    User = userDto,
                    ExpiresAt = DateTime.UtcNow.AddHours(24)
                };

                return Ok(ApiResponseDto<AuthResponseDto>.SuccessResponse(response, "Token refreshed successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<AuthResponseDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("delete-account")]
        [Authorize]
        public async Task<ActionResult<ApiResponseDto<string>>> DeleteMyAccount()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<string>.ErrorResponse("User not authenticated"));
                }

                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("User not found"));
                }

                // Check if user has a service provider profile and delete it first along with related data
                var serviceProvider = await _context.ServiceProviders
                    .Include(sp => sp.Services)
                    .Include(sp => sp.WorkingHours)
                    .FirstOrDefaultAsync(sp => sp.UserId == userId);

                if (serviceProvider != null)
                {
                    // Delete all related guest bookings for this service provider's services
                    foreach (var service in serviceProvider.Services)
                    {
                        var guestBookings = await _context.GuestBookings
                            .Where(gb => gb.ServiceId == service.Id)
                            .ToListAsync();
                        _context.GuestBookings.RemoveRange(guestBookings);
                    }

                    // Delete working hours
                    _context.WorkingHours.RemoveRange(serviceProvider.WorkingHours);

                    // Delete services
                    _context.Services.RemoveRange(serviceProvider.Services);

                    // Delete service provider profile
                    _context.ServiceProviders.Remove(serviceProvider);
                }

                // Delete the user account
                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    await _context.SaveChangesAsync();
                    return Ok(ApiResponseDto<string>.SuccessResponse("Account deleted successfully"));
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to delete account: {errors}"));
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse($"Error deleting account: {ex.Message}"));
            }
        }

        // KP-01: Helper methods to reduce code duplication
        private async Task<UserDto> MapUserToDtoAsync(User user)
        {
            Models.ServiceProvider? teamMemberProvider = null;

            if (user.Role == Models.UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
            {
                teamMemberProvider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Include(sp => sp.Services)
                    .Include(sp => sp.WorkingHours)
                    .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
            }

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role,
                IsActive = user.IsActive,
                IsApproved = user.Role == Models.UserRole.ServiceProvider
                    ? user.ServiceProvider?.IsApproved
                    : null,
                ServiceProvider = MapServiceProviderDto(user, teamMemberProvider),
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };
        }

        private ServiceProviderDto? MapServiceProviderDto(User user, Models.ServiceProvider? teamMemberProvider)
        {
            if (user.Role == Models.UserRole.ServiceProvider && user.ServiceProvider != null)
            {
                return new ServiceProviderDto
                {
                    Id = user.ServiceProvider.Id,
                    UserId = user.ServiceProvider.UserId,
                    BusinessName = user.ServiceProvider.BusinessName,
                    Description = user.ServiceProvider.Description,
                    City = user.ServiceProvider.City,
                    Address = user.ServiceProvider.Address,
                    Phone = user.ServiceProvider.Phone,
                    Website = user.ServiceProvider.Website,
                    Category = user.ServiceProvider.Category,
                    TaxNumber = user.ServiceProvider.TaxNumber,
                    LegalForm = user.ServiceProvider.LegalForm,
                    IsApproved = user.ServiceProvider.IsApproved,
                    CreatedAt = user.ServiceProvider.CreatedAt,
                    UpdatedAt = user.ServiceProvider.UpdatedAt,
                    UserEmail = user.Email ?? string.Empty,
                    UserFirstName = user.FirstName,
                    UserLastName = user.LastName
                };
            }

            if (user.Role == Models.UserRole.TeamMember && teamMemberProvider != null)
            {
                return new ServiceProviderDto
                {
                    Id = teamMemberProvider.Id,
                    UserId = teamMemberProvider.UserId,
                    BusinessName = teamMemberProvider.BusinessName,
                    Description = teamMemberProvider.Description,
                    City = teamMemberProvider.City,
                    Address = teamMemberProvider.Address,
                    Phone = teamMemberProvider.Phone,
                    Website = teamMemberProvider.Website,
                    Category = teamMemberProvider.Category,
                    TaxNumber = teamMemberProvider.TaxNumber,
                    LegalForm = teamMemberProvider.LegalForm,
                    IsApproved = teamMemberProvider.IsApproved,
                    CreatedAt = teamMemberProvider.CreatedAt,
                    UpdatedAt = teamMemberProvider.UpdatedAt,
                    UserEmail = user.Email ?? string.Empty,
                    UserFirstName = user.FirstName,
                    UserLastName = user.LastName
                };
            }

            return null;
        }
    }
}