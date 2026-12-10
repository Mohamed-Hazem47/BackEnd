using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class UserRepository : IUserRepository
{
    private readonly EcoVisionDbContext _context;

    public UserRepository(EcoVisionDbContext context) => _context = context;

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default)
        => _context.Users.FirstOrDefaultAsync(u => u.UserId == userId && u.DeletedAt == null, ct);

    public Task<User?> GetByIdAsNoTrackingAsync(Guid userId, CancellationToken ct = default)
        => _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId && u.DeletedAt == null, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        => _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null, ct);

    public Task<User?> GetByEmailAndRoleAsync(string email, string role, CancellationToken ct = default)
        => _context.Users.FirstOrDefaultAsync(
            u => u.Email == email && u.Role == role && u.DeletedAt == null, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => _context.Users.AsNoTracking().AnyAsync(u => u.Email == email, ct);

    public async Task AddAsync(User user, CancellationToken ct = default)
        => await _context.Users.AddAsync(user, ct);
}
