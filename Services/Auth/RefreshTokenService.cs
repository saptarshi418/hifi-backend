using Core.Data;
using Core.Entities;
using Core.IServices.IAuth;
using Core.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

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
            byte[] randomBytes = RandomNumberGenerator.GetBytes(64);
            string refreshToken = Convert.ToBase64String(randomBytes);

            string tokenHash = HashToken(refreshToken);


            DateTime expiryDate = DateTime.UtcNow.AddDays(_settings.ExpiryDays);

            //var id = Guid.NewGuid();
            var refreshTokenLog = new RefreshTokenLog
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                CreatedAt = DateTime.UtcNow,
                ExpiryDate = expiryDate,

            };

            var inserted = await _context.Database.ExecuteSqlInterpolatedAsync(
                $@"
                INSERT INTO RefreshTokenLogs (Id , UserId,TokenHash,CreatedAt, ExpiryDate ) VALUES 
                ({refreshTokenLog.Id} , {refreshTokenLog.UserId}, {refreshTokenLog.TokenHash} , {refreshTokenLog.CreatedAt} , {refreshTokenLog.ExpiryDate})

            ");

            if (inserted != 1)
                throw new Exception("Failed to create refresh token.");


            return refreshToken;
        }

        public async Task<bool> VerifyAsync(Guid userId, string refreshtoken)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(refreshtoken))
                return false;

            var tokenHash = HashToken(refreshtoken);
            var now = DateTime.UtcNow;

            var matches = await _context.Database.SqlQuery<int>($@"
                SELECT COUNT(*) AS Value
                FROM RefreshTokenLogs
                WHERE UserId = {userId}
                  AND TokenHash = {tokenHash}
                  AND RevokedAt IS NULL
                  AND ExpiryDate > {now}")
                .SingleAsync();

            return matches == 1;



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
