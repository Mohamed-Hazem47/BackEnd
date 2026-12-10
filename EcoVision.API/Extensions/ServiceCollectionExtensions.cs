using System.Security.Claims;
using System.Text;
using EcoVision.BLL.Interfaces;
using EcoVision.BLL.Services.Admins;
using EcoVision.BLL.Services.Common;
using EcoVision.BLL.Services.Students;
using EcoVision.BLL.Settings;
using EcoVision.BLL.Validators.Students;
using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.DAL.UnitOfWorks;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EcoVision.API.Extensions;

public static class ServiceCollectionExtensions
{
    // DbContext, repositories and the unit of work
    public static IServiceCollection AddDataAccess(this IServiceCollection s, IConfiguration c)
    {
        s.AddDbContext<EcoVisionDbContext>(o =>
            o.UseSqlServer(c.GetConnectionString("DefaultConnection"),
                           // Migrations live in the DAL project, not in the API
                           sql => sql.MigrationsAssembly("EcoVision.DAL")));

        s.AddScoped<IUserRepository, UserRepository>();
        s.AddScoped<IAuthTokenRepository, AuthTokenRepository>();
        s.AddScoped<IEmissionFactorRepository, EmissionFactorRepository>();
        s.AddScoped<IMediaSubmissionRepository, MediaSubmissionRepository>();
        s.AddScoped<ICarbonCalculationRepository, CarbonCalculationRepository>();
        s.AddScoped<IDailyMeterReadingRepository, DailyMeterReadingRepository>();
        s.AddScoped<IMonthlyUtilityBillRepository, MonthlyUtilityBillRepository>();
        s.AddScoped<IAuditLogRepository, AuditLogRepository>();
        s.AddScoped<IUnitOfWork, UnitOfWork>();
        return s;
    }

    // Services, validators and settings from the BLL
    public static IServiceCollection AddBusinessServices(
        this IServiceCollection s, IConfiguration c, IHostEnvironment env)
    {
        s.Configure<JwtSettings>(c.GetSection(JwtSettings.SectionName));
        s.Configure<PasswordResetSettings>(c.GetSection(PasswordResetSettings.SectionName));

        // Registers every validator that lives in the same assembly as this one
        s.AddValidatorsFromAssemblyContaining<StudentRegisterDtoValidator>();

        // Stateless helpers can be singletons
        s.AddSingleton<IPasswordService, BCryptPasswordService>();
        s.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        s.AddSingleton<IResetTokenService, ResetTokenService>();
        s.AddSingleton<IRefreshTokenService, RefreshTokenService>();

        // The logging sender is a dev-only stand-in. Outside Development we refuse to start
        // until a real IEmailSender (SMTP, SendGrid, ...) is registered here.
        if (env.IsDevelopment())
            s.AddSingleton<IEmailSender, LoggingEmailSender>();
        else
            throw new InvalidOperationException(
                "Register a real IEmailSender implementation for non-development environments.");

        // These touch the database through scoped repositories, so they have to be scoped too
        s.AddScoped<ITokenStampValidator, TokenStampValidator>();

        s.AddScoped<IStudentRegistrationService, StudentRegistrationService>();
        s.AddScoped<IStudentAuthService, StudentAuthService>();
        s.AddScoped<IStudentPasswordService, StudentPasswordService>();

        s.AddScoped<IAdminAuthService, AdminAuthService>();
        s.AddScoped<IAdminPasswordService, AdminPasswordService>();
        s.AddScoped<IAdminSeedService, AdminSeedService>();
        return s;
    }

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection s, IConfiguration c, IHostEnvironment env)
    {
        var jwt = c.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
                  ?? throw new InvalidOperationException("Jwt settings are missing.");

        var configHint = env.IsDevelopment()
            ? "Set it locally with: dotnet user-secrets set \"Jwt:Key\" \"<32+ char secret>\" --project EcoVision.API"
            : "Configure it via environment variables or your secret manager.";

        // Fail fast at startup rather than running with a missing, weak, or placeholder key
        if (IsMissingOrPlaceholder(jwt.Key) || jwt.Key.Length < 32)
            throw new InvalidOperationException(
                $"Jwt:Key must be at least 32 characters and not a placeholder value. {configHint}");

        if (!env.IsDevelopment())
        {
            if (IsMissingOrPlaceholder(c["InternalApiKey"]))
                throw new InvalidOperationException(
                    "InternalApiKey must be configured and not a placeholder value outside Development.");

            if (IsMissingOrPlaceholder(c["AiApiSettings:ApiKey"]))
                throw new InvalidOperationException(
                    "AiApiSettings:ApiKey must be configured and not a placeholder value outside Development.");
        }

        s.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),   // default is 5 minutes, which is too generous
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
            };

            // The signature and expiry are already checked by this point.
            // Here we also make sure the account is still active and the stamp hasn't changed.
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async ctx =>
                {
                    var validator = ctx.HttpContext.RequestServices.GetRequiredService<ITokenStampValidator>();
                    var p = ctx.Principal;

                    var ok = await validator.IsValidAsync(
                        p?.FindFirst(ClaimTypes.Role)?.Value,
                        p?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? p?.FindFirst("sub")?.Value,
                        p?.FindFirst("stamp")?.Value,
                        ctx.HttpContext.RequestAborted);

                    if (!ok) ctx.Fail("Token is no longer valid.");
                }
            };
        });

        return s;
    }

    public static IServiceCollection AddEcoVisionCors(this IServiceCollection s, IConfiguration c)
    {
        var origins = c.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        s.AddCors(o => o.AddPolicy("WebPortal", policy =>
        {
            if (origins.Length > 0)
            {
                policy.WithOrigins(origins)
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            }
        }));

        return s;
    }

    private static bool IsMissingOrPlaceholder(string? value)
        => string.IsNullOrWhiteSpace(value)
           || value.StartsWith("replace-", StringComparison.OrdinalIgnoreCase)
           || value.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
}