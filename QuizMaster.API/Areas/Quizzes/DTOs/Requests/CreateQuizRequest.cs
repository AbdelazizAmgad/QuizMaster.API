using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Quizzes.DTOs.Requests
{
    public class CreateQuizRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;

        [Range(1, 300)]
        public int DurationInMinutes { get; set; }

        [Range(1, 100)]
        public int MaxAttempts { get; set; } = 1;

        [Range(1, 100)]
        public int PassingScore { get; set; } = 50;

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }
    }
}