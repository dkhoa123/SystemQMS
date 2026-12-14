using SystemQMS.Models;
using SystemQMS.ViewModels.DevicesDto;
using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.ServiceDto;

namespace SystemQMS.Services.Interface
{
    public interface IDevSvc
    {
        public Device createDevice(CreateDeviceDto device, int unitId);
        public Device updateDevice(int deviceId, UpdateDeviceDto device, int unitId);
        public Device updateDeviceStatus(string deviceId, int unitId);
        public DetailDevicesDto GetDevices(int deviceId, int unitId);

        public PageResultDto<GetDevicesDto> GetAllDevices(FilterDeviceDto filterDevice, int unitId);
        public Task<object> RequestDeviceLoginAsync(DeviceRequestLoginDto dto);
        public Task<object> GenerateLoginCode(string deviceId, int unitId, int userId);
        public Task<string> GenerateKioskLoginCode(string deviceId);
        public Task<(bool Confirmed, bool Expired)> GetKioskLoginStatus(string deviceId, string code);
        public Task<object> LoginCode(DeviceLoginDto dev);

        public Task<object> Logout(string deviceId);

        public string DeleteDevice(DeleteDeviceDto devices, int unitId);
        public string UpdateVolumeDevices(UpdateVolumnDeviceDto updateVolumnDeviceDto, int unitId);
    }
}
