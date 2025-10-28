using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/guest/[controller]")]
    public class GuestBookingController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly IEmailService _emailService;
        private readonly ICalendarService _calendarService;
        private readonly IBookingValidationService _bookingValidationService;
        private readonly ILogger<GuestBookingController> _logger;

        public GuestBookingController(BookingSystemContext context, IEmailService emailService, ICalendarService calendarService, IBookingValidationService bookingValidationService, ILogger<GuestBookingController> logger)
        {
            _context = context;
            _emailService = emailService;
            _calendarService = calendarService;
            _bookingValidationService = bookingValidationService;
            _logger = logger;
        }

        [HttpGet("services")]
        public async Task<ActionResult<ApiResponseDto<List<ServiceDto>>>> GetAvailableServices()
        {
            try
            {
                var services = await _context.Services
                    .Where(s => s.IsActive)
                    .Include(s => s.ServiceProvider)
                        .ThenInclude(sp => sp.Owner)
                    .Where(s => s.ServiceProvider.IsApproved)
                    .Select(s => new ServiceDto
                    {
                        Id = s.Id,
                        ServiceProviderId = s.ServiceProviderId,
                        Name = s.Name,
                        Description = s.Description,
                        Duration = s.Duration,
                        Price = s.Price,
                        IsActive = s.IsActive,
                        Category = s.Category,
                        CreatedAt = s.CreatedAt,
                        UpdatedAt = s.UpdatedAt,
                        ServiceProvider = new ServiceProviderDto
                        {
                            Id = s.ServiceProvider.Id,
                            UserId = s.ServiceProvider.UserId,
                            BusinessName = s.ServiceProvider.BusinessName,
                            Description = s.ServiceProvider.Description,
                            City = s.ServiceProvider.City,
                            Address = s.ServiceProvider.Address,
                            Phone = s.ServiceProvider.Phone,
                            Website = s.ServiceProvider.Website,
                            Category = s.ServiceProvider.Category,
                            TaxNumber = s.ServiceProvider.TaxNumber,
                            LegalForm = s.ServiceProvider.LegalForm,
                            IsApproved = s.ServiceProvider.IsApproved,
                            CreatedAt = s.ServiceProvider.CreatedAt,
                            UpdatedAt = s.ServiceProvider.UpdatedAt,
                            UserEmail = s.ServiceProvider.Owner.Email ?? "",
                            UserFirstName = s.ServiceProvider.Owner.FirstName,
                            UserLastName = s.ServiceProvider.Owner.LastName
                        }
                    })
                    .ToListAsync();

                return Ok(ApiResponseDto<List<ServiceDto>>.SuccessResponse(services));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<ServiceDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("services/{serviceId}/available-slots")]
        public async Task<ActionResult<ApiResponseDto<List<string>>>> GetAvailableSlots(string serviceId, [FromQuery] string date)
        {
            try
            {
                // Parse date string
                if (!DateTime.TryParse(date, out var parsedDate))
                {
                    return BadRequest(ApiResponseDto<List<string>>.ErrorResponse("Invalid date format. Use YYYY-MM-DD"));
                }

                // Convert to UTC to avoid PostgreSQL issues
                var dateUtc = DateTime.SpecifyKind(parsedDate.Date, DateTimeKind.Utc);

                var service = await _context.Services
                    .Include(s => s.ServiceProvider)
                    .ThenInclude(sp => sp.WorkingHours)
                    .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

                if (service == null)
                {
                    return NotFound(ApiResponseDto<List<string>>.ErrorResponse("Service not found"));
                }

                var dayOfWeek = (int)parsedDate.DayOfWeek;
                var workingHoursList = service.ServiceProvider.WorkingHours
                    .Where(wh => wh.DayOfWeek == dayOfWeek && wh.IsActive)
                    .OrderBy(wh => wh.StartTime)
                    .ToList();

                if (!workingHoursList.Any())
                {
                    return Ok(ApiResponseDto<List<string>>.SuccessResponse(new List<string>()));
                }

                // Get existing guest bookings for the date
                var existingBookings = await _context.GuestBookings
                    .Where(gb => gb.ServiceId == serviceId &&
                                gb.AppointmentDate >= dateUtc &&
                                gb.AppointmentDate < dateUtc.AddDays(1) &&
                                gb.Status != BookingStatus.Cancelled)
                    .Select(gb => new { gb.StartTime, gb.EndTime })
                    .ToListAsync();

                // Generate time slots for all working hours intervals
                var availableSlots = new List<string>();
                var duration = TimeSpan.FromMinutes(service.Duration);

                foreach (var workingHours in workingHoursList)
                {
                    var currentTime = workingHours.StartTime;
                    var endTime = workingHours.EndTime;

                    while (currentTime.Add(duration) <= endTime)
                    {
                        var slotEndTime = currentTime.Add(duration);

                        // Check if slot is available
                        bool isAvailable = !existingBookings.Any(booking =>
                            (currentTime < booking.EndTime && slotEndTime > booking.StartTime));

                        if (isAvailable)
                        {
                            var timeSlot = currentTime.ToString(@"hh\:mm");
                            if (!availableSlots.Contains(timeSlot))
                            {
                                availableSlots.Add(timeSlot);
                            }
                        }

                        currentTime = currentTime.Add(TimeSpan.FromMinutes(30)); // 30 minute intervals
                    }
                }

                return Ok(ApiResponseDto<List<string>>.SuccessResponse(availableSlots));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<string>>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<GuestBookingDto>>> CreateBooking([FromBody] GuestBookingRequestDto request)
        {
            try
            {
                _logger.LogInformation("CreateBooking request started for service {ServiceId}", request.ServiceId);
                _logger.LogDebug("StartTime received: {StartTime}", request.StartTime);

                // Parse start time
                if (!TimeSpan.TryParse(request.StartTime, out var startTime))
                {
                    _logger.LogWarning("Failed to parse StartTime: {StartTime}", request.StartTime);
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Invalid start time format"));
                }

                _logger.LogDebug("StartTime parsed successfully: {StartTime}", startTime);

                // Validate booking using the validation service
                var validationResult = await _bookingValidationService.ValidateBookingAsync(
                    request.ServiceId,
                    request.AppointmentDate,
                    startTime);

                if (!validationResult.IsValid)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(validationResult.ErrorMessage));
                }

                // Use transaction for race condition protection
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Double-check validation within transaction to prevent race conditions
                    var finalValidation = await _bookingValidationService.ValidateBookingAsync(
                        request.ServiceId,
                        request.AppointmentDate,
                        startTime);

                    if (!finalValidation.IsValid)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(finalValidation.ErrorMessage));
                    }

                    // Get service information for the booking
                    var service = await _context.Services
                        .Include(s => s.ServiceProvider)
                            .ThenInclude(sp => sp.Owner)
                        .FirstOrDefaultAsync(s => s.Id == request.ServiceId);

                    if (service == null)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Service not found"));
                    }

                    var guestBooking = new GuestBooking
                    {
                        CustomerName = request.CustomerName,
                        CustomerEmail = request.CustomerEmail,
                        CustomerPhone = request.CustomerPhone,
                        ServiceId = request.ServiceId,
                        AppointmentDate = request.AppointmentDate,
                        StartTime = startTime,
                        EndTime = finalValidation.EndTime!.Value,
                        Notes = request.Notes,
                        Status = BookingStatus.Pending,
                        BookedPrice = service.Price // KR-02: Store current price at booking time
                    };

                    _context.GuestBookings.Add(guestBooking);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Booking {BookingId} saved to database successfully for customer {CustomerEmail}", guestBooking.Id, guestBooking.CustomerEmail);

                    // Send email notifications
                    _logger.LogDebug("Creating booking email data for booking {BookingId}", guestBooking.Id);

                    var bookingEmailData = new BookingEmailData
                    {
                        BookingId = guestBooking.Id,
                        ServiceName = service.Name,
                        ServiceProviderName = service.ServiceProvider.BusinessName,
                        ServiceProviderAddress = service.ServiceProvider.Address,
                        ServiceProviderPhone = service.ServiceProvider.Phone,
                        AppointmentDate = guestBooking.AppointmentDate,
                        StartTime = guestBooking.StartTime.ToString(@"hh\:mm"),
                        EndTime = guestBooking.EndTime.ToString(@"hh\:mm"),
                        Duration = service.Duration,
                        Price = service.Price,
                        Notes = guestBooking.Notes
                    };

                    // Send confirmation email to guest
                    _ = Task.Run(async () =>
                    {
                        await _emailService.SendBookingConfirmationAsync(
                            guestBooking.CustomerEmail,
                            guestBooking.CustomerName,
                            bookingEmailData
                        );
                    });

                    // Send notification to service provider
                    _ = Task.Run(async () =>
                    {
                        await _emailService.SendServiceProviderNotificationAsync(
                            service.ServiceProvider.Owner.Email ?? "",
                            $"{service.ServiceProvider.Owner.FirstName} {service.ServiceProvider.Owner.LastName}",
                            bookingEmailData,
                            "new"
                        );
                    });

                    var bookingDto = new GuestBookingDto
                    {
                        Id = guestBooking.Id,
                        CustomerName = guestBooking.CustomerName,
                        CustomerEmail = guestBooking.CustomerEmail,
                        CustomerPhone = guestBooking.CustomerPhone,
                        ServiceId = guestBooking.ServiceId,
                        AppointmentDate = guestBooking.AppointmentDate,
                        StartTime = guestBooking.StartTime.ToString(@"hh\:mm"),
                        EndTime = guestBooking.EndTime.ToString(@"hh\:mm"),
                        Status = guestBooking.Status,
                        Notes = guestBooking.Notes,
                        CreatedAt = guestBooking.CreatedAt,
                        UpdatedAt = guestBooking.UpdatedAt,
                    Service = new ServiceDto
                    {
                        Id = service.Id,
                        ServiceProviderId = service.ServiceProviderId,
                        Name = service.Name,
                        Description = service.Description,
                        Duration = service.Duration,
                        Price = service.Price,
                        IsActive = service.IsActive,
                        Category = service.Category,
                        CreatedAt = service.CreatedAt,
                        UpdatedAt = service.UpdatedAt
                    }
                    };

                    await transaction.CommitAsync();

                    _logger.LogInformation("Booking {BookingId} transaction committed successfully", bookingDto.Id);

                    return Ok(ApiResponseDto<GuestBookingDto>.SuccessResponse(bookingDto, "Booking created successfully"));
                }
                catch (Exception innerEx)
                {
                    _logger.LogError(innerEx, "Inner exception during booking creation for service {ServiceId}", request.ServiceId);
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outer exception during booking creation for service {ServiceId}", request.ServiceId);
                return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("booking/{bookingId}/calendar")]
        public async Task<ActionResult<ApiResponseDto<CalendarLinksDto>>> GetCalendarLinks(string bookingId)
        {
            try
            {
                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                    .ThenInclude(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(gb => gb.Id == bookingId);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<CalendarLinksDto>.ErrorResponse("Booking not found"));
                }

                var eventData = new CalendarEventData
                {
                    EventId = booking.Id,
                    Title = $"{booking.Service.Name} - {booking.Service.ServiceProvider.BusinessName}",
                    Description = $"Szolgáltatás: {booking.Service.Name}\nSzolgáltató: {booking.Service.ServiceProvider.BusinessName}\nÜgyfél: {booking.CustomerName}\n{(!string.IsNullOrEmpty(booking.Notes) ? $"Megjegyzések: {booking.Notes}" : "")}",
                    StartDateTime = booking.AppointmentDate.Add(booking.StartTime),
                    EndDateTime = booking.AppointmentDate.Add(booking.EndTime),
                    Location = booking.Service.ServiceProvider.Address,
                    Attendee = booking.CustomerEmail,
                    Organizer = booking.Service.ServiceProvider.Owner?.Email ?? ""
                };

                var calendarLinks = new CalendarLinksDto
                {
                    GoogleCalendarUrl = _calendarService.GenerateGoogleCalendarUrl(eventData),
                    OutlookCalendarUrl = _calendarService.GenerateOutlookCalendarUrl(eventData),
                    ICalContent = await _calendarService.GenerateICalEventAsync(eventData)
                };

                return Ok(ApiResponseDto<CalendarLinksDto>.SuccessResponse(calendarLinks));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<CalendarLinksDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("booking/{bookingId}/calendar/download")]
        public async Task<ActionResult> DownloadICalFile(string bookingId)
        {
            try
            {
                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                    .ThenInclude(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(gb => gb.Id == bookingId);

                if (booking == null)
                {
                    return NotFound("Booking not found");
                }

                var eventData = new CalendarEventData
                {
                    EventId = booking.Id,
                    Title = $"{booking.Service.Name} - {booking.Service.ServiceProvider.BusinessName}",
                    Description = $"Szolgáltatás: {booking.Service.Name}\nSzolgáltató: {booking.Service.ServiceProvider.BusinessName}\nÜgyfél: {booking.CustomerName}",
                    StartDateTime = booking.AppointmentDate.Add(booking.StartTime),
                    EndDateTime = booking.AppointmentDate.Add(booking.EndTime),
                    Location = booking.Service.ServiceProvider.Address,
                    Attendee = booking.CustomerEmail,
                    Organizer = booking.Service.ServiceProvider.Owner?.Email ?? ""
                };

                var icalData = await _calendarService.GenerateICalFileAsync(eventData);
                var fileName = $"booking-{bookingId}.ics";

                return File(icalData, "text/calendar", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("providers/{providerId}")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> GetProviderProfile(string providerId)
        {
            try
            {
                var provider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Where(sp => sp.Id == providerId && sp.IsApproved)
                    .FirstOrDefaultAsync();

                if (provider == null)
                {
                    return NotFound(ApiResponseDto<ServiceProviderDto>.ErrorResponse("Service provider not found"));
                }

                var providerDto = new ServiceProviderDto
                {
                    Id = provider.Id,
                    UserId = provider.UserId,
                    BusinessName = provider.BusinessName,
                    Description = provider.Description,
                    City = provider.City,
                    Address = provider.Address,
                    Phone = provider.Phone,
                    Website = provider.Website,
                    Category = provider.Category,
                    TaxNumber = provider.TaxNumber,
                    LegalForm = provider.LegalForm,
                    IsApproved = provider.IsApproved,
                    CreatedAt = provider.CreatedAt,
                    UpdatedAt = provider.UpdatedAt,
                    UserEmail = provider.Owner.Email ?? "",
                    UserFirstName = provider.Owner.FirstName,
                    UserLastName = provider.Owner.LastName
                };

                return Ok(ApiResponseDto<ServiceProviderDto>.SuccessResponse(providerDto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("providers/{providerId}/services")]
        public async Task<ActionResult<ApiResponseDto<List<ServiceDto>>>> GetProviderServices(string providerId)
        {
            try
            {
                var services = await _context.Services
                    .Include(s => s.ServiceProvider)
                        .ThenInclude(sp => sp.Owner)
                    .Where(s => s.ServiceProviderId == providerId &&
                               s.ServiceProvider.IsApproved &&
                               s.IsActive)
                    .OrderBy(s => s.Name)
                    .ToListAsync();

                var serviceDtos = services.Select(s => new ServiceDto
                {
                    Id = s.Id,
                    ServiceProviderId = s.ServiceProviderId,
                    Name = s.Name,
                    Description = s.Description,
                    Duration = s.Duration,
                    Price = s.Price,
                    IsActive = s.IsActive,
                    Category = s.Category,
                    CreatedAt = s.CreatedAt,
                    UpdatedAt = s.UpdatedAt
                }).ToList();

                return Ok(ApiResponseDto<List<ServiceDto>>.SuccessResponse(serviceDtos));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<ServiceDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("provider/{providerId}")]
        public async Task<ActionResult<ApiResponseDto<List<GuestBookingDto>>>> GetProviderBookings(string providerId)
        {
            try
            {
                // KP-02: Fix N+1 query - include ServiceProvider and Owner in single query
                var bookings = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                        .ThenInclude(sp => sp.Owner)
                    .Where(gb => gb.Service != null && gb.Service.ServiceProviderId == providerId)
                    .OrderByDescending(gb => gb.AppointmentDate)
                    .ThenBy(gb => gb.StartTime)
                    .ToListAsync();

                var bookingDtos = bookings.Select(gb => new GuestBookingDto
                {
                    Id = gb.Id,
                    CustomerName = gb.CustomerName,
                    CustomerEmail = gb.CustomerEmail,
                    CustomerPhone = gb.CustomerPhone,
                    ServiceId = gb.ServiceId,
                    AppointmentDate = gb.AppointmentDate,
                    StartTime = gb.StartTime.ToString(@"hh\:mm"),
                    EndTime = gb.EndTime.ToString(@"hh\:mm"),
                    Status = gb.Status,
                    Notes = gb.Notes,
                    CreatedAt = gb.CreatedAt,
                    UpdatedAt = gb.UpdatedAt,
                    Service = gb.Service == null ? null : new ServiceDto
                    {
                        Id = gb.Service.Id,
                        ServiceProviderId = gb.Service.ServiceProviderId,
                        Name = gb.Service.Name,
                        Description = gb.Service.Description,
                        Duration = gb.Service.Duration,
                        Price = gb.Service.Price,
                        IsActive = gb.Service.IsActive,
                        Category = gb.Service.Category,
                        CreatedAt = gb.Service.CreatedAt,
                        UpdatedAt = gb.Service.UpdatedAt
                    }
                }).ToList();

                return Ok(ApiResponseDto<List<GuestBookingDto>>.SuccessResponse(bookingDtos));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<GuestBookingDto>>.ErrorResponse(ex.Message));
            }
        }
    }

    public class CalendarLinksDto
    {
        public string GoogleCalendarUrl { get; set; } = string.Empty;
        public string OutlookCalendarUrl { get; set; } = string.Empty;
        public string ICalContent { get; set; } = string.Empty;
    }
}