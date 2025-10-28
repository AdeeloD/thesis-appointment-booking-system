using AutoMapper;
using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.API.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ServicesController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<ServicesController> _logger;

        public ServicesController(BookingSystemContext context, IMapper mapper, ILogger<ServicesController> logger)
        {
            _context = context;
            _mapper = mapper;
            _logger = logger;
        }

        [HttpGet("categories")]
        [AllowAnonymous]
        public ActionResult<ApiResponseDto<Dictionary<string, string>>> GetCategories()
        {
            return Ok(ApiResponseDto<Dictionary<string, string>>.SuccessResponse(ServiceCategories.CategoryNames));
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponseDto<List<ServiceDto>>>> GetServices(
            [FromQuery] string? category = null,
            [FromQuery] string? providerId = null,
            [FromQuery] bool activeOnly = true)
        {
            try
            {
                var query = _context.Services
                    .Include(s => s.ServiceProvider)
                        .ThenInclude(sp => sp.Owner)
                    .Where(s => s.ServiceProvider.IsApproved) // Only show services from approved providers
                    .AsQueryable();

                if (activeOnly)
                {
                    query = query.Where(s => s.IsActive);
                }

                if (!string.IsNullOrEmpty(category))
                {
                    query = query.Where(s => s.Category.ToLower().Contains(category.ToLower()));
                }

                if (!string.IsNullOrEmpty(providerId))
                {
                    query = query.Where(s => s.ServiceProviderId == providerId);
                }

                var services = await query
                    .OrderBy(s => s.Name)
                    .ToListAsync();

                var serviceDtos = _mapper.Map<List<ServiceDto>>(services);
                return Ok(ApiResponseDto<List<ServiceDto>>.SuccessResponse(serviceDtos));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<ServiceDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponseDto<ServiceDto>>> GetService(string id)
        {
            try
            {
                var service = await _context.Services
                    .Include(s => s.ServiceProvider)
                        .ThenInclude(sp => sp.Owner)
                    .FirstOrDefaultAsync(s => s.Id == id && s.ServiceProvider.IsApproved);

                if (service == null)
                {
                    return NotFound(ApiResponseDto<ServiceDto>.ErrorResponse("Service not found"));
                }

                var serviceDto = _mapper.Map<ServiceDto>(service);
                return Ok(ApiResponseDto<ServiceDto>.SuccessResponse(serviceDto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceDto>>> CreateService(CreateServiceDto createDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();

                _logger.LogInformation($"CreateService called by userId: {userId}, roles: {string.Join(",", userRoles)}");

                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("User not authenticated");
                    return Unauthorized(ApiResponseDto<ServiceDto>.ErrorResponse("User not authenticated"));
                }

                // TeamMembers cannot create services
                if (userRoles.Contains("TeamMember"))
                {
                    return StatusCode(403, ApiResponseDto<ServiceDto>.ErrorResponse(
                        "Team members do not have permission to create services"));
                }

                // Get the user's service provider profile
                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.UserId == userId);

                _logger.LogInformation($"ServiceProvider found: {serviceProvider?.Id}, IsApproved: {serviceProvider?.IsApproved}");

                if (serviceProvider == null)
                {
                    _logger.LogWarning($"Service provider profile not found for userId: {userId}");
                    return BadRequest(ApiResponseDto<ServiceDto>.ErrorResponse(
                        "Service provider profile not found"));
                }

                if (!serviceProvider.IsApproved)
                {
                    _logger.LogWarning($"Service provider not approved for userId: {userId}");
                    return BadRequest(ApiResponseDto<ServiceDto>.ErrorResponse(
                        "Service provider profile not approved"));
                }

                var service = new Service
                {
                    ServiceProviderId = serviceProvider.Id,
                    Name = createDto.Name,
                    Description = createDto.Description,
                    Duration = createDto.Duration,
                    Price = createDto.Price,
                    Category = createDto.Category,
                    IsActive = true
                };

                _context.Services.Add(service);
                await _context.SaveChangesAsync();

                // KR-01: Record initial price in price history
                var priceHistory = new ServicePriceHistory
                {
                    ServiceId = service.Id,
                    Price = service.Price,
                    EffectiveFrom = DateTime.UtcNow,
                    ChangedByUserId = userId,
                    ChangeReason = "Initial price at service creation"
                };
                _context.ServicePriceHistories.Add(priceHistory);
                await _context.SaveChangesAsync();

                // Load the service without the circular reference
                var createdService = await _context.Services
                    .FirstOrDefaultAsync(s => s.Id == service.Id);

                var serviceDto = _mapper.Map<ServiceDto>(createdService);
                return CreatedAtAction(nameof(GetService), new { id = service.Id },
                    ApiResponseDto<ServiceDto>.SuccessResponse(serviceDto, "Service created successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceDto>>> UpdateService(string id, UpdateServiceDto updateDto)
        {
            try
            {
                var service = await _context.Services
                    .Include(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (service == null)
                {
                    return NotFound(ApiResponseDto<ServiceDto>.ErrorResponse("Service not found"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // TeamMembers cannot modify services
                if (userRole == "TeamMember")
                {
                    return StatusCode(403, ApiResponseDto<ServiceDto>.ErrorResponse(
                        "Team members do not have permission to modify services"));
                }

                // Check authorization
                if (userRole != "Admin" && service.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                // Track price changes for history
                bool priceChanged = false;
                decimal? newPrice = null;

                // Update fields
                if (!string.IsNullOrEmpty(updateDto.Name))
                    service.Name = updateDto.Name;
                if (!string.IsNullOrEmpty(updateDto.Description))
                    service.Description = updateDto.Description;
                if (updateDto.Duration.HasValue)
                    service.Duration = updateDto.Duration.Value;
                if (updateDto.Price.HasValue && updateDto.Price.Value != service.Price)
                {
                    priceChanged = true;
                    newPrice = updateDto.Price.Value;
                    service.Price = updateDto.Price.Value;
                }
                if (updateDto.IsActive.HasValue)
                    service.IsActive = updateDto.IsActive.Value;
                if (!string.IsNullOrEmpty(updateDto.Category))
                    service.Category = updateDto.Category;

                await _context.SaveChangesAsync();

                // KR-01: Record price change in history
                if (priceChanged && newPrice.HasValue)
                {
                    var priceHistory = new ServicePriceHistory
                    {
                        ServiceId = service.Id,
                        Price = newPrice.Value,
                        EffectiveFrom = DateTime.UtcNow,
                        ChangedByUserId = userId,
                        ChangeReason = "Price updated by service provider"
                    };
                    _context.ServicePriceHistories.Add(priceHistory);
                    await _context.SaveChangesAsync();
                }

                var serviceDto = _mapper.Map<ServiceDto>(service);
                return Ok(ApiResponseDto<ServiceDto>.SuccessResponse(serviceDto, "Service updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<object>>> DeleteService(string id)
        {
            try
            {
                var service = await _context.Services
                    .Include(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (service == null)
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse("Service not found"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check authorization
                if (userRole != "Admin" && service.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                _context.Services.Remove(service);
                await _context.SaveChangesAsync();

                return Ok(ApiResponseDto<object>.SuccessResponse(new { }, "Service deleted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("{id}/available-slots")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponseDto<AvailableSlotsDto>>> GetAvailableSlots(
            string id, [FromQuery] DateTime date)
        {
            try
            {
                var service = await _context.Services
                    .Include(s => s.ServiceProvider)
                        .ThenInclude(sp => sp.WorkingHours)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (service == null)
                {
                    return NotFound(ApiResponseDto<AvailableSlotsDto>.ErrorResponse("Service not found"));
                }

                // Get working hours for the day
                var dayOfWeek = (int)date.DayOfWeek;
                var workingHours = service.ServiceProvider.WorkingHours
                    .FirstOrDefault(wh => wh.DayOfWeek == dayOfWeek && wh.IsActive);

                if (workingHours == null)
                {
                    return Ok(ApiResponseDto<AvailableSlotsDto>.SuccessResponse(
                        new AvailableSlotsDto { Date = date.ToString("yyyy-MM-dd"), Slots = new List<TimeSlotDto>() }));
                }

                // Get existing guest bookings for the day
                var allBookings = await _context.GuestBookings
                    .Where(gb => gb.ServiceId == id &&
                                gb.AppointmentDate.Date == date.Date &&
                                gb.Status != BookingStatus.Cancelled)
                    .Select(gb => new { gb.StartTime, gb.EndTime })
                    .ToListAsync();

                // Generate time slots
                var slots = new List<TimeSlotDto>();
                var currentTime = workingHours.StartTime;
                var serviceDuration = TimeSpan.FromMinutes(service.Duration);

                while (currentTime.Add(serviceDuration) <= workingHours.EndTime)
                {
                    var endTime = currentTime.Add(serviceDuration);
                    
                    var isAvailable = !allBookings.Any(b =>
                        (b.StartTime < endTime && b.EndTime > currentTime));

                    slots.Add(new TimeSlotDto
                    {
                        StartTime = currentTime.ToString(@"hh\:mm"),
                        EndTime = endTime.ToString(@"hh\:mm"),
                        IsAvailable = isAvailable
                    });

                    currentTime = currentTime.Add(TimeSpan.FromMinutes(30)); // 30-minute intervals
                }

                var availableSlots = new AvailableSlotsDto
                {
                    Date = date.ToString("yyyy-MM-dd"),
                    Slots = slots
                };

                return Ok(ApiResponseDto<AvailableSlotsDto>.SuccessResponse(availableSlots));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<AvailableSlotsDto>.ErrorResponse(ex.Message));
            }
        }
    }
}