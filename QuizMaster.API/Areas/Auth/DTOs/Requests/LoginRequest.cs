using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Auth.DTOs.Requests
{
    public class LoginRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required]
        public string Password { get; set; } = string.Empty;

    }
}
