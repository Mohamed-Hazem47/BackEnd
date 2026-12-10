using EcoVision.BLL.DTOs.Admins;
using EcoVision.BLL.DTOs.Students;
using EcoVision.BLL.Exceptions;
using EcoVision.BLL.Services.Admins;
using EcoVision.BLL.Services.Students;
using EcoVision.BLL.Tests.Fakes;
using EcoVision.BLL.Validators.Admins;
using EcoVision.BLL.Validators.Students;
using EcoVision.Models.Constants;
using EcoVision.Models.Entities;
using FluentValidation;

namespace EcoVision.BLL.Tests.Services;

public class RegistrationAndSeedServiceTests
{
    [Fact]
    public async Task RegisterAsync_NormalizesAndPersistsNewUser()
    {
        var users = new FakeUserRepository();
        var uow = new FakeUnitOfWork();
        var passwords = new FakePasswordService();
        var service = new StudentRegistrationService(users, uow, passwords, new StudentRegisterDtoValidator());

        await service.RegisterAsync(new StudentRegisterDto(
            "  Ahmed   Hassan ",
            "  Ahmed.Hassan@Example.COM ",
            "Strong123",
            "Strong123"));

        var saved = Assert.Single(users.Users);
        Assert.Equal("Ahmed Hassan", saved.FullName);
        Assert.Equal("ahmed.hassan@example.com", saved.Email);
        Assert.Equal(RoleNames.User, saved.Role);
        Assert.Equal("hashed::Strong123", saved.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(saved.SecurityStamp));
        Assert.Equal(1, uow.SaveChangesCallCount);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflictWhenEmailAlreadyExists()
    {
        var users = new FakeUserRepository();
        users.Users.Add(new User
        {
            UserId = Guid.NewGuid(),
            FullName = "Existing Student",
            Email = "ahmed@example.com",
            PasswordHash = "hashed::Strong123",
            Role = RoleNames.User
        });

        var uow = new FakeUnitOfWork();
        var service = new StudentRegistrationService(
            users, uow, new FakePasswordService(), new StudentRegisterDtoValidator());

        await Assert.ThrowsAsync<ConflictException>(() => service.RegisterAsync(
            new StudentRegisterDto("Ahmed Hassan", "AHMED@example.com", "Strong123", "Strong123")));

        Assert.Equal(0, uow.SaveChangesCallCount);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsValidationExceptionOnInvalidDto()
    {
        var service = new StudentRegistrationService(
            new FakeUserRepository(),
            new FakeUnitOfWork(),
            new FakePasswordService(),
            new StudentRegisterDtoValidator());

        await Assert.ThrowsAsync<ValidationException>(() => service.RegisterAsync(
            new StudentRegisterDto("Bad", "not-an-email", "weak", "mismatch")));
    }

    [Fact]
    public async Task EnsureAdminExistsAsync_SeedsOnceAndSkipsDuplicates()
    {
        var users = new FakeUserRepository();
        var uow = new FakeUnitOfWork();
        var service = new AdminSeedService(users, uow, new FakePasswordService(), new AdminCreateDtoValidator());

        var dto = new AdminCreateDto("  System   Admin ", "ADMIN@Example.com", "Strong123");

        await service.EnsureAdminExistsAsync(dto);
        await service.EnsureAdminExistsAsync(dto);

        var seeded = Assert.Single(users.Users);
        Assert.Equal("System Admin", seeded.FullName);
        Assert.Equal("admin@example.com", seeded.Email);
        Assert.Equal(RoleNames.Admin, seeded.Role);
        Assert.Equal(1, uow.SaveChangesCallCount);
    }
}
