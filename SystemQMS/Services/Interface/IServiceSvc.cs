using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.ServiceDto;

namespace SystemQMS.Services.Interface
{
    public interface IServiceSvc
    {
        public Task<PageResultDto<ServiceResponseDto>> GetAllServicesAsync(FilterServiceDto filter, int unitId);
        
        Task<ServiceDetailDto?> GetServiceByIdAsync(int id, int unitId);

        Task<PageResultDto<ServiceHistoryDto>> GetServiceByIdAsync(int id, FilterServiceDto filter, int unitId);
        
        Task<ServiceResponseDto> CreateServiceAsync(int unitId, CreateServiceDto dto);

        Task<ServiceResponseDto> UpdateServiceAsync(int id, UpdateServiceDto dto, int unitId);
        
        Task<(bool Success, string Message)> DeleteServiceAsync(DeleteServiceDto dto, int unitId);
    }
}