using System.ComponentModel.DataAnnotations;

namespace Core.Dto.User
{
    public class CreateUserDto
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public required string UserName { get; set; }
        

        [Required]
        [EmailAddress]  
        public required string Email { get; set; }   // email 

        [Required]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,21}$",
        ErrorMessage = "Password must be at least 8 characters and maximum 21 characters include a letter, a number, and a special character (e.g., #, $, %).")]
        public required string Password { get; set; }

        [Required]
        [RegularExpression(@"^\+[1-9]\d{6,14}$",
            ErrorMessage = "Phone number must be in E.164 format (e.g., +910000000000).")]
        public required string PhoneNumber { get; set; }  // phone number 

        public DateOnly DOB { get; set; }
    }
}