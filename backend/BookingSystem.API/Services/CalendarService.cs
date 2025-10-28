using System.Text;
using System.Web;

namespace BookingSystem.API.Services
{
    public class CalendarService : ICalendarService
    {
        public Task<string> GenerateICalEventAsync(CalendarEventData eventData)
        {
            var startTime = eventData.StartDateTime.ToString("yyyyMMddTHHmmssZ");
            var endTime = eventData.EndDateTime.ToString("yyyyMMddTHHmmssZ");
            var created = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ");

            var icalContent = new StringBuilder();
            icalContent.AppendLine("BEGIN:VCALENDAR");
            icalContent.AppendLine("VERSION:2.0");
            icalContent.AppendLine("PRODID:-//BookingSystem//BookingSystem 1.0//EN");
            icalContent.AppendLine("CALSCALE:GREGORIAN");
            icalContent.AppendLine("METHOD:PUBLISH");
            icalContent.AppendLine("BEGIN:VEVENT");
            icalContent.AppendLine($"UID:{eventData.EventId}@bookingsystem.com");
            icalContent.AppendLine($"DTSTART:{startTime}");
            icalContent.AppendLine($"DTEND:{endTime}");
            icalContent.AppendLine($"DTSTAMP:{created}");
            icalContent.AppendLine($"CREATED:{created}");
            icalContent.AppendLine($"LAST-MODIFIED:{created}");
            icalContent.AppendLine($"SUMMARY:{EscapeICalText(eventData.Title)}");
            icalContent.AppendLine($"DESCRIPTION:{EscapeICalText(eventData.Description)}");

            if (!string.IsNullOrEmpty(eventData.Location))
            {
                icalContent.AppendLine($"LOCATION:{EscapeICalText(eventData.Location)}");
            }

            if (!string.IsNullOrEmpty(eventData.Attendee))
            {
                icalContent.AppendLine($"ATTENDEE:MAILTO:{eventData.Attendee}");
            }

            if (!string.IsNullOrEmpty(eventData.Organizer))
            {
                icalContent.AppendLine($"ORGANIZER:MAILTO:{eventData.Organizer}");
            }

            icalContent.AppendLine("STATUS:CONFIRMED");
            icalContent.AppendLine("TRANSP:OPAQUE");
            icalContent.AppendLine("BEGIN:VALARM");
            icalContent.AppendLine("TRIGGER:-PT30M");
            icalContent.AppendLine("ACTION:DISPLAY");
            icalContent.AppendLine($"DESCRIPTION:{EscapeICalText(eventData.Title)} - 30 perc múlva kezdődik!");
            icalContent.AppendLine("END:VALARM");
            icalContent.AppendLine("END:VEVENT");
            icalContent.AppendLine("END:VCALENDAR");

            return Task.FromResult(icalContent.ToString());
        }

        public async Task<byte[]> GenerateICalFileAsync(CalendarEventData eventData)
        {
            var icalContent = await GenerateICalEventAsync(eventData);
            return Encoding.UTF8.GetBytes(icalContent);
        }

        public string GenerateGoogleCalendarUrl(CalendarEventData eventData)
        {
            var startTime = eventData.StartDateTime.ToString("yyyyMMddTHHmmssZ");
            var endTime = eventData.EndDateTime.ToString("yyyyMMddTHHmmssZ");
            
            var parameters = HttpUtility.ParseQueryString(string.Empty);
            parameters["action"] = "TEMPLATE";
            parameters["text"] = eventData.Title;
            parameters["dates"] = $"{startTime}/{endTime}";
            parameters["details"] = eventData.Description;
            
            if (!string.IsNullOrEmpty(eventData.Location))
            {
                parameters["location"] = eventData.Location;
            }

            return $"https://calendar.google.com/calendar/render?{parameters}";
        }

        public string GenerateOutlookCalendarUrl(CalendarEventData eventData)
        {
            var startTime = eventData.StartDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            var endTime = eventData.EndDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            
            var parameters = HttpUtility.ParseQueryString(string.Empty);
            parameters["path"] = "/calendar/action/compose";
            parameters["rru"] = "addevent";
            parameters["subject"] = eventData.Title;
            parameters["startdt"] = startTime;
            parameters["enddt"] = endTime;
            parameters["body"] = eventData.Description;
            
            if (!string.IsNullOrEmpty(eventData.Location))
            {
                parameters["location"] = eventData.Location;
            }

            return $"https://outlook.live.com/calendar/0/deeplink/compose?{parameters}";
        }

        private string EscapeICalText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text
                .Replace("\\", "\\\\")
                .Replace(",", "\\,")
                .Replace(";", "\\;")
                .Replace("\n", "\\n")
                .Replace("\r", "");
        }
    }
}