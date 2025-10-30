using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.Tests.Integration.Helpers;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace BookingSystem.Tests.Integration.Controllers
{
    public class AuthControllerTests : IntegrationTestBase
    {
        public AuthControllerTests(Setup.CustomWebApplicationFactory factory)
            : base(factory) { }

        [Fact]
        public async Task Register_ServiceProvider_CreatesUserAndProfile()
        {
            CleanDatabase();

            var registerDto = new RegisterRequestDto
            {
                Email = "newprovider@test.com",
                Password = "TestPassword123!",
                FirstName = "New",
                LastName = "Provider",
                Role = UserRole.ServiceProvider,
                CompanyName = "New Test Company",
                CompanyCity = "Budapest",
                CompanyAddress = "New Street 1",
                CompanyPhone = "+36123456789",
                CompanyCategory = "egeszsegugyi_rendeles",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt."
            };

            var response = await Client.PostAsJsonAsync("/api/auth/register", registerDto);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"Registration failed with {response.StatusCode}: {errorContent}");
            }
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AuthResponseDto>>();
            result.Should().NotBeNull();
            result!.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Token.Should().NotBeNullOrEmpty();
            result.Data.User.Email.Should().Be("newprovider@test.com");
            result.Data.User.Role.Should().Be(UserRole.ServiceProvider);

            var user = DbContext.Users.FirstOrDefault(u => u.Email == "newprovider@test.com");
            user.Should().NotBeNull();
            user!.FirstName.Should().Be("New");
            user.LastName.Should().Be("Provider");

            var provider = DbContext.ServiceProviders.FirstOrDefault(p => p.UserId == user.Id);
            provider.Should().NotBeNull();
            provider!.BusinessName.Should().Be("New Test Company");
            provider.IsApproved.Should().BeFalse();
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsToken()
        {
            CleanDatabase();

            var email = "logintest@test.com";
            var password = "TestPassword123!";
            var (token, user) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email, password, "Login", "Test", "Test Company");

            ClearAuthToken();

            var loginDto = new LoginRequestDto
            {
                Email = email,
                Password = password
            };

            var response = await Client.PostAsJsonAsync("/api/auth/login", loginDto);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AuthResponseDto>>();
            result.Should().NotBeNull();
            result!.Success.Should().BeTrue();
            result.Data.Token.Should().NotBeNullOrEmpty();
            result.Data.User.Email.Should().Be(email);
        }

        [Fact]
        public async Task Login_InvalidCredentials_ReturnsUnauthorized()
        {
            CleanDatabase();

            var loginDto = new LoginRequestDto
            {
                Email = "nonexistent@test.com",
                Password = "WrongPassword1234!"
            };

            var response = await Client.PostAsJsonAsync("/api/auth/login", loginDto);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task GetCurrentUser_WithValidToken_ReturnsUserData()
        {
            CleanDatabase();

            var email = "currentuser@test.com";
            var (token, user) = await AuthHelper.RegisterServiceProviderAsync(
                Client, email, "TestPassword123!", "Current", "User", "Current Test Company");

            SetAuthToken(token);

            var response = await Client.GetAsync("/api/auth/me");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<UserDto>>();
            result.Should().NotBeNull();
            result!.Success.Should().BeTrue();
            result.Data.Should().NotBeNull();
            result.Data.Email.Should().Be(email);
            result.Data.FirstName.Should().Be("Current");
            result.Data.LastName.Should().Be("User");
            result.Data.Role.Should().Be(UserRole.ServiceProvider);
        }
    }
}
