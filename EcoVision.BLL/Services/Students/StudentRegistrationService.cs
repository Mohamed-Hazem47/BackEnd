using EcoVision.BLL.DTOs.Students;
using EcoVision.BLL.Exceptions;
using EcoVision.BLL.Interfaces;
using EcoVision.BLL.Services.Common;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.DAL.UnitOfWorks;
using EcoVision.Models.Constants;
using EcoVision.Models.Entities;
using FluentValidation;
using static EcoVision.BLL.Validators.Common.ValidatorExtensions;

namespace EcoVision.BLL.Services.Students;

public class StudentRegistrationService : IStudentRegistrationService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly IValidator<StudentRegisterDto> _validator;

    public StudentRegistrationService(IUserRepository users, IUnitOfWork uow,
        IPasswordService passwords, IValidator<StudentRegisterDto> validator)
    { _users = users; _uow = uow; _passwords = passwords; _validator = validator; }

    public async Task RegisterAsync(StudentRegisterDto dto, CancellationToken ct = default)
    {
        // Clean the input first so validation and the DB see the same values
        dto = dto with { Name = NormalizeName(dto.Name), Email = NormalizeEmail(dto.Email) };
        await _validator.ValidateAndThrowAsync(dto, ct);

        if (await _users.EmailExistsAsync(dto.Email, ct))
            throw new ConflictException("Email is already registered.");

        var now = DateTime.UtcNow;
        await _users.AddAsync(new User
        {
            UserId = Guid.NewGuid(),
            FullName = dto.Name,
            Email = dto.Email,
            PasswordHash = _passwords.Hash(dto.Password),
            Role = RoleNames.User,
            IsEmailVerified = false,
            WeightKg = 70.00m,
            AgeYears = 21,
            EulaVersionAccepted = "v1.0",
            EulaAcceptedAt = now,
            SecurityStamp = StampGenerator.New(),
            IsActive = true,
            CreatedAt = now
        }, ct);

        await _uow.SaveChangesAsync(ct);
    }
}
