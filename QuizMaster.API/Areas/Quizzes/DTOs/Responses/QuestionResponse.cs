using Microsoft.Identity.Client;

namespace QuizMaster.API.Areas.Quizzes.DTOs.Responses
{
    public class QuestionResponse
    {
        public Guid Id { get; set;}
        public string Text { get; set; } = string.Empty;
        public string QuestionType { get; set; } = string.Empty;
        public int Points { get; set; }
        public int DisplayOrder { get; set; }
        public Guid QuizId { get; set; }
        public List<OptionResponse> Options { get; set; } = new();
    }
}
