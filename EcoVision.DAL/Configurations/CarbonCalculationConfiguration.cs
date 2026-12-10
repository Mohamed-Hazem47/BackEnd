using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class CarbonCalculationConfiguration : IEntityTypeConfiguration<CarbonCalculation>
{
    public void Configure(EntityTypeBuilder<CarbonCalculation> b)
    {
        b.ToTable("CarbonCalculations", tb =>
        {
            tb.HasTrigger("TR_CarbonCalculations_Immutable");
            tb.UseSqlOutputClause(false);
            tb.HasCheckConstraint("CK_CarbonCalculations_Scope", "[Scope]=(3) OR [Scope]=(2)");
            tb.HasCheckConstraint("CK_CarbonCalculations_CO2e", "[CO2e_kg]>=(0)");
            tb.HasCheckConstraint("CK_CarbonCalculations_InputSnapshotJSON", "isjson([InputSnapshotJSON])=(1)");
        });

        b.HasKey(x => x.CalculationId).HasName("PK_CarbonCalculations");

        b.Property(x => x.CalculationId).HasColumnName("CalculationID").ValueGeneratedOnAdd();
        b.Property(x => x.UserId).HasColumnName("UserID");
        b.Property(x => x.SubmissionId).HasColumnName("SubmissionID");
        b.Property(x => x.FactorId).HasColumnName("FactorID");
        b.Property(x => x.Scope).HasColumnName("Scope");
        b.Property(x => x.InputSnapshotJson).HasColumnName("InputSnapshotJSON").IsRequired();
        b.Property(x => x.Co2eKg).HasColumnName("CO2e_kg").HasPrecision(18, 6);
        b.Property(x => x.CalculatedAt).HasColumnName("CalculatedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");

        b.HasIndex(x => new { x.Scope, x.CalculatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_CarbonCalculations_Scope_CalculatedAt");
        b.HasIndex(x => new { x.UserId, x.CalculatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_CarbonCalculations_UserID_CalculatedAt");
        b.HasIndex(x => x.SubmissionId)
            .HasFilter("[SubmissionID] IS NOT NULL")
            .HasDatabaseName("IX_CarbonCalculations_SubmissionID");
        b.HasIndex(x => x.FactorId).HasDatabaseName("IX_CarbonCalculations_FactorID");

        b.HasOne(x => x.User)
            .WithMany(u => u.CarbonCalculations)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_CarbonCalculations_Users");

        b.HasOne(x => x.Submission)
            .WithMany(s => s.CarbonCalculations)
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_CarbonCalculations_MediaSubmissions");

        b.HasOne(x => x.Factor)
            .WithMany(f => f.CarbonCalculations)
            .HasForeignKey(x => x.FactorId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_CarbonCalculations_EmissionFactors");
    }
}
