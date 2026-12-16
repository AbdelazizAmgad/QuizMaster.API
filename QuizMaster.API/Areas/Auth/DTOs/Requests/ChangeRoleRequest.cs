using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Auth.DTOs.Requests
{
    public class ChangeRoleRequest
    {
        [Required]
        public string NewRole { get; set; } = string.Empty;
    }
}
