namespace EcoVision.Models.Entities;

public class MediaSubmission
{
    public Guid SubmissionId { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string ClientRequestId { get; set; } = null!;

    // Matches CK_MediaSubmissions_SourceType: "NativeCamera", "Gallery", "FacilityCam"
    public string SourceType { get; set; } = null!;

    // Matches CK_MediaSubmissions_MediaType: "Image", "Video"
    public string MediaType { get; set; } = null!;

    // Matches CK_MediaSubmissions_AIStatus: "Pending", "Success", "Failed"
    public string AiStatus { get; set; } = "Pending";
    public string? ErrorReason { get; set; }
    public DateTime SubmittedAt { get; set; }

    public ICollection<DetectedActivity> DetectedActivities { get; set; } = new List<DetectedActivity>();
    public ICollection<CarbonCalculation> CarbonCalculations { get; set; } = new List<CarbonCalculation>();
}
