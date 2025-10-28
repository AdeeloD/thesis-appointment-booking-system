using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IEmailService _emailService;

        public AdminController(BookingSystemContext context, UserManager<User> userManager, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        [HttpPost("create-admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> CreateAdmin()
        {
            try
            {
                var adminEmail = "admin@bookingsystem.com";
                var existingAdmin = await _userManager.FindByEmailAsync(adminEmail);
                
                if (existingAdmin != null)
                {
                    return BadRequest(ApiResponseDto<string>.ErrorResponse("Admin user already exists"));
                }

                var adminUser = new User
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Admin",
                    LastName = "User",
                    Role = UserRole.Admin,
                    IsActive = true,
                    EmailConfirmed = true
                };
                
                var result = await _userManager.CreateAsync(adminUser, "Admin123!");
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(adminUser, "Admin");
                    return Ok(ApiResponseDto<string>.SuccessResponse("Admin user created successfully"));
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to create admin: {errors}"));
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("pending-providers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<List<ServiceProviderDto>>>> GetPendingProviders()
        {
            try
            {
                var pendingProviders = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Where(sp => !sp.IsApproved)
                    .Select(sp => new ServiceProviderDto
                    {
                        Id = sp.Id,
                        UserId = sp.UserId,
                        BusinessName = sp.BusinessName,
                        Description = sp.Description,
                        City = sp.City,
                        Address = sp.Address,
                        Phone = sp.Phone,
                        Website = sp.Website,
                        Category = sp.Category,
                        TaxNumber = sp.TaxNumber,
                        LegalForm = sp.LegalForm,
                        IsApproved = sp.IsApproved,
                        CreatedAt = sp.CreatedAt,
                        UpdatedAt = sp.UpdatedAt,
                        UserEmail = sp.Owner.Email ?? "",
                        UserFirstName = sp.Owner.FirstName,
                        UserLastName = sp.Owner.LastName
                    })
                    .ToListAsync();

                return Ok(ApiResponseDto<List<ServiceProviderDto>>.SuccessResponse(pendingProviders));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<ServiceProviderDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("approved-providers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<List<ServiceProviderDto>>>> GetApprovedProviders()
        {
            try
            {
                var approvedProviders = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Where(sp => sp.IsApproved)
                    .Select(sp => new ServiceProviderDto
                    {
                        Id = sp.Id,
                        UserId = sp.UserId,
                        BusinessName = sp.BusinessName,
                        Description = sp.Description,
                        City = sp.City,
                        Address = sp.Address,
                        Phone = sp.Phone,
                        Website = sp.Website,
                        Category = sp.Category,
                        TaxNumber = sp.TaxNumber,
                        LegalForm = sp.LegalForm,
                        IsApproved = sp.IsApproved,
                        CreatedAt = sp.CreatedAt,
                        UpdatedAt = sp.UpdatedAt,
                        UserEmail = sp.Owner.Email ?? "",
                        UserFirstName = sp.Owner.FirstName,
                        UserLastName = sp.Owner.LastName
                    })
                    .ToListAsync();

                return Ok(ApiResponseDto<List<ServiceProviderDto>>.SuccessResponse(approvedProviders));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<ServiceProviderDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("provider-details/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> GetProviderDetails(string id)
        {
            try
            {
                var provider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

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

        [HttpGet("team-member-details/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<TeamMemberDto>>> GetTeamMemberDetails(string id)
        {
            try
            {
                var teamMember = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("Team member not found"));
                }

                var dto = new TeamMemberDto
                {
                    Id = teamMember.Id,
                    Email = teamMember.Email ?? "",
                    FirstName = teamMember.FirstName,
                    LastName = teamMember.LastName,
                    ServiceProviderId = teamMember.ServiceProviderId ?? "",
                    ServiceProviderName = teamMember.ServiceProvider?.BusinessName ?? "",
                    InvitedAt = teamMember.InvitedAt,
                    JoinedAt = teamMember.JoinedAt,
                    IsActive = teamMember.IsActive,
                    IsInvitationAccepted = teamMember.IsInvitationAccepted,
                    CreatedAt = teamMember.CreatedAt,
                    UpdatedAt = teamMember.UpdatedAt
                };

                return Ok(ApiResponseDto<TeamMemberDto>.SuccessResponse(dto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("approve-provider/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> ApproveProvider(string id)
        {
            try
            {
                var provider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (provider == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Service provider not found"));
                }

                provider.IsApproved = true;

                provider.Owner.EmailConfirmed = true;

                await _context.SaveChangesAsync();

                _ = Task.Run(async () =>
                {
                    await _emailService.SendServiceProviderApprovalAsync(
                        provider.Owner.Email ?? "",
                        $"{provider.Owner.FirstName} {provider.Owner.LastName}",
                        provider.BusinessName,
                        true
                    );
                });

                return Ok(ApiResponseDto<string>.SuccessResponse("Service provider approved successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("reject-provider/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> RejectProvider(string id)
        {
            try
            {
                var provider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (provider == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Service provider not found"));
                }

                var ownerEmail = provider.Owner.Email ?? "";
                var ownerName = $"{provider.Owner.FirstName} {provider.Owner.LastName}";
                var businessName = provider.BusinessName;
                var ownerId = provider.UserId;

                _context.ServiceProviders.Remove(provider);
                await _context.SaveChangesAsync();

                var owner = await _userManager.FindByIdAsync(ownerId);
                if (owner != null)
                {
                    await _userManager.DeleteAsync(owner);
                }

                _ = Task.Run(async () =>
                {
                    await _emailService.SendServiceProviderApprovalAsync(
                        ownerEmail,
                        ownerName,
                        businessName,
                        false
                    );
                });

                return Ok(ApiResponseDto<string>.SuccessResponse("Service provider and user account deleted"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResponseDto<UserDto>>>> GetUsers(
            int page = 1,
            int pageSize = 10,
            string? role = null,
            bool? hasServiceProvider = null,
            bool? pendingApproval = null)
        {
            try
            {
                var query = _context.Users
                    .Include(u => u.ServiceProvider)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(role))
                {
                    if (Enum.TryParse<UserRole>(role, out var userRole))
                    {
                        query = query.Where(u => u.Role == userRole);
                    }
                }

                if (hasServiceProvider.HasValue)
                {
                    if (hasServiceProvider.Value)
                    {
                        query = query.Where(u => u.ServiceProvider != null);
                    }
                    else
                    {
                        query = query.Where(u => u.ServiceProvider == null);
                    }
                }

                if (pendingApproval.HasValue && pendingApproval.Value)
                {
                    query = query.Where(u => u.ServiceProvider != null && !u.ServiceProvider.IsApproved);
                }

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                var users = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(u => new UserDto
                    {
                        Id = u.Id,
                        Email = u.Email ?? "",
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                        Role = u.Role,
                        IsActive = u.IsActive,
                        IsApproved = u.ServiceProvider != null ? u.ServiceProvider.IsApproved : true,
                        CreatedAt = u.CreatedAt,
                        UpdatedAt = u.UpdatedAt,
                        ServiceProvider = u.ServiceProvider != null ? new ServiceProviderDto
                        {
                            Id = u.ServiceProvider.Id,
                            UserId = u.ServiceProvider.UserId,
                            BusinessName = u.ServiceProvider.BusinessName,
                            Description = u.ServiceProvider.Description,
                            Address = u.ServiceProvider.Address,
                            Phone = u.ServiceProvider.Phone,
                            Website = u.ServiceProvider.Website,
                            IsApproved = u.ServiceProvider.IsApproved,
                            CreatedAt = u.ServiceProvider.CreatedAt,
                            UpdatedAt = u.ServiceProvider.UpdatedAt
                        } : null
                    })
                    .ToListAsync();

                var paginatedResponse = new PaginatedResponseDto<UserDto>
                {
                    Data = users,
                    TotalCount = totalCount,
                    TotalPages = totalPages,
                    PageNumber = page,
                    PageSize = pageSize
                };

                return Ok(ApiResponseDto<PaginatedResponseDto<UserDto>>.SuccessResponse(paginatedResponse));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<PaginatedResponseDto<UserDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("stats")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<AdminStatsDto>>> GetStats()
        {
            try
            {
                var now = DateTime.UtcNow;
                var startOfThisMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var startOfLastMonth = startOfThisMonth.AddMonths(-1);
                var endOfLastMonth = startOfThisMonth.AddDays(-1);

                var totalUsers = await _context.Users.CountAsync();
                var totalProviders = await _context.ServiceProviders.CountAsync();
                var totalBookings = await _context.GuestBookings.CountAsync();
                var pendingApprovals = await _context.ServiceProviders.CountAsync(sp => !sp.IsApproved);
                var totalServices = await _context.Services.CountAsync();

                var bookingsThisMonth = await _context.GuestBookings.CountAsync(gb => gb.CreatedAt >= startOfThisMonth);
                var bookingsLastMonth = await _context.GuestBookings.CountAsync(gb => gb.CreatedAt >= startOfLastMonth && gb.CreatedAt <= endOfLastMonth);
                var newUsersThisMonth = await _context.Users.CountAsync(u => u.CreatedAt >= startOfThisMonth);
                var newProvidersThisMonth = await _context.ServiceProviders.CountAsync(sp => sp.CreatedAt >= startOfThisMonth);

                var stats = new AdminStatsDto
                {
                    TotalUsers = totalUsers,
                    TotalProviders = totalProviders,
                    TotalBookings = totalBookings,
                    PendingApprovals = pendingApprovals,
                    TotalServices = totalServices,
                    BookingsThisMonth = bookingsThisMonth,
                    BookingsLastMonth = bookingsLastMonth,
                    NewUsersThisMonth = newUsersThisMonth,
                    NewProvidersThisMonth = newProvidersThisMonth
                };

                return Ok(ApiResponseDto<AdminStatsDto>.SuccessResponse(stats));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<AdminStatsDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("create-custom-admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> CreateCustomAdmin([FromBody] CreateAdminRequestDto request)
        {
            try
            {
                var existingUser = await _userManager.FindByEmailAsync(request.Email);

                if (existingUser != null)
                {
                    return BadRequest(ApiResponseDto<string>.ErrorResponse("User with this email already exists"));
                }

                var adminUser = new User
                {
                    UserName = request.Email,
                    Email = request.Email,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Role = UserRole.Admin,
                    IsActive = true,
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(adminUser, request.Password);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(adminUser, "Admin");
                    return Ok(ApiResponseDto<string>.SuccessResponse("Custom admin user created successfully"));
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to create admin: {errors}"));
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("users/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> DeleteUser(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("User not found"));
                }

                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.UserId == userId);
                if (serviceProvider != null)
                {
                    _context.ServiceProviders.Remove(serviceProvider);
                    await _context.SaveChangesAsync();
                }

                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    return Ok(ApiResponseDto<string>.SuccessResponse("User deleted successfully"));
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to delete user: {errors}"));
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("delete-user/{email}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> DeleteUserByEmail(string email)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);

                if (user == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("User not found"));
                }

                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                if (serviceProvider != null)
                {
                    _context.ServiceProviders.Remove(serviceProvider);
                    await _context.SaveChangesAsync();
                }

                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    return Ok(ApiResponseDto<string>.SuccessResponse("User deleted successfully"));
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to delete user: {errors}"));
                }
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("send-email")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> SendEmail([FromBody] SendEmailRequestDto request)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(request.UserId);
                if (user == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("User not found"));
                }

                await _emailService.SendCustomEmailAsync(request.Email, request.Subject, request.Message);

                return Ok(ApiResponseDto<string>.SuccessResponse("Email sent successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("detailed-report")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> ExportDetailedReport()
        {
            try
            {
                var now = DateTime.UtcNow;
                var startOfThisMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

                var users = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .ToListAsync();

                var providers = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Include(sp => sp.Services)
                    .ToListAsync();

                var guestBookings = await _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .ToListAsync();

                var services = await _context.Services
                    .Include(s => s.ServiceProvider)
                    .ToListAsync();

                var csv = new StringBuilder();

                csv.AppendLine("RENDSZER ÖSSZEGZÉS");
                csv.AppendLine($"Generálás dátuma,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                csv.AppendLine($"Összes felhasználó,{users.Count}");
                csv.AppendLine($"Összes szolgáltató,{providers.Count}");
                csv.AppendLine($"Aktív szolgáltatók,{providers.Count(p => p.IsApproved)}");
                csv.AppendLine($"Összes szolgáltatás,{services.Count}");
                csv.AppendLine($"Összes foglalás,{guestBookings.Count}");
                csv.AppendLine($"Ez havi foglalások,{guestBookings.Count(gb => gb.CreatedAt >= startOfThisMonth)}");
                csv.AppendLine();

                csv.AppendLine("FELHASZNÁLÓK");
                csv.AppendLine("ID,E-mail,Név,Szerep,Státusz,Regisztráció,Szolgáltató");
                foreach (var user in users)
                {
                    var hasProvider = user.ServiceProvider != null ? "Igen" : "Nem";
                    csv.AppendLine($"{user.Id},{user.Email},{user.FirstName} {user.LastName},{user.Role},{(user.IsActive ? "Aktív" : "Inaktív")},{user.CreatedAt:yyyy-MM-dd},{hasProvider}");
                }
                csv.AppendLine();

                csv.AppendLine("SZOLGÁLTATÓK");
                csv.AppendLine("ID,Vállalkozás neve,Felhasználó,E-mail,Státusz,Szolgáltatások száma,Regisztráció");
                foreach (var provider in providers)
                {
                    csv.AppendLine($"{provider.Id},{provider.BusinessName},{provider.Owner.FirstName} {provider.Owner.LastName},{provider.Owner.Email},{(provider.IsApproved ? "Jóváhagyva" : "Jóváhagyásra vár")},{provider.Services?.Count ?? 0},{provider.CreatedAt:yyyy-MM-dd}");
                }
                csv.AppendLine();

                csv.AppendLine("SZOLGÁLTATÁSOK");
                csv.AppendLine("ID,Név,Szolgáltató,Ár,Időtartam (perc),Aktív,Létrehozás");
                foreach (var service in services)
                {
                    csv.AppendLine($"{service.Id},{service.Name},{service.ServiceProvider.BusinessName},{service.Price},{service.Duration},{(service.IsActive ? "Igen" : "Nem")},{service.CreatedAt:yyyy-MM-dd}");
                }
                csv.AppendLine();

                csv.AppendLine("FOGLALÁSOK");
                csv.AppendLine("ID,Név,E-mail,Telefon,Szolgáltatás,Szolgáltató,Dátum,Időpont,Státusz,Ár,Létrehozás");
                foreach (var guestBooking in guestBookings)
                {
                    var totalAmount = guestBooking.Service?.Price ?? 0;
                    var serviceName = guestBooking.Service?.Name ?? "N/A";
                    var businessName = guestBooking.Service?.ServiceProvider?.BusinessName ?? "N/A";
                    csv.AppendLine($"{guestBooking.Id},{guestBooking.CustomerName},{guestBooking.CustomerEmail},{guestBooking.CustomerPhone},{serviceName},{businessName},{guestBooking.AppointmentDate:yyyy-MM-dd},{guestBooking.StartTime}-{guestBooking.EndTime},{guestBooking.Status},{totalAmount},{guestBooking.CreatedAt:yyyy-MM-dd}");
                }

                var csvBytes = Encoding.UTF8.GetBytes(csv.ToString());
                var fileName = $"bookingsystem-detailed-report-{DateTime.Now:yyyy-MM-dd}.csv";

                return File(csvBytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }
    }
}