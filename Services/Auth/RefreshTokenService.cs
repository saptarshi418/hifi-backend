using Core.Data;
using Core.Entities;
using Core.IServices.IAuth;
using Core.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Data;

namespace Core.Services.Auth
{
    public class RefreshTokenService:IRefreshTokenService
    {
        private readonly AppDbContext _context;
        private readonly RefreshTokenSettings _settings;


        public RefreshTokenService(
            AppDbContext context ,
            IOptions<RefreshTokenSettings> options
            )
        {
            _context = context;
            _settings = options.Value;

        }
        public async Task<string> CreateAsync(User user)
        {
            // 1. Generate a new refresh token
            byte[] randomBytes = RandomNumberGenerator.GetBytes(64);
            string refreshToken = Convert.ToBase64String(randomBytes);

            // 2. Hash the new refresh token
            string tokenHash = HashToken(refreshToken);

            DateTime now = DateTime.UtcNow;
            DateTime expiryDate = now.AddDays(_settings.ExpiryDays);

            var refreshTokenLog = new RefreshTokenLog
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                CreatedAt = now,
                ExpiryDate = expiryDate
            };

            // 3. Start transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                // 4. Find and revoke the latest existing active token
                await _context.Database.ExecuteSqlInterpolatedAsync($@"
            WITH LatestToken AS
            (
                SELECT TOP 1 *
                FROM dbo.RefreshTokenLogs
                WHERE UserId = {user.Id}
                ORDER BY CreatedAt DESC, Id DESC
            )
            UPDATE LatestToken
            SET RevokedAt = {now},
                ReplacedTokenHashed = {tokenHash};
        ");

                // 5. Insert the new refresh token
                var inserted = await _context.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO dbo.RefreshTokenLogs
                (Id, UserId, TokenHash, CreatedAt, ExpiryDate)
            VALUES
                ({refreshTokenLog.Id},
                 {refreshTokenLog.UserId},
                 {refreshTokenLog.TokenHash},
                 {refreshTokenLog.CreatedAt},
                 {refreshTokenLog.ExpiryDate});
        ");

                if (inserted != 1)
                    throw new Exception("Failed to create refresh token.");

                // 6. Commit transaction
                await transaction.CommitAsync();

                return refreshToken;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Guid?> VerifyAsync(string refreshtoken)
        {
            if (string.IsNullOrWhiteSpace(refreshtoken))
                return null;

            var tokenHash = HashToken(refreshtoken);
            var now = DateTime.UtcNow;

            var userId = await _context.Database.SqlQuery<Guid>($@"
                SELECT UserId AS Value
                FROM RefreshTokenLogs
                WHERE TokenHash = {tokenHash}
                  AND RevokedAt IS NULL
                  AND ExpiryDate > {now}")
                .SingleOrDefaultAsync();

            return userId == Guid.Empty ? null : userId;


        }

        public async Task<bool> RevokeAsync(string refreshToken)
        {
            var tokenHash = HashToken(refreshToken);

            var editedRow = await _context.Database.ExecuteSqlInterpolatedAsync($@"

                UPDATE dbo.RefreshTokenLogs SET RevokedAt = {DateTime.UtcNow} WHERE [TokenHash] = {tokenHash}
            ");

            return editedRow == 1;
        }

        private string HashToken(string token)
        {
            byte[] pepperBytes = Encoding.UTF8.GetBytes(_settings.Pepper);

            byte[] tokenBytes = Encoding.UTF8.GetBytes(token);
            byte[] hashBytes = HMACSHA256.HashData(pepperBytes, tokenBytes);

            return Convert.ToHexString(hashBytes);



        }
    }
}
