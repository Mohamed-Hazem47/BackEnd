using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users", tb =>
        {
            tb.HasTrigger("TR_Users_PreventHardDelete");
            tb.UseSqlOutputClause(false);
            tb.HasCheckConstraint("CK_Users_Role", "[Role]=N'Admin' OR [Role]=N'User'");
            tb.HasCheckConstraint("CK_Users_Age", "[Age_Years]>=(10) AND [Age_Years]<=(110)");
            tb.HasCheckConstraint("CK_Users_Weight", "[Weight_kg]>=(20.00) AND [Weight_kg]<=(300.00)");
        });

        b.HasKey(x => x.UserId).HasName("PK_Users");

        b.Property(x => x.UserId)
            .HasColumnName("UserID")
            .HasDefaultValueSql("(newsequentialid())");

        b.Property(x => x.FullName).HasColumnName("FullName").IsRequired().HasMaxLength(150);
        b.Property(x => x.Email).HasColumnName("Email").IsRequired().HasMaxLength(256);
        b.Property(x => x.PasswordHash).HasColumnName("PasswordHash").IsRequired().HasMaxLength(500);
        b.Property(x => x.Role).HasColumnName("Role").IsRequired().HasMaxLength(20);
        b.Property(x => x.IsEmailVerified).HasColumnName("IsEmailVerified").HasDefaultValue(false);
        b.Property(x => x.WeightKg).HasColumnName("Weight_kg").HasPrecision(6, 2);
        b.Property(x => x.AgeYears).HasColumnName("Age_Years");
        b.Property(x => x.City).HasColumnName("City").HasMaxLength(100);
        b.Property(x => x.EulaVersionAccepted).HasColumnName("EulaVersionAccepted").IsRequired().HasMaxLength(20);
        b.Property(x => x.EulaAcceptedAt).HasColumnName("EulaAcceptedAt").HasColumnType("datetime2");
        b.Property(x => x.SecurityStamp).HasColumnName("SecurityStamp").IsRequired().HasMaxLength(32);
        b.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);
        b.Property(x => x.LastLoginAt).HasColumnName("LastLoginAt").HasColumnType("datetime2");
        b.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");
        b.Property(x => x.DeletedAt).HasColumnName("DeletedAt").HasColumnType("datetime2");

        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
    }
}
