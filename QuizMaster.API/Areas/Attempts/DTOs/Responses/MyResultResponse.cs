namespace QuizMaster.API.Areas.Attempts.DTOs.Responses
{
    public class MyResultResponse
    {
        public Guid AttemptId { get; set; }

        public Guid QuizId { get; set; }

        public string QuizTitle { get; set; } = string.Empty;

        public Guid CourseId { get; set; }

        public string CourseTitle { get; set; } = string.Empty;

        public double Score { get; set; }

        public int TotalPoints { get; set; }

        public double Percentage { get; set; }

        public int PassingScore { get; set; }

        public bool IsPassed { get; set; }

        public string Status => IsPassed ? "Passed" : "Failed";

        public DateTime StartedAt { get; set; }

        public DateTime SubmittedAt { get; set; }
    }
}