namespace EcoVision.Models.Entities;

public class EmissionFactor
{
    public int FactorId { get; set; }

    // Matches CK_EmissionFactors_Category: "Grid", "Food", "Activity", "Appliance"
    public string Category { get; set; } = null!;
    public string ClassCode { get; set; } = null!;
    public string Unit { get; set; } = null!;
    public decimal FactorValueKgCo2e { get; set; }
    public string Region { get; set; } = "Egypt";
    public string? SourceDocument { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CarbonCalculation> CarbonCalculations { get; set; } = new List<CarbonCalculation>();
}
