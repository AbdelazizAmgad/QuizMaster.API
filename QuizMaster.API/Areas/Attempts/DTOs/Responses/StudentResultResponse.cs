namespace QuizMaster.API.Areas.Attempts.DTOs.Responses
{
    public class StudentResultResponse
    {
        public Guid AttemptId { get; set; }

        public Guid StudentId { get; set; }

        public string StudentName { get; set; } = string.Empty;

        public double Score { get; set; }

        public int TotalPoints { get; set; }

        public double Percentage { get; set; }

        public int PassingScore { get; set; }

        public bool IsPassed { get; set; }

        public string Status => IsPassed ? "Passed" : "Failed";

        public DateTime StartedAt { get; set; }

        public DateTime SubmittedAt { get; set; }

        public int TimeTakenInSeconds { get; set; }
    }
}