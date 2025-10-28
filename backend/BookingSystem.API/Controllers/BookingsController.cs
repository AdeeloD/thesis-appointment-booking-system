using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/bookings")]
    [Authorize(Roles = "ServiceProvider,TeamMember,Admin")]
    public class BookingsController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly IEmailService _emailService;
        private readonly ICalendarService _calendarService;
        private readonly ILogger<BookingsController> _logger;

        public BookingsController(
            BookingSystemContext context,
            IEmailService emailService,
            ICalendarService calendarService,
            ILogger<BookingsController> logger)
        {
            _context = context;
            _emailService = emailService;
            _calendarService = calendarService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponseDto<List<GuestBookingDto>>>> GetMyBookings(
            [FromQuery] string? status = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<List<GuestBookingDto>>.ErrorResponse("User not authenticated"));
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    return NotFound(ApiResponseDto<List<GuestBookingDto>>.ErrorResponse("User not found"));
                }

                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (serviceProvider == null && user.Role != UserRole.Admin)
                {
                    return NotFound(ApiResponseDto<List<GuestBookingDto>>.ErrorResponse("Service provider not found"));
                }

                var query = _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .Include(gb => gb.AssignedToUser)
                    .AsQueryable();

                if (user.Role != UserRole.Admin && serviceProvider != null)
                {
                    query = query.Where(gb => gb.Service.ServiceProviderId == serviceProvider.Id);
                }

                if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var bookingStatus))
                {
                    query = query.Where(gb => gb.Status == bookingStatus);
                }

                if (startDate.HasValue)
                {
                    var startDateUtc = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc);
                    query = query.Where(gb => gb.AppointmentDate >= startDateUtc);
                }

                if (endDate.HasValue)
                {
                    var endDateUtc = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc);
                    query = query.Where(gb => gb.AppointmentDate < endDateUtc);
                }

                query = query.OrderByDescending(gb => gb.AppointmentDate)
                            .ThenBy(gb => gb.StartTime);

                var totalCount = await query.CountAsync();
                var bookings = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var bookingDtos = bookings.Select(gb => new GuestBookingDto
                {
                    Id = gb.Id,
                    CustomerName = gb.CustomerName,
                    CustomerEmail = gb.CustomerEmail,
                    CustomerPhone = gb.CustomerPhone,
                    ServiceId = gb.ServiceId,
                    AppointmentDate = gb.AppointmentDate,
                    StartTime = gb.StartTime.ToString(@"HH\:mm"),
                    EndTime = gb.EndTime.ToString(@"HH\:mm"),
                    Status = gb.Status,
                    Notes = gb.Notes,
                    CancellationReason = gb.CancellationReason,
                    CreatedAt = gb.CreatedAt,
                    UpdatedAt = gb.UpdatedAt,
                    Service = new ServiceDto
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

                return Ok(ApiResponseDto<List<GuestBookingDto>>.SuccessResponse(
                    bookingDtos,
                    $"Retrieved {bookingDtos.Count} of {totalCount} bookings"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<GuestBookingDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<GuestBookingDto>>> GetBookingById(string id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not authenticated"));
                }

                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .Include(gb => gb.AssignedToUser)
                    .FirstOrDefaultAsync(gb => gb.Id == id);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking not found"));
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not found"));
                }

                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (user.Role != UserRole.Admin &&
                    (serviceProvider == null || booking.Service.ServiceProviderId != serviceProvider.Id))
                {
                    return Forbid();
                }

                var bookingDto = new GuestBookingDto
                {
                    Id = booking.Id,
                    CustomerName = booking.CustomerName,
                    CustomerEmail = booking.CustomerEmail,
                    CustomerPhone = booking.CustomerPhone,
                    ServiceId = booking.ServiceId,
                    AppointmentDate = booking.AppointmentDate,
                    StartTime = booking.StartTime.ToString(@"HH\:mm"),
                    EndTime = booking.EndTime.ToString(@"HH\:mm"),
                    Status = booking.Status,
                    Notes = booking.Notes,
                    CancellationReason = booking.CancellationReason,
                    CreatedAt = booking.CreatedAt,
                    UpdatedAt = booking.UpdatedAt,
                    Service = new ServiceDto
                    {
                        Id = booking.Service.Id,
                        ServiceProviderId = booking.Service.ServiceProviderId,
                        Name = booking.Service.Name,
                        Description = booking.Service.Description,
                        Duration = booking.Service.Duration,
                        Price = booking.Service.Price,
                        IsActive = booking.Service.IsActive,
                        Category = booking.Service.Category,
                        CreatedAt = booking.Service.CreatedAt,
                        UpdatedAt = booking.Service.UpdatedAt
                    }
                };

                return Ok(ApiResponseDto<GuestBookingDto>.SuccessResponse(bookingDto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/confirm")]
        public async Task<ActionResult<ApiResponseDto<GuestBookingDto>>> ConfirmBooking(string id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not authenticated"));
                }

                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .ThenInclude(sp => sp.Owner)
                    .FirstOrDefaultAsync(gb => gb.Id == id);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking not found"));
                }

                if (booking.Service == null)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking has no associated service"));
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not found"));
                }

                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (user.Role != UserRole.Admin &&
                    (serviceProvider == null || booking.Service.ServiceProviderId != serviceProvider.Id))
                {
                    return Forbid();
                }

                if (booking.Status != BookingStatus.Pending)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Only pending bookings can be confirmed"));
                }

                booking.Status = BookingStatus.Confirmed;
                booking.AssignedToUserId = userId;
                booking.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _ = Task.Run(async () =>
                {
                    try
                    {
                        var bookingEmailData = new BookingEmailData
                        {
                            BookingId = booking.Id,
                            ServiceName = booking.Service.Name,
                            ServiceProviderName = booking.Service.ServiceProvider.BusinessName,
                            ServiceProviderAddress = booking.Service.ServiceProvider.Address,
                            ServiceProviderPhone = booking.Service.ServiceProvider.Phone,
                            AppointmentDate = booking.AppointmentDate,
                            StartTime = booking.StartTime.ToString(@"hh\:mm"),
                            EndTime = booking.EndTime.ToString(@"hh\:mm"),
                            Duration = booking.Service.Duration,
                            Price = booking.Service.Price,
                            Notes = booking.Notes
                        };

                        await _emailService.SendBookingStatusUpdateAsync(
                            booking.CustomerEmail,
                            booking.CustomerName,
                            bookingEmailData,
                            "confirmed"
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send confirmation email for booking {BookingId}", booking.Id);
                    }
                });

                var bookingDto = new GuestBookingDto
                {
                    Id = booking.Id,
                    CustomerName = booking.CustomerName,
                    CustomerEmail = booking.CustomerEmail,
                    CustomerPhone = booking.CustomerPhone,
                    ServiceId = booking.ServiceId,
                    AppointmentDate = booking.AppointmentDate,
                    StartTime = booking.StartTime.ToString(@"HH\:mm"),
                    EndTime = booking.EndTime.ToString(@"HH\:mm"),
                    Status = booking.Status,
                    Notes = booking.Notes,
                    CreatedAt = booking.CreatedAt,
                    UpdatedAt = booking.UpdatedAt
                };

                return Ok(ApiResponseDto<GuestBookingDto>.SuccessResponse(bookingDto, "Booking confirmed successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/reject")]
        public async Task<ActionResult<ApiResponseDto<GuestBookingDto>>> RejectBooking(
            string id,
            [FromBody] RejectBookingDto rejectDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not authenticated"));
                }

                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                            .ThenInclude(sp => sp.Owner)
                    .FirstOrDefaultAsync(gb => gb.Id == id);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking not found"));
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not found"));
                }

                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (user.Role != UserRole.Admin &&
                    (serviceProvider == null || booking.Service.ServiceProviderId != serviceProvider.Id))
                {
                    return Forbid();
                }

                if (booking.Status != BookingStatus.Pending)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Only pending bookings can be rejected"));
                }

                booking.Status = BookingStatus.Rejected;
                booking.RejectionReason = rejectDto.Reason;
                booking.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _ = Task.Run(async () =>
                {
                    try
                    {
                        var rejectEmailData = new BookingEmailData
                        {
                            BookingId = booking.Id,
                            ServiceName = booking.Service.Name,
                            ServiceProviderName = booking.Service.ServiceProvider.BusinessName,
                            ServiceProviderAddress = booking.Service.ServiceProvider.Address,
                            ServiceProviderPhone = booking.Service.ServiceProvider.Phone,
                            AppointmentDate = booking.AppointmentDate,
                            StartTime = booking.StartTime.ToString(@"hh\:mm"),
                            EndTime = booking.EndTime.ToString(@"hh\:mm"),
                            Duration = booking.Service.Duration,
                            Price = booking.Service.Price,
                            Notes = booking.Notes
                        };

                        await _emailService.SendBookingRejectionAsync(
                            booking.CustomerEmail,
                            booking.CustomerName,
                            rejectEmailData,
                            rejectDto.Reason ?? "Sajnáljuk, de a kért időpontban nem tudunk időpontot biztosítani."
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send rejection email for booking {BookingId}", booking.Id);
                    }
                });

                var bookingDto = new GuestBookingDto
                {
                    Id = booking.Id,
                    CustomerName = booking.CustomerName,
                    CustomerEmail = booking.CustomerEmail,
                    CustomerPhone = booking.CustomerPhone,
                    ServiceId = booking.ServiceId,
                    AppointmentDate = booking.AppointmentDate,
                    StartTime = booking.StartTime.ToString(@"HH\:mm"),
                    EndTime = booking.EndTime.ToString(@"HH\:mm"),
                    Status = booking.Status,
                    Notes = booking.Notes,
                    CreatedAt = booking.CreatedAt,
                    UpdatedAt = booking.UpdatedAt
                };

                return Ok(ApiResponseDto<GuestBookingDto>.SuccessResponse(bookingDto, "Booking rejected successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/complete")]
        public async Task<ActionResult<ApiResponseDto<GuestBookingDto>>> CompleteBooking(string id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not authenticated"));
                }

                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                    .FirstOrDefaultAsync(gb => gb.Id == id);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking not found"));
                }

                if (booking.Service == null)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking has no associated service"));
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not found"));
                }

                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (user.Role != UserRole.Admin &&
                    (serviceProvider == null || booking.Service.ServiceProviderId != serviceProvider.Id))
                {
                    return Forbid();
                }

                if (booking.Status != BookingStatus.Confirmed)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Only confirmed bookings can be completed"));
                }

                booking.Status = BookingStatus.Completed;
                booking.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                var bookingDto = new GuestBookingDto
                {
                    Id = booking.Id,
                    CustomerName = booking.CustomerName,
                    CustomerEmail = booking.CustomerEmail,
                    CustomerPhone = booking.CustomerPhone,
                    ServiceId = booking.ServiceId,
                    AppointmentDate = booking.AppointmentDate,
                    StartTime = booking.StartTime.ToString(@"HH\:mm"),
                    EndTime = booking.EndTime.ToString(@"HH\:mm"),
                    Status = booking.Status,
                    Notes = booking.Notes,
                    CreatedAt = booking.CreatedAt,
                    UpdatedAt = booking.UpdatedAt
                };

                return Ok(ApiResponseDto<GuestBookingDto>.SuccessResponse(bookingDto, "Booking marked as completed"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/cancel")]
        public async Task<ActionResult<ApiResponseDto<GuestBookingDto>>> CancelBooking(
            string id,
            [FromBody] CancelBookingDto cancelDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not authenticated"));
                }

                var booking = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(gb => gb.Id == id);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking not found"));
                }

                if (booking.Service == null)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Booking has no associated service"));
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<GuestBookingDto>.ErrorResponse("User not found"));
                }

                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (user.Role != UserRole.Admin &&
                    (serviceProvider == null || booking.Service.ServiceProviderId != serviceProvider.Id))
                {
                    return Forbid();
                }

                if (booking.Status == BookingStatus.Completed || booking.Status == BookingStatus.Cancelled)
                {
                    return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse("Cannot cancel completed or already cancelled bookings"));
                }

                booking.Status = BookingStatus.Cancelled;
                booking.CancellationReason = cancelDto.Reason;
                booking.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _ = Task.Run(async () =>
                {
                    try
                    {
                        var cancelEmailData = new BookingEmailData
                        {
                            BookingId = booking.Id,
                            ServiceName = booking.Service.Name,
                            ServiceProviderName = booking.Service.ServiceProvider.BusinessName,
                            ServiceProviderAddress = booking.Service.ServiceProvider.Address,
                            ServiceProviderPhone = booking.Service.ServiceProvider.Phone,
                            AppointmentDate = booking.AppointmentDate,
                            StartTime = booking.StartTime.ToString(@"hh\:mm"),
                            EndTime = booking.EndTime.ToString(@"hh\:mm"),
                            Duration = booking.Service.Duration,
                            Price = booking.Service.Price,
                            Notes = booking.Notes
                        };

                        await _emailService.SendBookingCancellationAsync(
                            booking.CustomerEmail,
                            booking.CustomerName,
                            cancelEmailData,
                            cancelDto.Reason ?? "A foglalás lemondásra került."
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send cancellation email for booking {BookingId}", booking.Id);
                    }
                });

                var bookingDto = new GuestBookingDto
                {
                    Id = booking.Id,
                    CustomerName = booking.CustomerName,
                    CustomerEmail = booking.CustomerEmail,
                    CustomerPhone = booking.CustomerPhone,
                    ServiceId = booking.ServiceId,
                    AppointmentDate = booking.AppointmentDate,
                    StartTime = booking.StartTime.ToString(@"HH\:mm"),
                    EndTime = booking.EndTime.ToString(@"HH\:mm"),
                    Status = booking.Status,
                    Notes = booking.Notes,
                    CancellationReason = booking.CancellationReason,
                    CreatedAt = booking.CreatedAt,
                    UpdatedAt = booking.UpdatedAt
                };

                return Ok(ApiResponseDto<GuestBookingDto>.SuccessResponse(bookingDto, "Booking cancelled successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<GuestBookingDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("provider/{providerId}/calendar")]
        public async Task<ActionResult> ExportCalendar(string providerId)
        {
            try
            {
                var bookings = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                            .ThenInclude(sp => sp.Owner)
                    .Where(gb => gb.Service.ServiceProviderId == providerId &&
                                gb.Status != BookingStatus.Cancelled)
                    .ToListAsync();

                if (!bookings.Any())
                {
                    return NotFound("No bookings found");
                }

                var icalBuilder = new System.Text.StringBuilder();
                icalBuilder.AppendLine("BEGIN:VCALENDAR");
                icalBuilder.AppendLine("VERSION:2.0");
                icalBuilder.AppendLine("PRODID:-//Booking System//HU");
                icalBuilder.AppendLine("CALSCALE:GREGORIAN");
                icalBuilder.AppendLine("METHOD:PUBLISH");

                foreach (var booking in bookings)
                {
                    var eventData = new CalendarEventData
                    {
                        EventId = booking.Id,
                        Title = $"{booking.Service.Name} - {booking.CustomerName}",
                        Description = $"Ügyfél: {booking.CustomerName}\\nE-mail: {booking.CustomerEmail}\\nTelefon: {booking.CustomerPhone}\\n{(!string.IsNullOrEmpty(booking.Notes) ? $"Megjegyzés: {booking.Notes}" : "")}",
                        StartDateTime = booking.AppointmentDate.Add(booking.StartTime),
                        EndDateTime = booking.AppointmentDate.Add(booking.EndTime),
                        Location = booking.Service.ServiceProvider.Address,
                        Attendee = booking.CustomerEmail,
                        Organizer = booking.Service.ServiceProvider.Owner?.Email ?? ""
                    };

                    var eventContent = await _calendarService.GenerateICalEventAsync(eventData);
                    var eventLines = eventContent.Split('\n').Where(l => !l.StartsWith("BEGIN:VCALENDAR") && !l.StartsWith("END:VCALENDAR") && !l.StartsWith("VERSION") && !l.StartsWith("PRODID")).ToList();
                    foreach (var line in eventLines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            icalBuilder.AppendLine(line.Trim());
                        }
                    }
                }

                icalBuilder.AppendLine("END:VCALENDAR");

                var bytes = System.Text.Encoding.UTF8.GetBytes(icalBuilder.ToString());
                var provider = bookings.First().Service.ServiceProvider;
                var fileName = $"Foglalások_{provider.BusinessName}_{DateTime.Now:yyyy-MM-dd}.ics";

                return File(bytes, "text/calendar", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("provider/{providerId}/excel")]
        public async Task<ActionResult> ExportExcel(string providerId)
        {
            try
            {
                var bookings = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .Where(gb => gb.Service.ServiceProviderId == providerId)
                    .OrderByDescending(gb => gb.AppointmentDate)
                    .ThenBy(gb => gb.StartTime)
                    .ToListAsync();

                if (!bookings.Any())
                {
                    return NotFound("No bookings found");
                }

                using var package = new OfficeOpenXml.ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Foglalások");

                worksheet.Cells[1, 1].Value = "Dátum";
                worksheet.Cells[1, 2].Value = "Időpont";
                worksheet.Cells[1, 3].Value = "Ügyfél neve";
                worksheet.Cells[1, 4].Value = "Email";
                worksheet.Cells[1, 5].Value = "Telefon";
                worksheet.Cells[1, 6].Value = "Szolgáltatás";
                worksheet.Cells[1, 7].Value = "Státusz";
                worksheet.Cells[1, 8].Value = "Ár";
                worksheet.Cells[1, 9].Value = "Megjegyzés";

                using (var range = worksheet.Cells[1, 1, 1, 9])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                int row = 2;
                foreach (var booking in bookings)
                {
                    worksheet.Cells[row, 1].Value = booking.AppointmentDate.ToString("yyyy.MM.dd");
                    worksheet.Cells[row, 2].Value = $"{booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}";
                    worksheet.Cells[row, 3].Value = booking.CustomerName;
                    worksheet.Cells[row, 4].Value = booking.CustomerEmail;
                    worksheet.Cells[row, 5].Value = booking.CustomerPhone;
                    worksheet.Cells[row, 6].Value = booking.Service?.Name ?? "";
                    worksheet.Cells[row, 7].Value = booking.Status.ToString();
                    worksheet.Cells[row, 8].Value = booking.Service?.Price ?? 0;
                    worksheet.Cells[row, 9].Value = booking.Notes;
                    row++;
                }

                worksheet.Cells.AutoFitColumns();

                var provider = bookings.First().Service.ServiceProvider;
                var fileName = $"Foglalások_{provider.BusinessName}_{DateTime.Now:yyyy-MM-dd}.xlsx";
                var bytes = package.GetAsByteArray();

                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
