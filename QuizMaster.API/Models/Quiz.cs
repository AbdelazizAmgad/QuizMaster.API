namespace QuizMaster.API.Models
{
    public class Quiz
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Title { get; set; } = string.Empty;

        public int DurationInMinutes { get; set; }

        public int MaxAttempts { get; set; } = 1;

        public int PassingScore { get; set; } = 50;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public Guid CourseId { get; set; }

        public Course? Course { get; set; }

        public ICollection<Question> Questions { get; set; }
            = new List<Question>();

        public ICollection<Attempt> Attempts { get; set; }
            = new List<Attempt>();
    }
}