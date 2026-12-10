namespace EcoVision.Models.Entities;

public class AuditLog
{
    public long AuditId { get; set; }
    public Guid? ActorUserId { get; set; }
    public User? ActorUser { get; set; }

    public string ActionType { get; set; } = null!;
    public string TargetEntity { get; set; } = null!;
    public string? CorrelationId { get; set; }

    // Matches CK_AuditLogs_Outcome: "Success" or "Failure"
    public string Outcome { get; set; } = null!;
    public string? IpAddress { get; set; }
    public DateTime LoggedAt { get; set; }
}
