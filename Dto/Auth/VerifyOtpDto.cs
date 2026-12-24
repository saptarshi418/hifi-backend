using System.ComponentModel.DataAnnotations;

namespace Core.Dto.Auth
{
    public class VerifyOtpDto
    {
        [Required]
        [EmailAddress]
        public required string Email { get; set; }


        [Required]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "OTP must be exactly 6 digits.")]

        public required string Otp { get; set; }
    }
}
