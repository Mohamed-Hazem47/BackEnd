namespace EcoVision.Models.Entities;

public class MonthlyUtilityBill
{
    public int BillId { get; set; }
    public string FacilityZone { get; set; } = null!;
    public int BillingYear { get; set; }
    public int BillingMonth { get; set; }
    public decimal TotalKwh { get; set; }
    public decimal DailyAvgKwh { get; set; }
    public decimal TotalCo2eKg { get; set; }
    public string? ReceiptReference { get; set; }

    public Guid? EnteredByAdminId { get; set; }
    public User? EnteredByAdmin { get; set; }

    public DateTime CreatedAt { get; set; }
}
