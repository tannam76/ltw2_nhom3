using CourseManagement.DTOs.Auth;
using CourseManagement.DTOs.Common;
using CourseManagement.DTOs.User;

namespace CourseManagement.Services;

public interface IUserService
{
    Task<AuthResponseDto> Register(RegisterDto request, string? ipAddress = null);
    Task<AuthResponseDto> Login(LoginDto request, string? ipAddress = null);
    Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, string? ipAddress = null);
    Task LogoutAsync(int userId, string? refreshToken = null);
    Task<string?> ForgotPasswordAsync(string email);
    Task ResetPasswordAsync(ResetPasswordRequestDto request);
    Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request);
    Task<UserSummaryDto> UpdateProfileAsync(int userId, UpdateProfileDto request);
    Task<UserSummaryDto?> GetCurrentUser(string? token);
    Task<List<UserDto>> GetAllAsync();
    Task<PagedResult<UserSummaryDto>> GetAllAsync(UserQueryParameters queryParams);
    Task<UserSummaryDto?> GetUserByIdAsync(int id);
    Task<UserDto?> GetByIdAsync(int id);
    Task<(bool IsSuccess, string Message, UserDto? Data)> CreateAsync(CreateUserDto request);
    Task<(bool IsSuccess, string Message)> UpdateAsync(int id, UpdateUserDto request);
    Task<(bool IsSuccess, string Message)> SetLockStatusAsync(int id, bool lockAccount, int? durationMinutes = null);
    Task<(bool IsSuccess, string Message)> DeleteAsync(int id);
}
