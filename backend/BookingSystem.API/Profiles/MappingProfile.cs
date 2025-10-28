using AutoMapper;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;

namespace BookingSystem.API.Profiles
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<User, UserDto>()
                .ReverseMap();

            CreateMap<RegisterRequestDto, User>()
                .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Email));

            // Employee and EmployeeWorkingHours mappings removed - using simplified User-based architecture

            CreateMap<Models.ServiceProvider, ServiceProviderDto>()
                .ForMember(dest => dest.Services, opt => opt.MapFrom(src => src.Services))
                .ForMember(dest => dest.WorkingHours, opt => opt.MapFrom(src => src.WorkingHours))
                .ForMember(dest => dest.UserEmail, opt => opt.MapFrom(src => src.Owner.Email))
                .ForMember(dest => dest.UserFirstName, opt => opt.MapFrom(src => src.Owner.FirstName))
                .ForMember(dest => dest.UserLastName, opt => opt.MapFrom(src => src.Owner.LastName))
                .ReverseMap();

            CreateMap<Service, ServiceDto>()
                .ForMember(dest => dest.ServiceProvider, opt => opt.Ignore()) // Avoid circular reference
                .ReverseMap();

            CreateMap<WorkingHours, WorkingHoursDto>()
                .ForMember(dest => dest.StartTime, opt => opt.MapFrom(src => src.StartTime.ToString(@"hh\:mm")))
                .ForMember(dest => dest.EndTime, opt => opt.MapFrom(src => src.EndTime.ToString(@"hh\:mm")))
                .ReverseMap();

            // Booking model removed - using GuestBooking only
        }
    }
}