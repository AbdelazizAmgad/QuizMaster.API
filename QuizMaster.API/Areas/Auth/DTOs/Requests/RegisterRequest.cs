using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Auth.DTOs.Requests
{
    public class RegisterRequest
    {
        [Required]
        public string FirstName { get; set; } = string.Empty;
        [Required]
        public string LastName { get; set; } = string.Empty;
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required, MinLength(8)]
        public string Password { get; set; } = string.Empty;
        [Required, Compare("Password", ErrorMessage = "Password do not match!!")]
        public string ConfirmedPassword { get; set; } = string.Empty;

    }
}
