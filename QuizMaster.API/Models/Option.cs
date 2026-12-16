namespace QuizMaster.API.Models
{
    public class Option
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
        public Guid QuestionId { get; set; }
        public Question? Question { get; set; }

    }
}
