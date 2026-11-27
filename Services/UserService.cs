using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CourseManagement.Data;
using CourseManagement.DTOs.Auth;
using CourseManagement.DTOs.Common;
using CourseManagement.DTOs.User;
using CourseManagement.Exceptions;
using CourseManagement.Models;
using CourseManagement.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CourseManagement.Services;

public class UserService : IUserService
{
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly IUserRepository _userRepo;
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly IAuditService _audit;

    public UserService(
        IUserRepository userRepo,
        AppDbContext db,
        IConfiguration config,
        IHostEnvironment env,
        IAuditService audit)
    {
        _userRepo = userRepo;
        _db = db;
        _config = config;
        _env = env;
        _audit = audit;
    }

    public async Task<PagedResult<UserSummaryDto>> GetAllAsync(UserQueryParameters queryParams)
    {
        var users = await _userRepo.GetAllAsync(queryParams);
        var items = users.Items.Select(ToSummary).ToList();

        return new PagedResult<UserSummaryDto>(
            items,
            users.TotalCount,
            users.PageNumber,
            users.PageSize);
    }

    public async Task<UserSummaryDto?> GetUserByIdAsync(int id)
    {
        var user = await _userRepo.GetByIdWithRolesAsync(id);
        return user is null ? null : ToSummary(user);
    }

    public async Task<AuthResponseDto> Register(RegisterDto request, string? ipAddress = null)
    {
        var allowSelfReg = await _db.SystemSettings
            .AsNoTracking()
            .Where(s => s.Key == "AllowSelfRegistration")
            .Select(s => s.Value)
            .FirstOrDefaultAsync();

        if (string.Equals(allowSelfReg, "false", StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("Hệ thống hiện đang tạm khóa tính năng tự đăng ký tài khoản.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepo.GetByEmailAsync(email) is not null)
        {
            throw new ConflictException("Email đã được sử dụng.");
        }

        // Security: Public registration ALWAYS assigns Student role — never Admin or Instructor.
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = HashPassword(request.Password),
            Role = "Student",
            AvatarUrl = $"https://api.dicebear.com/9.x/avataaars/svg?seed={Uri.EscapeDataString(email)}",
            CreatedAt = DateTime.UtcNow
        };

        await _userRepo.AddAsync(user);
        await _userRepo.SaveChangesAsync();

        await SyncSingleRoleAsync(user, "Student");
        await _audit.LogAsync("Register", "User", user.Id.ToString(), $"Đăng ký tài khoản mới {user.Email}", user.Id, user.Email);

        return await IssueAuthResponseAsync(user, ipAddress);
    }

    public async Task<AuthResponseDto> Login(LoginDto request, string? ipAddress = null)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepo.GetByEmailWithRolesAsync(email);

        if (user is null)
        {
            throw new UnauthorizedException("Email hoặc mật khẩu không đúng.");
        }

        if (user.IsLocked && (user.LockoutEnd is null || user.LockoutEnd > DateTime.UtcNow))
        {
            var remaining = user.LockoutEnd.HasValue
                ? $" Tài khoản tạm khóa đến {user.LockoutEnd.Value:HH:mm dd/MM/yyyy} UTC."
                : " Tài khoản đã bị quản trị viên khóa.";
            throw new UnauthorizedException("Tài khoản hiện đang bị khóa." + remaining);
        }

        // Auto-unlock expired temporary lockout
        if (user.IsLocked && user.LockoutEnd <= DateTime.UtcNow)
        {
            user.IsLocked = false;
            user.LockoutEnd = null;
            user.FailedLoginAttempts = 0;
        }

        if (!VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedLoginAttempts)
            {
                user.IsLocked = true;
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
            }
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            throw new UnauthorizedException("Email hoặc mật khẩu không đúng.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        if (!user.PasswordHash.StartsWith("$2", StringComparison.Ordinal))
        {
            user.PasswordHash = HashPassword(request.Password);
        }
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("Login", "User", user.Id.ToString(), "Đăng nhập thành công", user.Id, user.Email);

        return await IssueAuthResponseAsync(user, ipAddress);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, string? ipAddress = null)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedException("Refresh token không hợp lệ.");

        var tokenHash = JwtOptionsHelper.HashToken(refreshToken.Trim());
        var existing = await _db.RefreshTokens
            .Include(rt => rt.User).ThenInclude(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

        if (existing is null)
            throw new UnauthorizedException("Refresh token không tồn tại.");

        // Reuse detection: if an already-revoked token is replayed, revoke all active tokens for this user!
        if (existing.RevokedAt is not null)
        {
            var activeTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == existing.UserId && rt.RevokedAt == null)
                .ToListAsync();
            foreach (var t in activeTokens)
            {
                t.RevokedAt = DateTime.UtcNow;
                t.RevokedReason = "Token reuse detected";
            }
            await _db.SaveChangesAsync();
            throw new UnauthorizedException("Phát hiện sử dụng lại Refresh Token cũ. Vui lòng đăng nhập lại.");
        }

        if (existing.ExpiresAt <= DateTime.UtcNow)
            throw new UnauthorizedException("Refresh token đã hết hạn. Vui lòng đăng nhập lại.");

        if (existing.User.IsLocked && (existing.User.LockoutEnd is null || existing.User.LockoutEnd > DateTime.UtcNow))
            throw new UnauthorizedException("Tài khoản đã bị khóa.");

        var (newRawRefresh, newHash, newJwtId, _) = GenerateRefreshTokenMaterial();
        var refreshDays = JwtOptionsHelper.ResolveRefreshTokenDays(_config);

        existing.RevokedAt = DateTime.UtcNow;
        existing.ReplacedByTokenHash = newHash;
        existing.RevokedReason = "Rotated";

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = newHash,
            JwtId = newJwtId,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        });
        await _db.SaveChangesAsync();

