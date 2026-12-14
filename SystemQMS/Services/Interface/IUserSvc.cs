using SystemQMS.Models;
using SystemQMS.ViewModels;
using SystemQMS.ViewModels.UserDto;

namespace SystemQMS.Services.Interface
{
    public interface IUserSvc
    {
        public Users GetUser(int id);
        public Users UpdateUser(int id, Users user);
        public List<Users> GetAllUsers();

        public string DeleteUser(int id);

        // Thêm mới các hàm mới cho Quản lý tài khoản 
        Task<PageResultDto<UserItemDto>> GetPagedUsersAsync(UserQueryDto query, int unitId);
        Task<UserItemDto> GetUserDetailAsync(int id, int unitId);
        Task<UserItemDto> CreateUserAsync(CreateUserDto dto, int unitId);
        Task<UserItemDto> UpdateUserAccountAsync(int id, UpdateUserDto dto, int unitId);
        Task ChangePasswordAsync(int id, ChangeUserPasswordDto dto, int unitId);
        Task DeleteUsersAsync(DeleteUserDto ids, int unitId);

    }
}
