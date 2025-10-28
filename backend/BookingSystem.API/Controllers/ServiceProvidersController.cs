using AutoMapper;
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
    [Route("api/service-providers")]
    [Authorize]
    public class ServiceProvidersController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;

        public ServiceProvidersController(BookingSystemContext context, IMapper mapper, IEmailService emailService)
        {
            _context = context;
            _mapper = mapper;
            _emailService = emailService;
        }

        // Helper method to check if TeamMember has access to this provider
        private async Task<bool> CanAccessProvider(string providerId, string userId, string userRole)
        {
            if (userRole == "Admin")
                return true;

            if (userRole == "ServiceProvider")
            {
                var provider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.Id == providerId && sp.UserId == userId);
                return provider != null;
            }

            if (userRole == "TeamMember")
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId
                        && u.ServiceProviderId == providerId
                        && u.Role == Models.UserRole.TeamMember
                        && u.IsActive);
                return user != null;
            }

            return false;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponseDto<PaginatedResponseDto<ServiceProviderDto>>>> GetServiceProviders(
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 10,
            [FromQuery] bool approvedOnly = true)
        {
            try
            {
                var query = _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Include(sp => sp.Services)
                    .Include(sp => sp.WorkingHours)
                    .AsQueryable();

                if (approvedOnly)
                {
                    query = query.Where(sp => sp.IsApproved);
                }

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                var serviceProviders = await query
                    .OrderByDescending(sp => sp.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var serviceProviderDtos = _mapper.Map<List<ServiceProviderDto>>(serviceProviders);
                var paginatedResponse = PaginatedResponseDto<ServiceProviderDto>.Create(
                    serviceProviderDtos, totalCount, page, pageSize);

                return Ok(ApiResponseDto<PaginatedResponseDto<ServiceProviderDto>>.SuccessResponse(
                    paginatedResponse));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<PaginatedResponseDto<ServiceProviderDto>>.ErrorResponse(
                    ex.Message));
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> GetServiceProvider(string id)
        {
            try
            {
                var serviceProvider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Include(sp => sp.Services)
                    .Include(sp => sp.WorkingHours)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<ServiceProviderDto>.ErrorResponse("Service provider not found"));
                }

                var serviceProviderDto = _mapper.Map<ServiceProviderDto>(serviceProvider);
                return Ok(ApiResponseDto<ServiceProviderDto>.SuccessResponse(serviceProviderDto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> CreateServiceProvider(
            CreateServiceProviderDto createDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<ServiceProviderDto>.ErrorResponse("User not authenticated"));
                }

                // Check if user already has a service provider profile
                var existingProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.UserId == userId);

                if (existingProvider != null)
                {
                    return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(
                        "User already has a service provider profile"));
                }

                var serviceProvider = new Models.ServiceProvider
                {
                    UserId = userId,
                    BusinessName = createDto.BusinessName,
                    Description = createDto.Description,
                    Address = createDto.Address,
                    Phone = createDto.Phone,
                    Website = createDto.Website,
                    IsApproved = false
                };

                _context.ServiceProviders.Add(serviceProvider);
                await _context.SaveChangesAsync();

                var serviceProviderDto = _mapper.Map<ServiceProviderDto>(serviceProvider);
                return CreatedAtAction(nameof(GetServiceProvider), new { id = serviceProvider.Id },
                    ApiResponseDto<ServiceProviderDto>.SuccessResponse(serviceProviderDto, 
                        "Service provider created successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> UpdateServiceProvider(
            string id, UpdateServiceProviderDto updateDto)
        {
            try
            {
                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<ServiceProviderDto>.ErrorResponse("Service provider not found"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // TeamMembers cannot modify provider settings
                if (userRole == "TeamMember")
                {
                    return StatusCode(403, ApiResponseDto<ServiceProviderDto>.ErrorResponse(
                        "Team members do not have permission to modify provider settings"));
                }

                // Check authorization - only the owner or admin can update
                if (userRole != "Admin" && serviceProvider.UserId != userId)
                {
                    return Forbid();
                }

                // Update only provided fields
                if (!string.IsNullOrEmpty(updateDto.BusinessName))
                    serviceProvider.BusinessName = updateDto.BusinessName;
                if (updateDto.Description != null)
                    serviceProvider.Description = updateDto.Description;
                if (!string.IsNullOrEmpty(updateDto.Address))
                    serviceProvider.Address = updateDto.Address;
                if (!string.IsNullOrEmpty(updateDto.Phone))
                    serviceProvider.Phone = updateDto.Phone;
                if (updateDto.Website != null)
                    serviceProvider.Website = updateDto.Website;
                if (updateDto.Category != null)
                    serviceProvider.Category = updateDto.Category;

                await _context.SaveChangesAsync();

                var serviceProviderDto = _mapper.Map<ServiceProviderDto>(serviceProvider);
                return Ok(ApiResponseDto<ServiceProviderDto>.SuccessResponse(serviceProviderDto,
                    "Service provider updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> ApproveServiceProvider(string id)
        {
            try
            {
                var serviceProvider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<ServiceProviderDto>.ErrorResponse("Service provider not found"));
                }

                serviceProvider.IsApproved = true;
                await _context.SaveChangesAsync();

                // Send approval email
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (serviceProvider.Owner?.Email != null)
                        {
                            await _emailService.SendServiceProviderApprovalAsync(
                                serviceProvider.Owner.Email,
                                $"{serviceProvider.Owner.FirstName} {serviceProvider.Owner.LastName}",
                                serviceProvider.BusinessName,
                                true
                            );
                        }
                    }
                    catch (Exception emailEx)
                    {
                        // Log email error but don't fail the approval
                        Console.WriteLine($"Failed to send approval email: {emailEx.Message}");
                    }
                });

                var serviceProviderDto = _mapper.Map<ServiceProviderDto>(serviceProvider);
                return Ok(ApiResponseDto<ServiceProviderDto>.SuccessResponse(serviceProviderDto,
                    "Service provider approved successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<ServiceProviderDto>>> RejectServiceProvider(string id)
        {
            try
            {
                var serviceProvider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<ServiceProviderDto>.ErrorResponse("Service provider not found"));
                }

                serviceProvider.IsApproved = false;
                await _context.SaveChangesAsync();

                // Send rejection email
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (serviceProvider.Owner?.Email != null)
                        {
                            await _emailService.SendServiceProviderApprovalAsync(
                                serviceProvider.Owner.Email,
                                $"{serviceProvider.Owner.FirstName} {serviceProvider.Owner.LastName}",
                                serviceProvider.BusinessName,
                                false
                            );
                        }
                    }
                    catch (Exception emailEx)
                    {
                        // Log email error but don't fail the rejection
                        Console.WriteLine($"Failed to send rejection email: {emailEx.Message}");
                    }
                });

                var serviceProviderDto = _mapper.Map<ServiceProviderDto>(serviceProvider);
                return Ok(ApiResponseDto<ServiceProviderDto>.SuccessResponse(serviceProviderDto,
                    "Service provider rejected"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<ServiceProviderDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<object>>> DeleteServiceProvider(string id)
        {
            try
            {
                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse("Service provider not found"));
                }

                _context.ServiceProviders.Remove(serviceProvider);
                await _context.SaveChangesAsync();

                return Ok(ApiResponseDto<object>.SuccessResponse(new { }, 
                    "Service provider deleted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("{id}/bookings")]
        [Authorize(Roles = "ServiceProvider,Admin,TeamMember")]
        public async Task<ActionResult<ApiResponseDto<PaginatedResponseDto<GuestBookingDto>>>> GetProviderBookings(
            string id, int page = 1, int pageSize = 10)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check if user has access to this provider's bookings
                if (!await CanAccessProvider(id, userId!, userRole!))
                {
                    return Forbid();
                }

                var query = _context.GuestBookings
                    .Include(gb => gb.Service)
                        .ThenInclude(s => s.ServiceProvider)
                    .Where(gb => gb.Service.ServiceProviderId == id)
                    .OrderByDescending(gb => gb.AppointmentDate);

                var totalCount = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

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
                    StartTime = gb.StartTime.ToString(@"hh\:mm"),
                    EndTime = gb.EndTime.ToString(@"hh\:mm"),
                    Status = gb.Status,
                    Notes = gb.Notes,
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

                var paginatedResponse = new PaginatedResponseDto<GuestBookingDto>
                {
                    Data = bookingDtos,
                    TotalCount = totalCount,
                    TotalPages = totalPages,
                    PageNumber = page,
                    PageSize = pageSize
                };

                return Ok(ApiResponseDto<PaginatedResponseDto<GuestBookingDto>>.SuccessResponse(paginatedResponse));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<PaginatedResponseDto<GuestBookingDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/send-gdpr-notice")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> SendGdprNotice(string id)
        {
            try
            {
                var serviceProvider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == id);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Service provider not found"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check authorization - only the owner or admin can send GDPR notice
                if (userRole != "Admin" && serviceProvider.UserId != userId)
                {
                    return Forbid();
                }

                // Get all customers who have bookings with this provider
                var customerEmails = await _context.GuestBookings
                    .Include(gb => gb.Service)
                    .Where(gb => gb.Service.ServiceProviderId == id && !string.IsNullOrEmpty(gb.CustomerEmail))
                    .Select(gb => new { Email = gb.CustomerEmail, Name = gb.CustomerName })
                    .Distinct()
                    .ToListAsync();

                if (!customerEmails.Any())
                {
                    return Ok(ApiResponseDto<string>.SuccessResponse(
                        "0",
                        "Nincs ügyfél email cím az adatbázisban"));
                }

                var subject = $"GDPR Adatvédelmi Tájékoztató - {serviceProvider.BusinessName}";
                var emailBody = $@"
                    <h2>Tisztelt {"{customerName}"}!</h2>

                    <p>Az európai uniós GDPR (Általános Adatvédelmi Rendelet) értelmében szeretnénk tájékoztatni Önt az adatkezelési gyakorlatunkról.</p>

                    <h3>Milyen adatokat kezelünk?</h3>
                    <ul>
                        <li><strong>Név, telefonszám, email cím</strong> - foglalás és kapcsolattartás céljából</li>
                        <li><strong>Foglalás részletei</strong> - szolgáltatás teljesítéséhez</li>
                        <li><strong>Egészségügyi információk</strong> (ha releváns) - biztonságos szolgáltatásnyújtáshoz</li>
                    </ul>

                    <h3>Adatok tárolása</h3>
                    <p>Az adatokat csak a szükséges ideig tároljuk, általában 3 évig a könyvelési kötelezettségek miatt.</p>

                    <h3>Az Ön jogai</h3>
                    <ul>
                        <li>Hozzáférés az adatokhoz</li>
                        <li>Adatok helyesbítése</li>
                        <li>Adatok törlése (""elfeledtetéshez való jog"")</li>
                        <li>Adatkezelés korlátozása</li>
                        <li>Adathordozhatóság</li>
                    </ul>

                    <h3>Kapcsolat</h3>
                    <p>Adatvédelmi kérdések esetén keressen minket az alábbi elérhetőségeken:</p>
                    <ul>
                        <li><strong>Email:</strong> {serviceProvider.Owner?.Email}</li>
                        <li><strong>Telefon:</strong> {serviceProvider.Phone}</li>
                        <li><strong>Cím:</strong> {serviceProvider.Address}</li>
                    </ul>

                    <p>Köszönjük bizalmát!</p>
                    <p><strong>{serviceProvider.BusinessName}</strong></p>
                ";

                int sentCount = 0;
                _ = Task.Run(async () =>
                {
                    foreach (var customer in customerEmails)
                    {
                        try
                        {
                            var personalizedBody = emailBody.Replace("{customerName}", customer.Name);
                            await _emailService.SendCustomEmailAsync(customer.Email, subject, personalizedBody);
                            sentCount++;
                        }
                        catch (Exception emailEx)
                        {
                            Console.WriteLine($"Failed to send GDPR notice to {customer.Email}: {emailEx.Message}");
                        }
                    }
                });

                return Ok(ApiResponseDto<string>.SuccessResponse(
                    customerEmails.Count.ToString(),
                    $"GDPR tájékoztató küldése megkezdődött {customerEmails.Count} ügyfél részére"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }
    }
}