        var (accessToken, expiresAt) = BuildAccessToken(existing.User, newJwtId);
        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = newRawRefresh,
            ExpiresAt = expiresAt,
            User = ToSummary(existing.User)
        };
    }

    public async Task LogoutAsync(int userId, string? refreshToken = null)
    {
        var query = _db.RefreshTokens.Where(rt => rt.UserId == userId && rt.RevokedAt == null);
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var hash = JwtOptionsHelper.HashToken(refreshToken.Trim());
            query = query.Where(rt => rt.TokenHash == hash);
        }

        var tokens = await query.ToListAsync();
        foreach (var t in tokens)
        {
            t.RevokedAt = DateTime.UtcNow;
            t.RevokedReason = "Logged out";
        }
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Logout", "User", userId.ToString(), "Đăng xuất hệ thống", userId);
    }

    public async Task<string?> ForgotPasswordAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _userRepo.GetByEmailAsync(normalized);
        if (user is null)
        {
            // Do not disclose whether email exists
            return null;
        }

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        user.PasswordResetTokenHash = JwtOptionsHelper.HashToken(rawToken);
        user.PasswordResetExpiry = DateTime.UtcNow.AddMinutes(30);
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("ForgotPassword", "User", user.Id.ToString(), "Yêu cầu đặt lại mật khẩu", user.Id, user.Email);
        return _env.IsDevelopment() ? rawToken : null;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request)
    {
        var normalized = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepo.GetByEmailAsync(normalized);
        if (user is null || string.IsNullOrEmpty(user.PasswordResetTokenHash) || user.PasswordResetExpiry is null)
            throw new BadRequestException("Mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");

        if (user.PasswordResetExpiry <= DateTime.UtcNow)
            throw new BadRequestException("Mã đặt lại mật khẩu đã hết hạn.");

        var providedHash = JwtOptionsHelper.HashToken(request.Token.Trim());
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(providedHash),
            Encoding.UTF8.GetBytes(user.PasswordResetTokenHash)))
        {
            throw new BadRequestException("Mã đặt lại mật khẩu không chính xác.");
        }

        user.PasswordHash = HashPassword(request.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiry = null;
        user.FailedLoginAttempts = 0;
        user.IsLocked = false;
        user.LockoutEnd = null;
        user.UpdatedAt = DateTime.UtcNow;

        await RevokeAllRefreshTokensAsync(user.Id, "Password reset");
        await _db.SaveChangesAsync();

        await _audit.LogAsync("ResetPassword", "User", user.Id.ToString(), "Đặt lại mật khẩu thành công", user.Id, user.Email);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequestDto request)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user is null) throw new NotFoundException("Không tìm thấy người dùng.");

        if (!VerifyPassword(request.CurrentPassword, user.PasswordHash))
            throw new BadRequestException("Mật khẩu hiện tại không chính xác.");

        user.PasswordHash = HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        await RevokeAllRefreshTokensAsync(userId, "Password changed");
        await _db.SaveChangesAsync();

        await _audit.LogAsync("ChangePassword", "User", user.Id.ToString(), "Đổi mật khẩu thành công", user.Id, user.Email);
    }

    public async Task<UserSummaryDto> UpdateProfileAsync(int userId, UpdateProfileDto request)
    {
        var user = await _userRepo.GetByIdWithRolesAsync(userId);
        if (user is null) throw new NotFoundException("Không tìm thấy người dùng.");

        user.FullName = request.FullName.Trim();
        user.Headline = request.Headline?.Trim();
        user.Bio = request.Bio?.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl))
            user.AvatarUrl = request.AvatarUrl.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToSummary(user);
    }

    public async Task<UserSummaryDto?> GetCurrentUser(string? token)
    {
        var userId = ValidateToken(token);
        if (userId is null) return null;

        var user = await _userRepo.GetByIdWithRolesAsync(userId.Value);
        return user is null ? null : ToSummary(user);
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        var users = await _userRepo.GetAllAsync();
        return users.Select(MapToDto).ToList();
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var user = await _userRepo.GetByIdWithRolesAsync(id);
        return user is null ? null : MapToDto(user);
    }

    public async Task<(bool IsSuccess, string Message, UserDto? Data)> CreateAsync(CreateUserDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepo.GetByEmailAsync(email) is not null)
        {
            return (false, "Email đã được sử dụng.", null);
        }

        var roleName = NormalizeRoleName(request.Role);
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = HashPassword(request.Password),
            Role = roleName,
            AvatarUrl = $"https://api.dicebear.com/9.x/avataaars/svg?seed={Uri.EscapeDataString(email)}",
            CreatedAt = DateTime.UtcNow
        };

        await _userRepo.AddAsync(user);
        await _userRepo.SaveChangesAsync();
        await SyncSingleRoleAsync(user, roleName);

        var reloaded = await _userRepo.GetByIdWithRolesAsync(user.Id) ?? user;
        return (true, "Tạo người dùng thành công.", MapToDto(reloaded));
    }

    public async Task<(bool IsSuccess, string Message)> UpdateAsync(int id, UpdateUserDto request)
    {
        var user = await _userRepo.GetByIdWithRolesAsync(id);
        if (user is null)
        {
            return (false, $"Không tìm thấy người dùng có Id = {id}");
        }

        if (!string.IsNullOrWhiteSpace(request.FullName))
            user.FullName = request.FullName.Trim();

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var newEmail = request.Email.Trim().ToLowerInvariant();
            if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                var duplicate = await _userRepo.GetByEmailAsync(newEmail);
                if (duplicate is not null && duplicate.Id != id)
                    throw new ConflictException("Email đã được người dùng khác sử dụng.");
                user.Email = newEmail;
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var normalizedRole = NormalizeRoleName(request.Role);
            user.Role = normalizedRole;
            await SyncSingleRoleAsync(user, normalizedRole);
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return (true, $"Cập nhật thành công người dùng Id = {id}");
    }

    public async Task<(bool IsSuccess, string Message)> SetLockStatusAsync(int id, bool lockAccount, int? durationMinutes = null)
    {
        var user = await _userRepo.GetByIdAsync(id);
        if (user is null)
            return (false, $"Không tìm thấy người dùng có Id = {id}");

        user.IsLocked = lockAccount;
        user.LockoutEnd = lockAccount && durationMinutes.HasValue
            ? DateTime.UtcNow.AddMinutes(durationMinutes.Value)
            : null;
        if (!lockAccount)
            user.FailedLoginAttempts = 0;

        user.UpdatedAt = DateTime.UtcNow;

        if (lockAccount)
            await RevokeAllRefreshTokensAsync(id, "Account locked by admin");

        await _db.SaveChangesAsync();
        return (true, lockAccount ? "Đã khóa tài khoản thành công." : "Đã mở khóa tài khoản thành công.");
    }

    public async Task<(bool IsSuccess, string Message)> DeleteAsync(int id)
    {
        var user = await _userRepo.GetByIdAsync(id);
        if (user is null)
        {
            return (false, $"Không tìm thấy người dùng có Id = {id}");
        }

        _userRepo.Delete(user);
        await _userRepo.SaveChangesAsync();

        return (true, $"Đã xóa người dùng Id = {id}");
    }

    public static string HashPassword(string password)
        => BCrypt.Net.BCrypt.HashPassword(password);

    private async Task SyncSingleRoleAsync(User user, string roleName)
    {
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role is null)
        {
            role = new Role { Name = roleName, Description = roleName, CreatedAt = DateTime.UtcNow };
            _db.Roles.Add(role);
            await _db.SaveChangesAsync();
        }

        var existingRoles = await _db.UserRoles.Where(ur => ur.UserId == user.Id).ToListAsync();
        _db.UserRoles.RemoveRange(existingRoles);
        _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id, AssignedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
    }

    private async Task RevokeAllRefreshTokensAsync(int userId, string reason)
    {
        var activeTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync();
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
            rt.RevokedReason = reason;
        }
    }

    private async Task<AuthResponseDto> IssueAuthResponseAsync(User user, string? ipAddress)
    {
        var (rawRefresh, refreshHash, jwtId, _) = GenerateRefreshTokenMaterial();
        var refreshDays = JwtOptionsHelper.ResolveRefreshTokenDays(_config);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            JwtId = jwtId,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        });
        await _db.SaveChangesAsync();

        var (accessToken, expiresAt) = BuildAccessToken(user, jwtId);
        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = rawRefresh,
            ExpiresAt = expiresAt,
            User = ToSummary(user)
        };
    }

    private (string AccessToken, DateTime ExpiresAt) BuildAccessToken(User user, string jwtId)
    {
        var jwtKey = JwtOptionsHelper.ResolveSigningKey(_config, _env);
        var jwtIssuer = JwtOptionsHelper.ResolveIssuer(_config);
        var jwtAudience = JwtOptionsHelper.ResolveAudience(_config);
        var minutes = JwtOptionsHelper.ResolveAccessTokenMinutes(_config);

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(jwtKey);
        var expires = DateTime.UtcNow.AddMinutes(minutes);

        var roles = user.UserRoles?.Select(ur => ur.Role.Name).Distinct().ToList() ?? [];
        if (roles.Count == 0 && !string.IsNullOrWhiteSpace(user.Role))
            roles.Add(user.Role);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, jwtId)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            Issuer = jwtIssuer,
            Audience = jwtAudience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return (tokenHandler.WriteToken(token), expires);
    }

    private static (string RawToken, string TokenHash, string JwtId, string TokenPreview) GenerateRefreshTokenMaterial()
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var hash = JwtOptionsHelper.HashToken(rawToken);
        var jwtId = Guid.NewGuid().ToString();
        return (rawToken, hash, jwtId, rawToken[..8]);
    }

    private int? ValidateToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        try
        {
            var jwtKey = JwtOptionsHelper.ResolveSigningKey(_config, _env);
            var jwtIssuer = JwtOptionsHelper.ResolveIssuer(_config);
            var jwtAudience = JwtOptionsHelper.ResolveAudience(_config);
            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,
                ValidateAudience = true,
                ValidAudience = jwtAudience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out _);

            var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(idClaim, out var id) ? id : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool VerifyPassword(string password, string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return false;

        if (stored.StartsWith("$2", StringComparison.Ordinal))
        {
            try { return BCrypt.Net.BCrypt.Verify(password, stored); }
            catch { return false; }
        }

        var parts = stored.Split(':', 2);
        if (parts.Length != 2) return false;

        try
        {
            var salt = Convert.FromBase64String(parts[0]);
            var expectedHash = Convert.FromBase64String(parts[1]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch
        {
            return false;
        }
    }

    private static string NormalizeRoleName(string? role)
    {
        if (string.Equals(role?.Trim(), "Admin", StringComparison.OrdinalIgnoreCase)) return "Admin";
        if (string.Equals(role?.Trim(), "Instructor", StringComparison.OrdinalIgnoreCase)) return "Instructor";
        return "Student";
    }

    private static UserSummaryDto ToSummary(User user)
    {
        var roles = user.UserRoles?.Where(ur => ur.Role != null).Select(ur => ur.Role.Name).Distinct().ToList() ?? [];
        if (roles.Count == 0 && !string.IsNullOrWhiteSpace(user.Role))
            roles.Add(user.Role);

        return new UserSummaryDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            Roles = roles,
            AvatarUrl = user.AvatarUrl,
            Headline = user.Headline,
            Bio = user.Bio,
            PhoneNumber = user.PhoneNumber,
            IsLocked = user.IsLocked
        };
    }

    private static UserDto MapToDto(User user)
    {
        var roles = user.UserRoles?.Where(ur => ur.Role != null).Select(ur => ur.Role.Name).Distinct().ToList() ?? [];
        if (roles.Count == 0 && !string.IsNullOrWhiteSpace(user.Role))
            roles.Add(user.Role);

        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            Roles = roles,
            AvatarUrl = user.AvatarUrl,
            Headline = user.Headline,
            Bio = user.Bio,
            PhoneNumber = user.PhoneNumber,
            IsLocked = user.IsLocked,
            LockoutEnd = user.LockoutEnd,
            CreatedAt = user.CreatedAt
        };
    }
}
