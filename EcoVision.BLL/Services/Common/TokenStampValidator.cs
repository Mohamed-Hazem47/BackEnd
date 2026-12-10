using System.Security.Cryptography;
using System.Text;
using EcoVision.BLL.Interfaces;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Constants;

namespace EcoVision.BLL.Services.Common;

// Runs after the JWT signature is verified. It lets us kill tokens early
// (password reset, logout-all, deactivated account) instead of waiting for expiry.
public class TokenStampValidator : ITokenStampValidator
{
    private readonly IUserRepository _users;

    public TokenStampValidator(IUserRepository users)
        => _users = users;

    public async Task<bool> IsValidAsync(string? role, string? userId, string? stamp, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var id) || string.IsNullOrEmpty(stamp)) return false;

        if (role != RoleNames.User && role != RoleNames.Admin) return false;

        var user = await _users.GetByIdAsNoTrackingAsync(id, ct);
        return user is { IsActive: true, DeletedAt: null }
               && user.Role == role
               && SameStamp(user.SecurityStamp, stamp);
    }

    private static bool SameStamp(string a, string b)
        => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
