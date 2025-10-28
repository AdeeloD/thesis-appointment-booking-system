using AutoMapper;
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
    public class CalendarController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly ICalendarService _calendarService;

        public CalendarController(BookingSystemContext context, ICalendarService calendarService)
        {
            _context = context;
            _calendarService = calendarService;
        }

        [HttpGet("booking/{bookingId}/ical")]
        public async Task<ActionResult> GetBookingICalFile(string bookingId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                var booking = await _context.GuestBookings
                    .Include(b => b.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(b => b.Id == bookingId);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse("Booking not found"));
                }

                // Check authorization - only service provider and admin can access
                if (userRole != "Admin" &&
                    booking.Service.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                var eventData = CreateCalendarEventData(booking);
                var icalContent = await _calendarService.GenerateICalFileAsync(eventData);

                return File(icalContent, "text/calendar", $"booking-{booking.Id}.ics");
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("booking/{bookingId}/google")]
        public async Task<ActionResult<ApiResponseDto<string>>> GetGoogleCalendarUrl(string bookingId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                var booking = await _context.GuestBookings
                    .Include(b => b.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(b => b.Id == bookingId);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Booking not found"));
                }

                // Check authorization - only service provider and admin can access
                if (userRole != "Admin" &&
                    booking.Service.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                var eventData = CreateCalendarEventData(booking);
                var googleUrl = _calendarService.GenerateGoogleCalendarUrl(eventData);

                return Ok(ApiResponseDto<string>.SuccessResponse(googleUrl));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("booking/{bookingId}/outlook")]
        public async Task<ActionResult<ApiResponseDto<string>>> GetOutlookCalendarUrl(string bookingId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                var booking = await _context.GuestBookings
                    .Include(b => b.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .FirstOrDefaultAsync(b => b.Id == bookingId);

                if (booking == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Booking not found"));
                }

                // Check authorization - only service provider and admin can access
                if (userRole != "Admin" &&
                    booking.Service.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                var eventData = CreateCalendarEventData(booking);
                var outlookUrl = _calendarService.GenerateOutlookCalendarUrl(eventData);

                return Ok(ApiResponseDto<string>.SuccessResponse(outlookUrl));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("my-calendar")]
        [Authorize(Roles = "ServiceProvider")]
        public async Task<ActionResult> GetMyCalendarFeed()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                var query = _context.GuestBookings
                    .Include(b => b.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .Where(b => b.Status == Models.BookingStatus.Confirmed || b.Status == Models.BookingStatus.Pending)
                    .Where(b => b.AppointmentDate >= DateTime.Today.AddDays(-7)) // Only future and recent past bookings
                    .AsQueryable();

                if (userRole == "ServiceProvider")
                {
                    query = query.Where(b => b.Service.ServiceProvider.UserId == userId);
                }

                var bookings = await query.OrderBy(b => b.AppointmentDate).ThenBy(b => b.StartTime).ToListAsync();

                var calendarContent = await GenerateCalendarFeed(bookings, "Foglalások");

                return File(System.Text.Encoding.UTF8.GetBytes(calendarContent), "text/calendar", "my-bookings.ics");
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        private CalendarEventData CreateCalendarEventData(Models.GuestBooking booking)
        {
            var appointmentDateTime = booking.AppointmentDate.Date.Add(booking.StartTime);
            var endDateTime = booking.AppointmentDate.Date.Add(booking.EndTime);

            return new CalendarEventData
            {
                EventId = booking.Id,
                Title = $"{booking.Service.Name} - {booking.Service.ServiceProvider.BusinessName}",
                Description = $"Szolgáltatás: {booking.Service.Name}\n" +
                             $"Szolgáltató: {booking.Service.ServiceProvider.BusinessName}\n" +
                             $"Időtartam: {booking.Service.Duration} perc\n" +
                             $"Ár: {booking.Service.Price:N0} Ft\n" +
                             $"Státusz: {GetStatusInHungarian(booking.Status.ToString())}\n" +
                             $"Vendég neve: {booking.CustomerName}\n" +
                             $"Vendég email: {booking.CustomerEmail}\n" +
                             $"Vendég telefon: {booking.CustomerPhone ?? "N/A"}\n" +
                             (string.IsNullOrEmpty(booking.Notes) ? "" : $"Megjegyzések: {booking.Notes}\n") +
                             $"Foglalás azonosító: {booking.Id}",
                StartDateTime = appointmentDateTime,
                EndDateTime = endDateTime,
                Location = booking.Service.ServiceProvider.Address,
                Attendee = booking.CustomerEmail,
                Organizer = booking.Service.ServiceProvider.User?.Email ?? "",
                Notes = booking.Notes ?? ""
            };
        }

        private async Task<string> GenerateCalendarFeed(List<Models.GuestBooking> bookings, string calendarName)
        {
            var calendarContent = new System.Text.StringBuilder();
            calendarContent.AppendLine("BEGIN:VCALENDAR");
            calendarContent.AppendLine("VERSION:2.0");
            calendarContent.AppendLine("PRODID:-//BookingSystem//BookingSystem 1.0//EN");
            calendarContent.AppendLine($"X-WR-CALNAME:{calendarName}");
            calendarContent.AppendLine("X-WR-CALDESC:BookingSystem foglalások");
            calendarContent.AppendLine("CALSCALE:GREGORIAN");
            calendarContent.AppendLine("METHOD:PUBLISH");

            foreach (var booking in bookings)
            {
                var eventData = CreateCalendarEventData(booking);
                var eventContent = await _calendarService.GenerateICalEventAsync(eventData);

                // Extract only the VEVENT part
                var lines = eventContent.Split('\n');
                var inEvent = false;
                foreach (var line in lines)
                {
                    if (line.StartsWith("BEGIN:VEVENT"))
                        inEvent = true;
                    else if (line.StartsWith("END:VEVENT"))
                    {
                        calendarContent.AppendLine(line);
                        inEvent = false;
                    }
                    else if (inEvent)
                    {
                        calendarContent.AppendLine(line);
                    }
                }
            }

            calendarContent.AppendLine("END:VCALENDAR");
            return calendarContent.ToString();
        }

        private string GetStatusInHungarian(string status)
        {
            return status switch
            {
                "Pending" => "Függőben",
                "Confirmed" => "Megerősítve", 
                "Completed" => "Befejezve",
                "Cancelled" => "Lemondva",
                _ => status
            };
        }
    }
}