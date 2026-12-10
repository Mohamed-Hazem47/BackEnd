using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class DetectedActivityConfiguration : IEntityTypeConfiguration<DetectedActivity>
{
    public void Configure(EntityTypeBuilder<DetectedActivity> b)
    {
        b.ToTable("DetectedActivities", tb =>
        {
            tb.HasCheckConstraint(
                "CK_DetectedActivities_Category",
                "[Category]='Room' OR [Category]='Food' OR [Category]=N'Activity'");
            tb.HasCheckConstraint("CK_DetectedActivities_Quantity", "[QuantityOrDuration]>=(0)");
            tb.HasCheckConstraint("CK_DetectedActivities_Portion", "[PortionMultiplier]>(0)");
            tb.HasCheckConstraint(
                "CK_DetectedActivities_ConfidenceScore",
                "[ConfidenceScore]>=(0.0000) AND [ConfidenceScore]<=(1.0000)");
        });

        b.HasKey(x => x.DetectionId).HasName("PK_DetectedActivities");

        b.Property(x => x.DetectionId).HasColumnName("DetectionID").ValueGeneratedOnAdd();
        b.Property(x => x.SubmissionId).HasColumnName("SubmissionID");
        b.Property(x => x.DetectedClass).HasColumnName("DetectedClass").IsRequired().HasMaxLength(120);
        b.Property(x => x.Category).HasColumnName("Category").IsRequired().HasMaxLength(30);
        b.Property(x => x.QuantityOrDuration).HasColumnName("QuantityOrDuration").HasPrecision(18, 4);
        b.Property(x => x.PortionMultiplier).HasColumnName("PortionMultiplier").HasPrecision(6, 2).HasDefaultValue(1.00m);
        b.Property(x => x.ConfidenceScore).HasColumnName("ConfidenceScore").HasPrecision(5, 4).HasDefaultValue(1.0000m);
        b.Property(x => x.AiModelVersion).HasColumnName("AIModelVersion").IsRequired().HasMaxLength(100);
        b.Property(x => x.DetectedAt).HasColumnName("DetectedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");

        b.HasIndex(x => x.SubmissionId).HasDatabaseName("IX_DetectedActivities_SubmissionID");

        b.HasOne(x => x.Submission)
            .WithMany(s => s.DetectedActivities)
            .HasForeignKey(x => x.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_DetectedActivities_MediaSubmissions");
    }
}
