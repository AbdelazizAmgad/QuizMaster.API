namespace QuizMaster.API.Areas.Attempts.DTOs.Responses
{
    public class AttemptResultResponse
    {
        public Guid AttemptId { get; set; }

        public Guid QuizId { get; set; }

        public string QuizTitle { get; set; } = string.Empty;

        public int AttemptNumber { get; set; }

        public int MaxAttempts { get; set; }

        public int TotalQuestions { get; set; }

        public int CorrectAnswers { get; set; }

        public int WrongAnswers { get; set; }

        public int UnansweredQuestions { get; set; }

        public double Score { get; set; }

        public int TotalPoints { get; set; }

        public double Percentage { get; set; }

        public int PassingScore { get; set; }

        public bool IsPassed { get; set; }

        public string Status => IsPassed ? "Passed" : "Failed";

        public DateTime StartedAt { get; set; }

        public DateTime SubmittedAt { get; set; }

        public int TimeTakenInSeconds { get; set; }

        public bool IsTimeExpired { get; set; }
    }
}