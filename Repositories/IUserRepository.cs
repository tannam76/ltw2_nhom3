using CourseManagement.DTOs.Common;
using CourseManagement.Models;

namespace CourseManagement.Repositories;

public interface IUserRepository
{
    Task<List<User>> GetAllAsync();
    Task<PagedResult<User>> GetAllAsync(UserQueryParameters queryParams);
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByIdWithRolesAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByEmailWithRolesAsync(string email);
    Task AddAsync(User user);
    void Update(User user);
    void Delete(User user);
    Task<bool> SaveChangesAsync();
}
