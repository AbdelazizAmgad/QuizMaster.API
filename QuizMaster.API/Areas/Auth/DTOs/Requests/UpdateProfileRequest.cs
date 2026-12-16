using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Auth.DTOs.Requests
{
    public class UpdateProfileRequest
    {
        [Required(ErrorMessage = "First name is required")]
        public string FirstName { get; set; } = string.Empty;
        [Required(ErrorMessage = "Last name is required")]
        public string LastName { get; set; } = string.Empty;

        public string? ProfilePictureUrl { get; set; }


    }
}
