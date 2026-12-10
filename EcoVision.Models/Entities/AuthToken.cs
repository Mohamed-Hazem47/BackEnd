namespace EcoVision.Models.Entities;

public class AuthToken
{
    public long TokenId { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // Matches CK_AuthTokens_TokenType: "Refresh", "VerifyEmail", "PasswordReset"
    public string TokenType { get; set; } = null!;

    // SHA-256 of the raw token. The raw token only ever exists on the client.
    public string TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Prevents two concurrent requests from consuming the same refresh/reset token.
    public byte[] RowVersion { get; set; } = [];
}
