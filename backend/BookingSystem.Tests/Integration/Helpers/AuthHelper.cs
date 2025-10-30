using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using System.Net.Http.Json;

namespace BookingSystem.Tests.Integration.Helpers
{
    public static class AuthHelper
    {
        public static async Task<(string token, UserDto user)> RegisterServiceProviderAsync(
            HttpClient client,
            string email = "provider@test.com",
            string password = "TestPassword123!",
            string firstName = "Test",
            string lastName = "Provider",
            string companyName = "Test Company")
        {
            var registerDto = new RegisterRequestDto
            {
                Email = email,
                Password = password,
                FirstName = firstName,
                LastName = lastName,
                Role = UserRole.ServiceProvider,
                CompanyName = companyName,
                CompanyCity = "Budapest",
                CompanyAddress = "Test Street 1",
                CompanyPhone = "+36123456789",
                CompanyCategory = "egeszsegugyi_rendeles",
                TaxNumber = "12345678-1-23",
                LegalForm = "Bt."
            };

            var response = await client.PostAsJsonAsync("/api/auth/register", registerDto);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AuthResponseDto>>();
            return (result!.Data.Token, result.Data.User);
        }

        public static async Task<(string token, UserDto user)> RegisterAdminAsync(
            HttpClient client,
            string email = "admin@test.com",
            string password = "AdminPassword123!",
            string firstName = "Test",
            string lastName = "Admin")
        {
            var registerDto = new RegisterRequestDto
            {
                Email = email,
                Password = password,
                FirstName = firstName,
                LastName = lastName,
                Role = UserRole.TeamMember
            };

            var response = await client.PostAsJsonAsync("/api/auth/register", registerDto);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AuthResponseDto>>();
            return (result!.Data.Token, result.Data.User);
        }

        public static async Task<string> LoginAsync(
            HttpClient client,
            string email,
            string password)
        {
            var loginDto = new LoginRequestDto
            {
                Email = email,
                Password = password
            };

            var response = await client.PostAsJsonAsync("/api/auth/login", loginDto);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AuthResponseDto>>();
            return result!.Data.Token;
        }
    }
}
