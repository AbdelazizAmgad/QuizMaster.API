namespace QuizMaster.API.Areas.Quizzes.DTOs.Responses
{
    public class OptionResponse
    {
        public Guid Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
