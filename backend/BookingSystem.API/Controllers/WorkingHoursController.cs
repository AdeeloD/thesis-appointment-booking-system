using AutoMapper;
using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class WorkingHoursController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly IMapper _mapper;

        public WorkingHoursController(BookingSystemContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        [HttpGet("provider/{providerId}")]
        public async Task<ActionResult<ApiResponseDto<List<WorkingHoursDto>>>> GetProviderWorkingHours(string providerId)
        {
            try
            {
                var workingHours = await _context.WorkingHours
                    .Where(wh => wh.ServiceProviderId == providerId)
                    .OrderBy(wh => wh.DayOfWeek)
                    .ToListAsync();

                var workingHoursDtos = _mapper.Map<List<WorkingHoursDto>>(workingHours);
                return Ok(ApiResponseDto<List<WorkingHoursDto>>.SuccessResponse(workingHoursDtos));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<WorkingHoursDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("provider/{serviceProviderId}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<WorkingHoursDto>>> CreateWorkingHours(
            string serviceProviderId, [FromBody] CreateWorkingHoursDto createDto)
        {
            try
            {
                // Check model validation
                if (!ModelState.IsValid)
                {
                    var errors = string.Join(", ", ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));
                    return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse($"Validation error: {errors}"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // TeamMembers cannot modify working hours
                if (userRole == "TeamMember")
                {
                    return StatusCode(403, ApiResponseDto<WorkingHoursDto>.ErrorResponse(
                        "Team members do not have permission to modify working hours"));
                }

                // Verify service provider exists and user has permission
                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.Id == serviceProviderId);

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<WorkingHoursDto>.ErrorResponse("Service provider not found"));
                }

                // Check authorization
                if (userRole != "Admin" && serviceProvider.UserId != userId)
                {
                    return Forbid();
                }

                // Parse string time to TimeSpan
                if (!TimeSpan.TryParse(createDto.StartTime, out var startTime))
                {
                    return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse("Invalid start time format. Expected format: HH:mm or HH:mm:ss"));
                }

                if (!TimeSpan.TryParse(createDto.EndTime, out var endTime))
                {
                    return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse("Invalid end time format. Expected format: HH:mm or HH:mm:ss"));
                }

                // Check for overlapping working hours on the same day
                var overlappingHours = await _context.WorkingHours
                    .Where(wh => wh.ServiceProviderId == serviceProviderId &&
                                wh.DayOfWeek == createDto.DayOfWeek &&
                                ((startTime < wh.EndTime && endTime > wh.StartTime)))
                    .FirstOrDefaultAsync();

                if (overlappingHours != null)
                {
                    return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse(
                        "Working hours overlap with existing hours on this day"));
                }

                var workingHours = new WorkingHours
                {
                    ServiceProviderId = serviceProviderId,
                    DayOfWeek = createDto.DayOfWeek,
                    StartTime = startTime,
                    EndTime = endTime,
                    IsActive = createDto.IsActive
                };

                _context.WorkingHours.Add(workingHours);
                await _context.SaveChangesAsync();

                var workingHoursDto = _mapper.Map<WorkingHoursDto>(workingHours);
                return CreatedAtAction(nameof(GetProviderWorkingHours), 
                    new { providerId = serviceProviderId },
                    ApiResponseDto<WorkingHoursDto>.SuccessResponse(workingHoursDto, "Working hours created successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<WorkingHoursDto>>> UpdateWorkingHours(
            string id, UpdateWorkingHoursDto updateDto)
        {
            try
            {
                var workingHours = await _context.WorkingHours
                    .Include(wh => wh.ServiceProvider)
                    .FirstOrDefaultAsync(wh => wh.Id == id);

                if (workingHours == null)
                {
                    return NotFound(ApiResponseDto<WorkingHoursDto>.ErrorResponse("Working hours not found"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check authorization
                if (userRole != "Admin" && workingHours.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                // Update fields
                TimeSpan newStartTime = workingHours.StartTime;
                TimeSpan newEndTime = workingHours.EndTime;

                if (!string.IsNullOrEmpty(updateDto.StartTime))
                {
                    if (!TimeSpan.TryParse(updateDto.StartTime, out var startTime))
                    {
                        return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse("Invalid start time format"));
                    }
                    newStartTime = startTime;
                }

                if (!string.IsNullOrEmpty(updateDto.EndTime))
                {
                    if (!TimeSpan.TryParse(updateDto.EndTime, out var endTime))
                    {
                        return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse("Invalid end time format"));
                    }
                    newEndTime = endTime;
                }

                // Check for overlapping working hours (excluding current record)
                var overlappingHours = await _context.WorkingHours
                    .Where(wh => wh.ServiceProviderId == workingHours.ServiceProviderId &&
                                wh.DayOfWeek == workingHours.DayOfWeek &&
                                wh.Id != id &&
                                ((newStartTime < wh.EndTime && newEndTime > wh.StartTime)))
                    .FirstOrDefaultAsync();

                if (overlappingHours != null)
                {
                    return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse(
                        "Working hours overlap with existing hours on this day"));
                }

                // Apply updates
                workingHours.StartTime = newStartTime;
                workingHours.EndTime = newEndTime;

                if (updateDto.IsActive.HasValue)
                    workingHours.IsActive = updateDto.IsActive.Value;

                await _context.SaveChangesAsync();

                var workingHoursDto = _mapper.Map<WorkingHoursDto>(workingHours);
                return Ok(ApiResponseDto<WorkingHoursDto>.SuccessResponse(workingHoursDto, 
                    "Working hours updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<WorkingHoursDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<object>>> DeleteWorkingHours(string id)
        {
            try
            {
                var workingHours = await _context.WorkingHours
                    .Include(wh => wh.ServiceProvider)
                    .FirstOrDefaultAsync(wh => wh.Id == id);

                if (workingHours == null)
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse("Working hours not found"));
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check authorization
                if (userRole != "Admin" && workingHours.ServiceProvider.UserId != userId)
                {
                    return Forbid();
                }

                _context.WorkingHours.Remove(workingHours);
                await _context.SaveChangesAsync();

                return Ok(ApiResponseDto<object>.SuccessResponse(new { }, 
                    "Working hours deleted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }
    }
}