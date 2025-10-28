namespace BookingSystem.API.Services
{
    public interface ICalendarService
    {
        Task<string> GenerateICalEventAsync(CalendarEventData eventData);
        Task<byte[]> GenerateICalFileAsync(CalendarEventData eventData);
        string GenerateGoogleCalendarUrl(CalendarEventData eventData);
        string GenerateOutlookCalendarUrl(CalendarEventData eventData);
    }

    public class CalendarEventData
    {
        public string EventId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public string Location { get; set; } = string.Empty;
        public string Attendee { get; set; } = string.Empty;
        public string Organizer { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }
}