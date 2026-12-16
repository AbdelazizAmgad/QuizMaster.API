namespace QuizMaster.API.Areas.Quizzes.DTOs.Responses
{
    public class QuizResponse
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public int DurationInMinutes { get; set; }

        public int MaxAttempts { get; set; }

        public int PassingScore { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public Guid CourseId { get; set; }

        public string CourseTitle { get; set; } = string.Empty;

        public int QuestionsCount { get; set; }

        public int TotalPoints { get; set; }
    }
}