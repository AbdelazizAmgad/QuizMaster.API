using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Courses.DTOs.Requests
{
    public class CreateCourseRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;
    }
}
