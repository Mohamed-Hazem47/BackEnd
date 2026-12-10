namespace EcoVision.Models.Entities;

public class CarbonCalculation
{
    public long CalculationId { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public Guid? SubmissionId { get; set; }
    public MediaSubmission? Submission { get; set; }

    public int FactorId { get; set; }
    public EmissionFactor Factor { get; set; } = null!;

    // Matches CK_CarbonCalculations_Scope: 2 or 3
    public int Scope { get; set; }
    public string InputSnapshotJson { get; set; } = null!;
    public decimal Co2eKg { get; set; }
    public DateTime CalculatedAt { get; set; }
}
