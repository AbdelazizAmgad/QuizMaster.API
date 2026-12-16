using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;

namespace QuizMaster.API.Areas.Auth.DTOs.Responses
{
    public class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}
