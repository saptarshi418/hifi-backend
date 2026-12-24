using System.ComponentModel.DataAnnotations;

namespace Core.Entities
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();  
        [Required]
        public required string UserName { get; set; }
        

        [Required]
        [EmailAddress]
        
        public required  string Email { get; set; }   // email 

        [Required]
        [RegularExpression(@"^\+[1-9]\d{6,14}$",
            ErrorMessage = "Phone number must be in E.164 format (e.g., +919876543210).")]
        public required string PhoneNumber { get; set; }  // phone number 

        public DateOnly DOB { get; set; }     // dot of birth to verify the user age

        [Required]
        public required string PasswordHash { get; set; } // hashed pass



        public DateTime Create_at { get; set; } // creation date
        public DateTime Last_Edited { get; set; }   // last updated user profile
        public bool Is_SupuerUser { get; set; }   // super user or not mainly for admin
        public bool Is_Suspended { get; set; }   // accounts suspended

        public bool Is_Active { get; set; }   // for check activate deactivate accounts 
        public bool Is_deleted { get; set; }   // permanetly delete user 


    }
}
