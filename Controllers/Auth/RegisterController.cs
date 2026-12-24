using Core.Dto.Auth;
using Core.Dto.User;
using Core.IServices.IAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Core.Controllers.Auth
{
    [Route("api/Auth/[controller]")]
    [ApiController]
    public class RegisterController : ControllerBase
    {
        private readonly IUserRegisterService _registerService;

        public RegisterController(IUserRegisterService registerService)
        {
            _registerService = registerService;
        }

        [HttpPost]
        public async Task<IActionResult> Start([FromBody] CreateUserDto dto)
        {
            var result = await _registerService.StartRegistrationAsync(dto);

            if (!result.Success)
                return BadRequest(new { error = result.Error });

            return Ok(new { message = "OTP sent. Please check your email." });
        }

        [HttpPost("verify")]
        public async Task<IActionResult> Verify([FromBody] VerifyOtpDto dto)
        {
            var result = await _registerService.CompleteUserRegistrationAsync(dto.Email, dto.Otp);

            if (!result.Success)
                return BadRequest(new { error = result.Error });

            return Ok(new { message = "Registration successful." });
        }



    }
}
