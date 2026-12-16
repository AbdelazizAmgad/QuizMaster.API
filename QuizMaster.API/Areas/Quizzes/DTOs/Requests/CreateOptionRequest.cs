using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Quizzes.DTOs.Requests
{
    public class CreateOptionRequest
    {
        [Required]
        [MaxLength(500)]
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
