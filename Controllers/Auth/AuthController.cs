using Core.Data;
using Core.Dto.Auth;
using Core.IServices.IAuth;
using Core.Services.Auth;
using Core.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Core.Controllers.Auth
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string AccessCookie = "access_token";
        private const string RefreshCookie = "refresh_token";

        private readonly IUserAuthService _authService;
        private readonly JwtSettings _jwt;
        private readonly IRefreshTokenService _refreshTokenService;
        private readonly ITokenService _tokenService;
        private readonly AppDbContext _context;



        public AuthController(IUserAuthService authService, IOptions<JwtSettings> jwtOptions , 
            IRefreshTokenService refreshTokenService, AppDbContext context,
             ITokenService tokenService)
        {
            _authService = authService;
            _jwt = jwtOptions.Value;
            _refreshTokenService = refreshTokenService;
            _tokenService = tokenService;
            _context = context;


        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginUserDto dto)
        {
            var result = await _authService.LoginUserAsync(dto.Email, dto.Password);

            if (!result.Success)
                return Unauthorized(new { error = result.Error });

            Response.Cookies.Append(AccessCookie, result.Data!.AccessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddMinutes(_jwt.ExpiryMinutes)
            });

            Response.Cookies.Append(RefreshCookie, result.Data!.RefreshToken, new CookieOptions 
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddDays(7)

            });


            return Ok(new { message = "Login successful." });

        }


        [HttpPost("Refresh")]
        public async Task<IActionResult> Refresh()
        {
            if (!Request.Cookies.TryGetValue(RefreshCookie, out var refreshToken))
                return Unauthorized(new { message = "Refresh token missing." });


            var userId = await _refreshTokenService.VerifyAsync(refreshToken);

            if (userId == null)
                return Unauthorized(new { message = "Invalid or expired refresh token." });
            var user = await _context.Users.FromSql($@"
                    SELECT * FROM dbo.Users where Id={userId} AND Is_Active=1 AND Is_deleted=0 AND Is_Suspended=0
                ").AsNoTracking()
                .FirstOrDefaultAsync();

            if (user == null)
                return Unauthorized(new { message = "User account is inactive." });

            var newAccessToken = _tokenService.CreateToken(user);

            Response.Cookies.Append(AccessCookie, newAccessToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddMinutes(_jwt.ExpiryMinutes)
                });

            return Ok(new {message = "Access token refreshed successfully." });

        }


        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            if (Request.Cookies.TryGetValue(RefreshCookie, out var refreshToken))
            {
                await _refreshTokenService.RevokeAsync(refreshToken);
            }
            Response.Cookies.Delete(AccessCookie);
            Response.Cookies.Delete(RefreshCookie);

            return Ok(new { message = "Logot Successful." });
        }
    }
}
