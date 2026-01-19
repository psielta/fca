using AutoMapper;
using FCA_MauiApp.ApiClient;
using FCA_MauiApp.Models.Entities;

namespace FCA_MauiApp.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // TenantInfo -> TenantData
        CreateMap<TenantInfo, TenantData>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.TenantId, opt => opt.MapFrom(src => src.Id));

        // AuthResponse -> UserSession (for reference, actual mapping is done manually in SessionService)
        CreateMap<AuthResponse, UserSession>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.UserId, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(_ => true))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTimeOffset.UtcNow))
            .ForMember(dest => dest.TenantDataId, opt => opt.Ignore())
            .ForMember(dest => dest.Tenant, opt => opt.Ignore())
            .ForMember(dest => dest.Roles, opt => opt.Ignore())
            .ForMember(dest => dest.Permissions, opt => opt.Ignore());
    }
}
