namespace QuizMaster.API.Models
{
    public class Enrollment
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CourseId { get; set; }
        public Course? Course { get; set; }
        public Guid StudentId { get; set; }
        public ApplicationUser? Student { get; set; }
        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    }
}
