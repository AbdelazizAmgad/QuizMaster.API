namespace QuizMaster.API.Models
{
    public class Course
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string JoinCode { get; set; } = string.Empty;
        public Guid InstructorId { get; set; }
        public ApplicationUser? Instructor { get; set; }
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
    }
}
