namespace QuizMaster.API.Areas.Attempts.DTOs.Responses
{
    public class QuizReportResponse
    {
        public Guid QuizId { get; set; }

        public string QuizTitle { get; set; } = string.Empty;

        public string CourseTitle { get; set; } = string.Empty;

        public int TotalStudents { get; set; }

        public int TotalAttempts { get; set; }

        public int TotalPoints { get; set; }

        public int PassingScore { get; set; }

        public int PassedStudents { get; set; }

        public int FailedStudents { get; set; }

        public double PassRate { get; set; }

        public double HighestScore { get; set; }

        public double LowestScore { get; set; }

        public double AverageScore { get; set; }

        public double AveragePercentage { get; set; }

        public List<StudentResultResponse> Results { get; set; }
            = new();
    }
}