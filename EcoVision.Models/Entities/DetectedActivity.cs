namespace EcoVision.Models.Entities;

public class DetectedActivity
{
    public long DetectionId { get; set; }
    public Guid SubmissionId { get; set; }
    public MediaSubmission Submission { get; set; } = null!;

    public string DetectedClass { get; set; } = null!;

    // Matches CK_DetectedActivities_Category: "Activity", "Food", "Room"
    public string Category { get; set; } = null!;
    public decimal QuantityOrDuration { get; set; }
    public decimal PortionMultiplier { get; set; } = 1.00m;
    public decimal ConfidenceScore { get; set; } = 1.0000m;
    public string AiModelVersion { get; set; } = null!;
    public DateTime DetectedAt { get; set; }
}
