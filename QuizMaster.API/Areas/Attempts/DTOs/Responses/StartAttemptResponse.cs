using QuizMaster.API.Areas.Quizzes.DTOs.Responses;

namespace QuizMaster.API.Areas.Attempts.DTOs.Responses
{
    public class StartAttemptResponse
    {
        public Guid AttemptId { get; set; }

        public Guid QuizId { get; set; }

        public string QuizTitle { get; set; } = string.Empty;

        public int PassingScore { get; set; }

        public int AttemptNumber { get; set; }

        public int MaxAttempts { get; set; }

        public int DurationInMinutes { get; set; }

        public DateTime StartedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public int RemainingSeconds { get; set; }

        public int TotalPoints { get; set; }

        public int QuestionsCount { get; set; }

        public int AnsweredQuestions { get; set; }

        public int RemainingQuestions { get; set; }

        public bool IsResumed { get; set; }

        public List<StudentQuestionResponse> Questions { get; set; }
            = new();
    }
}