using CourseManagement.DTOs.Auth;
using CourseManagement.DTOs.Common;
using CourseManagement.DTOs.User;
using CourseManagement.Extensions;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController(IUserService userService, IAuditService auditService) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserSummaryDto>>> GetAll(
        [FromQuery] UserQueryParameters queryParams)
    {
        var users = await userService.GetAllAsync(queryParams);
        return Ok(users);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetById(int id)
    {
        if (!User.IsAdmin() && User.GetUserId() != id)
            return Forbid();

        var user = await userService.GetByIdAsync(id);
        return user is null
            ? NotFound(new { message = $"Không tìm thấy người dùng có Id = {id}" })
            : Ok(user);
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetMe()
    {
        var user = await userService.GetByIdAsync(User.GetUserId());
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserSummaryDto>> UpdateMe([FromBody] UpdateProfileDto request)
    {
        var updated = await userService.UpdateProfileAsync(User.GetUserId(), request);
        return Ok(updated);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserDto request)
    {
        var result = await userService.CreateAsync(request);
        if (!result.IsSuccess)
            return BadRequest(new { message = result.Message });

        await auditService.LogAsync("CreateUser", "User", result.Data!.Id.ToString(),
            $"Admin tạo tài khoản {result.Data.Email} ({result.Data.Role})",
            User.GetUserId(), User.GetUserEmail(), HttpContext);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto request)
    {
        var result = await userService.UpdateAsync(id, request);
        if (!result.IsSuccess)
            return NotFound(new { message = result.Message });

        await auditService.LogAsync("UpdateUser", "User", id.ToString(),
            $"Admin cập nhật tài khoản Id={id}, Role={request.Role}",
            User.GetUserId(), User.GetUserEmail(), HttpContext);

        return Ok(new { message = result.Message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/lock")]
    public async Task<IActionResult> Lock(int id, [FromBody] LockUserRequestDto? request)
    {
        if (id == User.GetUserId())
            return BadRequest(new { message = "Không thể tự khóa tài khoản của chính mình." });

        var result = await userService.SetLockStatusAsync(id, true, request?.DurationMinutes);
        if (!result.IsSuccess)
            return NotFound(new { message = result.Message });

        await auditService.LogAsync("LockUser", "User", id.ToString(),
            $"Admin khóa tài khoản Id={id}", User.GetUserId(), User.GetUserEmail(), HttpContext);

        return Ok(new { message = result.Message });
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/unlock")]
    public async Task<IActionResult> Unlock(int id)
    {
        var result = await userService.SetLockStatusAsync(id, false);
        if (!result.IsSuccess)
            return NotFound(new { message = result.Message });

        await auditService.LogAsync("UnlockUser", "User", id.ToString(),
            $"Admin mở khóa tài khoản Id={id}", User.GetUserId(), User.GetUserEmail(), HttpContext);

        return Ok(new { message = result.Message });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == User.GetUserId())
            return BadRequest(new { message = "Không thể tự xóa tài khoản của chính mình." });

        var result = await userService.DeleteAsync(id);
        if (!result.IsSuccess)
            return NotFound(new { message = result.Message });

        await auditService.LogAsync("DeleteUser", "User", id.ToString(),
            $"Admin xóa tài khoản Id={id}", User.GetUserId(), User.GetUserEmail(), HttpContext);

        return Ok(new { message = result.Message });
    }
}

public record LockUserRequestDto(int? DurationMinutes);
