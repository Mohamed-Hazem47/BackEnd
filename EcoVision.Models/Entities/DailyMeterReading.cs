namespace EcoVision.Models.Entities;

public class DailyMeterReading
{
    public int ReadingId { get; set; }
    public string FacilityZone { get; set; } = null!;
    public DateOnly ReadingDate { get; set; }
    public decimal MeterValueKwh { get; set; }
    public decimal DeltaKwh { get; set; }
    public decimal Co2eKg { get; set; }

    public Guid? RecordedByAdminId { get; set; }
    public User? RecordedByAdmin { get; set; }

    public DateTime CreatedAt { get; set; }
}
