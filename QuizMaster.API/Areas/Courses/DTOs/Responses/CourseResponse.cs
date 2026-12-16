using System.Text.Json.Serialization;

namespace QuizMaster.API.Areas.Courses.DTOs.Responses
{
    public class CourseResponse
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? JoinCode { get; set; }

        public Guid InstructorId { get; set; }

        public string InstructorName { get; set; } = string.Empty;
    }
}