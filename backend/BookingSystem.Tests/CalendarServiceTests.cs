using BookingSystem.API.Services;
using FluentAssertions;
using Xunit;

namespace BookingSystem.Tests
{

    public class CalendarServiceTests
    {
        private readonly CalendarService _service;

        public CalendarServiceTests()
        {
            _service = new CalendarService();
        }

        [Fact]
        public async Task GenerateICalEvent_ShouldGenerateValidFormat()
        {
            var eventData = new CalendarEventData
            {
                EventId = "TEST123",
                Title = "Test Appointment",
                Description = "Test Description",
                StartDateTime = new DateTime(2025, 12, 25, 10, 0, 0, DateTimeKind.Utc),
                EndDateTime = new DateTime(2025, 12, 25, 11, 0, 0, DateTimeKind.Utc)
            };

            var result = await _service.GenerateICalEventAsync(eventData);

            result.Should().NotBeNullOrEmpty();
            result.Should().Contain("BEGIN:VCALENDAR");
            result.Should().Contain("VERSION:2.0");
            result.Should().Contain("BEGIN:VEVENT");
            result.Should().Contain("END:VEVENT");
            result.Should().Contain("END:VCALENDAR");
        }

        [Fact]
        public void GenerateGoogleCalendarUrl_ShouldIncludeRequiredParameters()
        {
            var eventData = new CalendarEventData
            {
                EventId = "GOOGLE123",
                Title = "Google Test",
                Description = "Google Description",
                Location = "Test Location",
                StartDateTime = new DateTime(2025, 12, 25, 10, 0, 0, DateTimeKind.Utc),
                EndDateTime = new DateTime(2025, 12, 25, 11, 0, 0, DateTimeKind.Utc)
            };

            var result = _service.GenerateGoogleCalendarUrl(eventData);

            result.Should().StartWith("https://calendar.google.com/calendar/render?");
            result.Should().Contain("action=TEMPLATE");
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(120)]
        public async Task GenerateICalFile_ShouldHandleDifferentDurations(int durationMinutes)
        {
            var startTime = DateTime.UtcNow;
            var eventData = new CalendarEventData
            {
                EventId = $"TEST-{durationMinutes}",
                Title = "Duration Test",
                Description = "Testing different durations",
                StartDateTime = startTime,
                EndDateTime = startTime.AddMinutes(durationMinutes)
            };

            var result = await _service.GenerateICalFileAsync(eventData);

            result.Should().NotBeNull();
            result.Length.Should().BeGreaterThan(0);
        }
    }
}
