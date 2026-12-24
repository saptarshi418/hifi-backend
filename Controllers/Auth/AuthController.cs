using Core.Dto.Auth;
using Core.IServices.IAuth;
using Core.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Core.Controllers.Auth
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string AccessCookie = "access_token";

        private readonly IUserAuthService _authService;
        private readonly JwtSettings _jwt;
        private const string RefreshCookie = "refresh_token";

        public AuthController(IUserAuthService authService, IOptions<JwtSettings> jwtOptions)
        {
            _authService = authService;
            _jwt = jwtOptions.Value;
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

    }
}
