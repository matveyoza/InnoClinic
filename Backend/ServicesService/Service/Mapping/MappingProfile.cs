using AutoMapper;
using Entities.Models;
using Service.Shared.DataTransferObjects;

namespace Service.Mapping
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<BookedTimeSegment, BookedTimeSegmentDto>();
            CreateMap<BookTimeSegmentDto, BookedTimeSegment>();
            CreateMap<DoctorProfile, DoctorProfileDto>();
            CreateMap<CreateDoctorProfileDto, DoctorProfile>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            CreateMap<DoctorProfile, DoctorProfileDto>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.UserId));
        }
    }
}
