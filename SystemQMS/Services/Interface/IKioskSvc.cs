using SystemQMS.Models;
using SystemQMS.ViewModels.KioskDto;

namespace SystemQMS.Services.Interface
{
    public interface IKioskSvc
    {
        public List<ServiceKioskDto> GetServiceKiosks(string kioskDeviceId);
        public Task<KioskDisplayConfigDto> GetDisplayConfigAsync(string kioskDeviceId);
        public Task<TicketReceiptDto> CreateTicketAsync(int serviceId, string kioskDeviceId);
        public Task<List<KioskCounterOptionDto>> GetCounterOptionsAsync(string kioskDeviceId);
        public Task SubmitRatingAsync(KioskRatingRequest request);
        public bool ReportDeviceStatus(string kioskDeviceId, string status);
    }
}
