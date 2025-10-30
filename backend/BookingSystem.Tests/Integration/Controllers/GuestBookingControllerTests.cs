using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.Tests.Integration.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace BookingSystem.Tests.Integration.Controllers
{
    public class GuestBookingControllerTests : IntegrationTestBase
    {
        public GuestBookingControllerTests(Setup.CustomWebApplicationFactory factory)
            : base(factory) { }

        [Fact]
        public async Task CreateBooking_ValidRequest_ReturnsSuccess()
        {
            CleanDatabase();

            var userId = Guid.NewGuid().ToString();
            var user = new User
            {
                Id = userId,
                UserName = "testprovider@test.com",
                NormalizedUserName = "TESTPROVIDER@TEST.COM",
                Email = "testprovider@test.com",
                NormalizedEmail = "TESTPROVIDER@TEST.COM",
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "Provider",
                Role = UserRole.ServiceProvider,
                IsActive = true
            };
            DbContext.Users.Add(user);

            var providerId = Guid.NewGuid().ToString();
            var provider = new ServiceProvider
            {
                Id = providerId,
                UserId = userId,
                BusinessName = "Test Business",
                Description = "Test Description",
                City = "Budapest",
                Address = "Test St 1",
                Phone = "+36123456789",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt.",
                Category = "egeszsegugyi_rendeles",
                IsApproved = true
            };
            DbContext.ServiceProviders.Add(provider);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = providerId,
                Name = "Test Service",
                Description = "Test Service Description",
                Duration = 60,
                Price = 10000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var workingHours = new WorkingHours
            {
                Id = Guid.NewGuid().ToString(),
                ServiceProviderId = providerId,
                DayOfWeek = 1,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                IsActive = true
            };
            DbContext.WorkingHours.Add(workingHours);
            await DbContext.SaveChangesAsync();

            var nextMonday = GetNextMonday();
            var bookingRequest = new GuestBookingRequestDto
            {
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                CustomerPhone = "+36201234567",
                ServiceId = serviceId,
                AppointmentDate = nextMonday,
                StartTime = "10:00",
                Notes = "Test booking"
            };

            var response = await Client.PostAsJsonAsync("/api/guest/booking", bookingRequest);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<GuestBookingDto>>();
            result.Should().NotBeNull();
            result!.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.CustomerName.Should().Be("John Doe");
            result.Data.Status.Should().Be(BookingStatus.Pending);

            var booking = await DbContext.GuestBookings.FindAsync(result.Data.Id);
            booking.Should().NotBeNull();
        }

        [Fact]
        public async Task CreateBooking_OutsideWorkingHours_ReturnsBadRequest()
        {
            CleanDatabase();

            var userId = Guid.NewGuid().ToString();
            var user = new User
            {
                Id = userId,
                UserName = "provider@test.com",
                NormalizedUserName = "PROVIDER@TEST.COM",
                Email = "provider@test.com",
                NormalizedEmail = "PROVIDER@TEST.COM",
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "Provider",
                Role = UserRole.ServiceProvider,
                IsActive = true
            };
            DbContext.Users.Add(user);

            var providerId = Guid.NewGuid().ToString();
            var provider = new ServiceProvider
            {
                Id = providerId,
                UserId = userId,
                BusinessName = "Test Business",
                City = "Budapest",
                Address = "Test St 1",
                Phone = "+36123456789",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt.",
                IsApproved = true
            };
            DbContext.ServiceProviders.Add(provider);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = providerId,
                Name = "Test Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var workingHours = new WorkingHours
            {
                Id = Guid.NewGuid().ToString(),
                ServiceProviderId = providerId,
                DayOfWeek = 1,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                IsActive = true
            };
            DbContext.WorkingHours.Add(workingHours);
            await DbContext.SaveChangesAsync();

            var nextMonday = GetNextMonday();
            var bookingRequest = new GuestBookingRequestDto
            {
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                ServiceId = serviceId,
                AppointmentDate = nextMonday,
                StartTime = "20:00",
                Notes = "Test booking"
            };

            var response = await Client.PostAsJsonAsync("/api/guest/booking", bookingRequest);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateBooking_ConflictingSlot_ReturnsBadRequest()
        {
            CleanDatabase();

            var userId = Guid.NewGuid().ToString();
            var user = new User
            {
                Id = userId,
                UserName = "provider2@test.com",
                NormalizedUserName = "PROVIDER2@TEST.COM",
                Email = "provider2@test.com",
                NormalizedEmail = "PROVIDER2@TEST.COM",
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "Provider",
                Role = UserRole.ServiceProvider,
                IsActive = true
            };
            DbContext.Users.Add(user);

            var providerId = Guid.NewGuid().ToString();
            var provider = new ServiceProvider
            {
                Id = providerId,
                UserId = userId,
                BusinessName = "Test Business",
                City = "Budapest",
                Address = "Test St 1",
                Phone = "+36123456789",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt.",
                IsApproved = true
            };
            DbContext.ServiceProviders.Add(provider);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = providerId,
                Name = "Test Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var workingHours = new WorkingHours
            {
                Id = Guid.NewGuid().ToString(),
                ServiceProviderId = providerId,
                DayOfWeek = 1,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                IsActive = true
            };
            DbContext.WorkingHours.Add(workingHours);

            var nextMonday = GetNextMonday();
            var existingBooking = new GuestBooking
            {
                Id = Guid.NewGuid().ToString(),
                CustomerName = "Existing Customer",
                CustomerEmail = "existing@test.com",
                ServiceId = serviceId,
                AppointmentDate = nextMonday,
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 0, 0),
                Status = BookingStatus.Confirmed
            };
            DbContext.GuestBookings.Add(existingBooking);
            await DbContext.SaveChangesAsync();

            var bookingRequest = new GuestBookingRequestDto
            {
                CustomerName = "New Customer",
                CustomerEmail = "new@example.com",
                ServiceId = serviceId,
                AppointmentDate = nextMonday,
                StartTime = "10:00",
                Notes = "Test booking"
            };

            var response = await Client.PostAsJsonAsync("/api/guest/booking", bookingRequest);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateBooking_InactiveService_ReturnsBadRequest()
        {
            CleanDatabase();

            var userId = Guid.NewGuid().ToString();
            var user = new User
            {
                Id = userId,
                UserName = "provider3@test.com",
                NormalizedUserName = "PROVIDER3@TEST.COM",
                Email = "provider3@test.com",
                NormalizedEmail = "PROVIDER3@TEST.COM",
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "Provider",
                Role = UserRole.ServiceProvider,
                IsActive = true
            };
            DbContext.Users.Add(user);

            var providerId = Guid.NewGuid().ToString();
            var provider = new ServiceProvider
            {
                Id = providerId,
                UserId = userId,
                BusinessName = "Test Business",
                City = "Budapest",
                Address = "Test St 1",
                Phone = "+36123456789",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt.",
                IsApproved = true
            };
            DbContext.ServiceProviders.Add(provider);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = providerId,
                Name = "Inactive Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = false
            };
            DbContext.Services.Add(service);
            await DbContext.SaveChangesAsync();

            var nextMonday = GetNextMonday();
            var bookingRequest = new GuestBookingRequestDto
            {
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                ServiceId = serviceId,
                AppointmentDate = nextMonday,
                StartTime = "10:00"
            };

            var response = await Client.PostAsJsonAsync("/api/guest/booking", bookingRequest);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetAvailableSlots_ReturnsCorrectSlots()
        {
            CleanDatabase();

            var userId = Guid.NewGuid().ToString();
            var user = new User
            {
                Id = userId,
                UserName = "provider4@test.com",
                NormalizedUserName = "PROVIDER4@TEST.COM",
                Email = "provider4@test.com",
                NormalizedEmail = "PROVIDER4@TEST.COM",
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "Provider",
                Role = UserRole.ServiceProvider,
                IsActive = true
            };
            DbContext.Users.Add(user);

            var providerId = Guid.NewGuid().ToString();
            var provider = new ServiceProvider
            {
                Id = providerId,
                UserId = userId,
                BusinessName = "Test Business",
                City = "Budapest",
                Address = "Test St 1",
                Phone = "+36123456789",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt.",
                IsApproved = true
            };
            DbContext.ServiceProviders.Add(provider);

            var serviceId = Guid.NewGuid().ToString();
            var service = new Service
            {
                Id = serviceId,
                ServiceProviderId = providerId,
                Name = "Test Service",
                Duration = 60,
                Price = 5000m,
                Category = "egeszsegugyi_rendeles",
                IsActive = true
            };
            DbContext.Services.Add(service);

            var workingHours = new WorkingHours
            {
                Id = Guid.NewGuid().ToString(),
                ServiceProviderId = providerId,
                DayOfWeek = 1,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(12, 0, 0),
                IsActive = true
            };
            DbContext.WorkingHours.Add(workingHours);
            await DbContext.SaveChangesAsync();

            var nextMonday = GetNextMonday();

            var response = await Client.GetAsync(
                $"/api/guest/booking/services/{serviceId}/available-slots?date={nextMonday:yyyy-MM-dd}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<List<TimeSlotDto>>>();
            result.Should().NotBeNull();
            result!.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Count.Should().BeGreaterThan(0);
        }

        private DateTime GetNextMonday()
        {
            var today = DateTime.Today;
            var daysUntilMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
            return today.AddDays(daysUntilMonday == 0 ? 7 : daysUntilMonday);
        }
    }
}
