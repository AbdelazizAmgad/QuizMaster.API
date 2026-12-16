using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Enrollments.DTOs.Requests
{
    public class JoinCourseRequest
    {
        [Required]
        public string JoinCode { get; set; } = string.Empty;
    }
}
