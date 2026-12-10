using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class MediaSubmissionConfiguration : IEntityTypeConfiguration<MediaSubmission>
{
    public void Configure(EntityTypeBuilder<MediaSubmission> b)
    {
        b.ToTable("MediaSubmissions", tb =>
        {
            tb.HasCheckConstraint(
                "CK_MediaSubmissions_SourceType",
                "[SourceType]=N'FacilityCam' OR [SourceType]=N'Gallery' OR [SourceType]=N'NativeCamera'");
            tb.HasCheckConstraint("CK_MediaSubmissions_MediaType", "[MediaType]='Video' OR [MediaType]=N'Image'");
            tb.HasCheckConstraint(
                "CK_MediaSubmissions_AIStatus",
                "[AIStatus]='Failed' OR [AIStatus]='Success' OR [AIStatus]=N'Pending'");
        });

        b.HasKey(x => x.SubmissionId).HasName("PK_MediaSubmissions");

        b.Property(x => x.SubmissionId)
            .HasColumnName("SubmissionID")
            .HasDefaultValueSql("(newsequentialid())");

        b.Property(x => x.UserId).HasColumnName("UserID");
        b.Property(x => x.ClientRequestId).HasColumnName("ClientRequestId").IsRequired().HasMaxLength(128);
        b.Property(x => x.SourceType).HasColumnName("SourceType").IsRequired().HasMaxLength(30);
        b.Property(x => x.MediaType).HasColumnName("MediaType").IsRequired().HasMaxLength(20);
        b.Property(x => x.AiStatus).HasColumnName("AIStatus").IsRequired().HasMaxLength(20).HasDefaultValue("Pending");
        b.Property(x => x.ErrorReason).HasColumnName("ErrorReason").HasMaxLength(500);
        b.Property(x => x.SubmittedAt).HasColumnName("SubmittedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");

        b.HasIndex(x => x.ClientRequestId).IsUnique().HasDatabaseName("UQ_MediaSubmissions_ClientRequestId");
        b.HasIndex(x => new { x.UserId, x.SubmittedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_MediaSubmissions_UserID_SubmittedAt");
        b.HasIndex(x => new { x.AiStatus, x.SubmittedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_MediaSubmissions_AIStatus_SubmittedAt");

        b.HasOne(x => x.User)
            .WithMany(u => u.MediaSubmissions)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_MediaSubmissions_Users");
    }
}
