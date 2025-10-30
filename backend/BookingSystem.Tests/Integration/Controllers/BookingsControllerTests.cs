using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.Tests.Integration.Helpers;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace BookingSystem.Tests.Integration.Controllers
{
    public class BookingsControllerTests : IntegrationTestBase
    {
        public BookingsControllerTests(Setup.CustomWebApplicationFactory factory)
            : base(factory) { }

        [Fact]
        public async Task ConfirmBooking_ValidRequest_UpdatesStatus()
        {
            CleanDatabase();

            var email = "bookingprovider@test.com";
            var (token, user) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email, "TestPassword123!", "Booking", "Provider", "Booking Test Company");

            var provider = DbContext.ServiceProviders.First(p => p.UserId == user.Id);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = provider.Id,
                Name = "Test Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var bookingId = Guid.NewGuid().ToString();
            var booking = new GuestBooking
            {
                Id = bookingId,
                CustomerName = "Test Customer",
                CustomerEmail = "customer@test.com",
                ServiceId = serviceId,
                AppointmentDate = DateTime.Today.AddDays(7),
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 0, 0),
                Status = BookingStatus.Pending,
                BookedPrice = 5000m
            };
            DbContext.GuestBookings.Add(booking);
            await DbContext.SaveChangesAsync();

            SetAuthToken(token);

            var response = await Client.PostAsync($"/api/bookings/{bookingId}/confirm", null);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var updatedBooking = await DbContext.GuestBookings.FindAsync(bookingId);
            updatedBooking.Should().NotBeNull();
            updatedBooking!.Status.Should().Be(BookingStatus.Confirmed);
            updatedBooking.AssignedToUserId.Should().Be(user.Id);
        }

        [Fact]
        public async Task RejectBooking_WithReason_UpdatesStatus()
        {
            CleanDatabase();

            var email = "rejectprovider@test.com";
            var (token, user) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email, "TestPassword123!", "Reject", "Provider", "Reject Test Company");

            var provider = DbContext.ServiceProviders.First(p => p.UserId == user.Id);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = provider.Id,
                Name = "Test Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var bookingId = Guid.NewGuid().ToString();
            var booking = new GuestBooking
            {
                Id = bookingId,
                CustomerName = "Test Customer",
                CustomerEmail = "customer@test.com",
                ServiceId = serviceId,
                AppointmentDate = DateTime.Today.AddDays(7),
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 0, 0),
                Status = BookingStatus.Pending,
                BookedPrice = 5000m
            };
            DbContext.GuestBookings.Add(booking);
            await DbContext.SaveChangesAsync();

            SetAuthToken(token);

            var rejectDto = new RejectBookingDto
            {
                Reason = "Unfortunately, I am not available at this time."
            };

            var response = await Client.PostAsJsonAsync($"/api/bookings/{bookingId}/reject", rejectDto);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var updatedBooking = await DbContext.GuestBookings.FindAsync(bookingId);
            updatedBooking.Should().NotBeNull();
            updatedBooking!.Status.Should().Be(BookingStatus.Rejected);
            updatedBooking.RejectionReason.Should().Be("Unfortunately, I am not available at this time.");
        }

        [Fact]
        public async Task CancelBooking_ValidRequest_UpdatesStatus()
        {
            CleanDatabase();

            var email = "cancelprovider@test.com";
            var (token, user) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email, "TestPassword123!", "Cancel", "Provider", "Cancel Test Company");

            var provider = DbContext.ServiceProviders.First(p => p.UserId == user.Id);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = provider.Id,
                Name = "Test Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var bookingId = Guid.NewGuid().ToString();
            var booking = new GuestBooking
            {
                Id = bookingId,
                CustomerName = "Test Customer",
                CustomerEmail = "customer@test.com",
                ServiceId = serviceId,
                AppointmentDate = DateTime.Today.AddDays(7),
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 0, 0),
                Status = BookingStatus.Confirmed,
                AssignedToUserId = user.Id,
                BookedPrice = 5000m
            };
            DbContext.GuestBookings.Add(booking);
            await DbContext.SaveChangesAsync();

            SetAuthToken(token);

            var cancelDto = new CancelBookingDto
            {
                Reason = "Emergency situation"
            };

            var response = await Client.PostAsJsonAsync($"/api/bookings/{bookingId}/cancel", cancelDto);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var updatedBooking = await DbContext.GuestBookings.FindAsync(bookingId);
            updatedBooking.Should().NotBeNull();
            updatedBooking!.Status.Should().Be(BookingStatus.Cancelled);
            updatedBooking.CancellationReason.Should().Be("Emergency situation");
        }

        [Fact]
        public async Task GetMyBookings_ReturnsOnlyProviderBookings()
        {
            CleanDatabase();

            var email1 = "provider1@test.com";
            var (token1, user1) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email1, "TestPassword123!", "Provider", "One", "Company One");
            var provider1 = DbContext.ServiceProviders.First(p => p.UserId == user1.Id);

            var email2 = "provider2@test.com";
            var (token2, user2) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email2, "TestPassword123!", "Provider", "Two", "Company Two");
            var provider2 = DbContext.ServiceProviders.First(p => p.UserId == user2.Id);

            var service1Id = Guid.NewGuid().ToString();
            var service1 = new Service
            {
                Id = service1Id,
                ServiceProviderId = provider1.Id,
                Name = "Service 1",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service1);

            var service2Id = Guid.NewGuid().ToString();
            var service2 = new Service
            {
                Id = service2Id,
                ServiceProviderId = provider2.Id,
                Name = "Service 2",
                Duration = 60,
                Price = 6000m,
                Category = "szepsegipar",
                IsActive = true
            };
            DbContext.Services.Add(service2);

            var booking1 = new GuestBooking
            {
                Id = Guid.NewGuid().ToString(),
                CustomerName = "Customer 1",
                CustomerEmail = "customer1@test.com",
                ServiceId = service1Id,
                AppointmentDate = DateTime.Today.AddDays(7),
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 0, 0),
                Status = BookingStatus.Pending,
                BookedPrice = 5000m
            };
            DbContext.GuestBookings.Add(booking1);

            var booking2 = new GuestBooking
            {
                Id = Guid.NewGuid().ToString(),
                CustomerName = "Customer 2",
                CustomerEmail = "customer2@test.com",
                ServiceId = service2Id,
                AppointmentDate = DateTime.Today.AddDays(8),
                StartTime = new TimeSpan(14, 0, 0),
                EndTime = new TimeSpan(15, 0, 0),
                Status = BookingStatus.Confirmed,
                AssignedToUserId = user2.Id,
                BookedPrice = 6000m
            };
            DbContext.GuestBookings.Add(booking2);

            await DbContext.SaveChangesAsync();

            SetAuthToken(token1);

            var response = await Client.GetAsync("/api/bookings");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<PaginatedResponseDto<GuestBookingDto>>>();
            result.Should().NotBeNull();
            result!.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.TotalCount.Should().Be(1);
            result.Data.Data.Should().HaveCount(1);
            result.Data.Data.First().Service!.Name.Should().Be("Service 1");
        }
    }
}
