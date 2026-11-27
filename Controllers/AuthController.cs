using CourseManagement.DTOs.Auth;
using CourseManagement.Extensions;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static CourseManagement.DTOs.File.FileUploadDbDto;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IUserService userService, IFileService fileService) : ControllerBase
{
    [EnableRateLimiting("auth")]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await userService.Register(request, ip);
        return Ok(result);
    }

    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await userService.Login(request, ip);
        return Ok(result);
    }

    [EnableRateLimiting("auth")]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> Refresh([FromBody] RefreshTokenRequestDto request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await userService.RefreshTokenAsync(request.RefreshToken, ip);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequestDto? request)
    {
        var userId = User.GetUserId();
        await userService.LogoutAsync(userId, request?.RefreshToken);
        return Ok(new { message = "Đăng xuất thành công." });
    }

    [EnableRateLimiting("auth")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request)
    {
        var devResetToken = await userService.ForgotPasswordAsync(request.Email);
        return Ok(new
        {
            message = "Nếu email tồn tại trong hệ thống, hướng dẫn đặt lại mật khẩu đã được tạo.",
            devResetToken
        });
    }

    [EnableRateLimiting("auth")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request)
    {
        await userService.ResetPasswordAsync(request);
        return Ok(new { message = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại." });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request)
    {
        var userId = User.GetUserId();
        await userService.ChangePasswordAsync(userId, request);
        return Ok(new { message = "Đổi mật khẩu thành công." });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserSummaryDto>> Me()
    {
        var userId = User.GetUserId();
        var user = await userService.GetUserByIdAsync(userId);
        return user is null ? Unauthorized() : Ok(user);
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult<UserSummaryDto>> UpdateProfile([FromBody] UpdateProfileDto request)
    {
        var userId = User.GetUserId();
        var updated = await userService.UpdateProfileAsync(userId, request);
        return Ok(updated);
    }

    [Authorize]
    [HttpPost("avatar")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<UserSummaryDto>> UploadAvatar(
        [FromForm] UploadFileDto dto,
        CancellationToken cancellationToken)
    {
        var ext = Path.GetExtension(dto.File.FileName);
        if (!new[] { ".png", ".jpg", ".jpeg", ".webp" }.Contains(ext, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Ảnh đại diện chỉ hỗ trợ định dạng PNG, JPG, JPEG hoặc WEBP." });

        var uploaded = await fileService.UploadFileAsync(dto.File, cancellationToken);
        var userId = User.GetUserId();
        var current = await userService.GetUserByIdAsync(userId);
        if (current is null) return Unauthorized();

        var avatarUrl = $"/api/files/{uploaded.Id}/view";
        var updated = await userService.UpdateProfileAsync(userId, new UpdateProfileDto
        {
            FullName = current.FullName,
            Headline = current.Headline,
            Bio = current.Bio,
            PhoneNumber = current.PhoneNumber,
            AvatarUrl = avatarUrl
        });

        return Ok(updated);
    }
}
