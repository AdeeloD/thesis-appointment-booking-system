using AutoMapper;
using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/service-providers/{providerId}/services")]
    [Authorize]
    public class ServiceProviderServicesController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly IMapper _mapper;

        public ServiceProviderServicesController(BookingSystemContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponseDto<List<ServiceDto>>>> GetServicesByProvider(string providerId)
        {
            try
            {
                var services = await _context.Services
                    .Where(s => s.ServiceProviderId == providerId)
                    .OrderBy(s => s.Name)
                    .ToListAsync();

                var serviceDtos = _mapper.Map<List<ServiceDto>>(services);
                return Ok(ApiResponseDto<List<ServiceDto>>.SuccessResponse(serviceDtos));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<ServiceDto>>.ErrorResponse(ex.Message));
            }
        }
    }
}