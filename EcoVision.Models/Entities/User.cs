using EcoVision.Models.Constants;

namespace EcoVision.Models.Entities;

public class User
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = null!;

    // Always stored lowercase and trimmed
    public string Email { get; set; } = null!;

    // Only the BCrypt hash is stored, never the plain password
    public string PasswordHash { get; set; } = null!;

    // Matches CK_Users_Role: "User" or "Admin"
    public string Role { get; set; } = RoleNames.User;

    public bool IsEmailVerified { get; set; }

    // Satisfies CK_Users_Weight (20.00..300.00) and CK_Users_Age (10..110)
    public decimal WeightKg { get; set; } = 70.00m;
    public int AgeYears { get; set; } = 21;
    public string? City { get; set; }

    public string EulaVersionAccepted { get; set; } = "v1.0";
    public DateTime EulaAcceptedAt { get; set; }

    // Changes whenever we want every issued JWT for this user to stop working
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<AuthToken> AuthTokens { get; set; } = new List<AuthToken>();
    public ICollection<MediaSubmission> MediaSubmissions { get; set; } = new List<MediaSubmission>();
    public ICollection<CarbonCalculation> CarbonCalculations { get; set; } = new List<CarbonCalculation>();
    public ICollection<DailyMeterReading> RecordedMeterReadings { get; set; } = new List<DailyMeterReading>();
    public ICollection<MonthlyUtilityBill> EnteredUtilityBills { get; set; } = new List<MonthlyUtilityBill>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
