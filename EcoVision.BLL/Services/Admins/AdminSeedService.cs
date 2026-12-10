using EcoVision.BLL.DTOs.Admins;
using EcoVision.BLL.Interfaces;
using EcoVision.BLL.Services.Common;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.DAL.UnitOfWorks;
using EcoVision.Models.Constants;
using EcoVision.Models.Entities;
using FluentValidation;
using static EcoVision.BLL.Validators.Common.ValidatorExtensions;

namespace EcoVision.BLL.Services.Admins;

// Admins can't register themselves. The first one is created from configuration at startup.
public class AdminSeedService : IAdminSeedService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly IValidator<AdminCreateDto> _validator;

    public AdminSeedService(IUserRepository users, IUnitOfWork uow,
        IPasswordService passwords, IValidator<AdminCreateDto> validator)
    { _users = users; _uow = uow; _passwords = passwords; _validator = validator; }

    public async Task EnsureAdminExistsAsync(AdminCreateDto dto, CancellationToken ct = default)
    {
        dto = dto with { Name = NormalizeName(dto.Name), Email = NormalizeEmail(dto.Email) };
        await _validator.ValidateAndThrowAsync(dto, ct);

        // Safe to run on every startup: if the admin already exists we do nothing
        if (await _users.EmailExistsAsync(dto.Email, ct)) return;

        var now = DateTime.UtcNow;
        await _users.AddAsync(new User
        {
            UserId = Guid.NewGuid(),
            FullName = dto.Name,
            Email = dto.Email,
            PasswordHash = _passwords.Hash(dto.Password),
            Role = RoleNames.Admin,
            IsEmailVerified = true,
            WeightKg = 70.00m,
            AgeYears = 30,
            EulaVersionAccepted = "v1.0",
            EulaAcceptedAt = now,
            SecurityStamp = StampGenerator.New(),
            IsActive = true,
            CreatedAt = now
        }, ct);

        await _uow.SaveChangesAsync(ct);
    }
}
