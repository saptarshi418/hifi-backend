using Azure.Core;
using Core.Data;
using Core.Entities;
using Core.IServices.IAuth;
using Core.Result;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using StackExchange.Redis;
using System.Text;


namespace Core.Services.Auth
{
    public class UserAuthService:IUserAuthService
    {
        private const string purpose = "";   // label for OTP notes in Redis (used in Chunk 3)
        private const int PendingMinutes = 15;       // how long the user's details wait in Redis (Chunk 3)
        

        private readonly AppDbContext _context;
        private readonly IOtpService _otpService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IDatabase _redis;
        private readonly ITokenService _tokenService;

        private readonly IRefreshTokenService _refreshTokenService;

        public UserAuthService(
            AppDbContext context,
            IOtpService otpService,
            IPasswordHasher<User> passwordHasher,
            IConnectionMultiplexer redis ,
            ITokenService tokenService,
            IRefreshTokenService refreshTokenService)
        {
            _context = context;
            _otpService = otpService;
            _passwordHasher = passwordHasher;
            _redis = redis.GetDatabase();
            _tokenService = tokenService;
            _refreshTokenService = refreshTokenService;
        }


        public async Task<ServiceResultData<AuthTokens>> LoginUserAsync(string  email , string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return ServiceResultData<AuthTokens>.Fail("Email Id or Password can't be empty .");
            email = email.Trim().ToLowerInvariant() ;
            

            var requestedUser = await _context.Users.FromSql($@"
                    SELECT * FROM dbo.Users where Email={email} AND Is_Active=1 AND Is_deleted=0
                ").AsNoTracking()
                .FirstOrDefaultAsync();
            if (requestedUser is null)
                return ServiceResultData<AuthTokens>.Fail("Please verify and retry");



            if (requestedUser.Is_Suspended)
                return ServiceResultData<AuthTokens>.Fail("Your account is suspended ,please try to login after some days ");

            var check = _passwordHasher.VerifyHashedPassword(requestedUser, requestedUser.PasswordHash, password);
            if (check == PasswordVerificationResult.Failed)
                return ServiceResultData<AuthTokens>.Fail("Invalid email or password.");


            var token = _tokenService.CreateToken(requestedUser);
            var refreshToken = await _refreshTokenService.CreateAsync(requestedUser);

            return ServiceResultData<AuthTokens>.Ok(new AuthTokens
            {
                AccessToken = token,
                RefreshToken = refreshToken

            });

        }

    }
}
