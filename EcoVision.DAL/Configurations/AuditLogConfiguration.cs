using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs", tb =>
        {
            tb.HasTrigger("TR_AuditLogs_Immutable");
            tb.UseSqlOutputClause(false);
            tb.HasCheckConstraint("CK_AuditLogs_Outcome", "[Outcome]=N'Failure' OR [Outcome]=N'Success'");
        });

        b.HasKey(x => x.AuditId).HasName("PK_AuditLogs");

        b.Property(x => x.AuditId).HasColumnName("AuditID").ValueGeneratedOnAdd();
        b.Property(x => x.ActorUserId).HasColumnName("ActorUserID");
        b.Property(x => x.ActionType).HasColumnName("ActionType").IsRequired().HasMaxLength(100);
        b.Property(x => x.TargetEntity).HasColumnName("TargetEntity").IsRequired().HasMaxLength(120);
        b.Property(x => x.CorrelationId).HasColumnName("CorrelationId").HasMaxLength(128);
        b.Property(x => x.Outcome).HasColumnName("Outcome").IsRequired().HasMaxLength(20);
        b.Property(x => x.IpAddress).HasColumnName("IPAddress").HasMaxLength(64);
        b.Property(x => x.LoggedAt).HasColumnName("LoggedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");

        b.HasIndex(x => new { x.ActorUserId, x.LoggedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_AuditLogs_ActorUserID_LoggedAt");
        b.HasIndex(x => x.LoggedAt)
            .IsDescending()
            .HasDatabaseName("IX_AuditLogs_LoggedAt");
        b.HasIndex(x => x.CorrelationId)
            .HasFilter("[CorrelationId] IS NOT NULL")
            .HasDatabaseName("IX_AuditLogs_CorrelationId");

        b.HasOne(x => x.ActorUser)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_AuditLogs_ActorUser");
    }
}
