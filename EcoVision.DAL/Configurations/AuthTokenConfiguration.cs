using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class AuthTokenConfiguration : IEntityTypeConfiguration<AuthToken>
{
    public void Configure(EntityTypeBuilder<AuthToken> b)
    {
        b.ToTable("AuthTokens", tb =>
        {
            tb.HasCheckConstraint(
                "CK_AuthTokens_TokenType",
                "[TokenType]=N'PasswordReset' OR [TokenType]=N'VerifyEmail' OR [TokenType]=N'Refresh'");
        });

        b.HasKey(x => x.TokenId).HasName("PK_AuthTokens");

        b.Property(x => x.TokenId).HasColumnName("TokenID").ValueGeneratedOnAdd();
        b.Property(x => x.UserId).HasColumnName("UserID");
        b.Property(x => x.TokenType).HasColumnName("TokenType").IsRequired().HasMaxLength(30);
        b.Property(x => x.TokenHash).HasColumnName("TokenHash").IsRequired().HasMaxLength(512);
        b.Property(x => x.ExpiresAt).HasColumnName("ExpiresAt").HasColumnType("datetime2");
        b.Property(x => x.IsRevoked).HasColumnName("IsRevoked").HasDefaultValue(false);
        b.Property(x => x.RevokedAt).HasColumnName("RevokedAt").HasColumnType("datetime2");
        b.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");
        b.Property(x => x.RowVersion).HasColumnName("RowVersion").IsRowVersion();

        b.HasIndex(x => new { x.UserId, x.TokenType }).HasDatabaseName("IX_AuthTokens_UserID_TokenType");
        b.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("UQ_AuthTokens_TokenHash");

        b.HasOne(x => x.User)
            .WithMany(u => u.AuthTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_AuthTokens_Users");
    }
}
