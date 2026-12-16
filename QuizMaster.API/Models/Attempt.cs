namespace QuizMaster.API.Models
{
    public class Attempt
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid QuizId { get; set; }
        public Quiz? Quiz { get; set; }
        public Guid StudentId { get; set; }
        public ApplicationUser? Student { get; set; }
        public double Score { get; set; } = 0.0;
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? SubmittedAt { get; set; }
        public ICollection<AttemptAnswer> Answers { get; set; } = new List<AttemptAnswer>();

    }
}
