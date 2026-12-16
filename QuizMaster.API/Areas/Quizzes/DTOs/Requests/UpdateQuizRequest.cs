using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Quizzes.DTOs.Requests
{
    public class UpdateQuizRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;

        [Range(1, 300)]
        public int DurationInMinutes { get; set; }

        [Range(1, 100)]
        public int? MaxAttempts { get; set; }

        [Range(1, 100)]
        public int? PassingScore { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }
    }
}