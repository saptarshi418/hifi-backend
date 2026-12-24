namespace Core.Entities
{
    public class RefreshTokenLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }

        public required string TokenHash { get; set; }          // SHA-256 of the raw token (64 hex chars)

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiryDate { get; set; }                // e.g. CreatedAt + 7 days

        public DateTime? RevokedAt { get; set; }                // null = still valid
        public string? ReplacedTokenHashed { get; set; }        // hash of the token that replaced this one

        public User User { get; set; } = null!;
    }
}