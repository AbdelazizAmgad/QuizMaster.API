namespace QuizMaster.API.Areas.Enrollments.DTOs.Responses
{
    public class EnrollmentResponse
    {
        public Guid Id { get; set; }
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string JoinCode { get; set; } = string.Empty;

        public Guid StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;

        public DateTime EnrolledAt { get; set; }

    }
}
