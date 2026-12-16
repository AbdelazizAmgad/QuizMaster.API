namespace QuizMaster.API.Models
{
    public class Question
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Text { get; set; } = string.Empty;

        public string QuestionType { get; set; } = string.Empty;

        public int Points { get; set; } = 1;

        public int DisplayOrder { get; set; }

        public Guid QuizId { get; set; }

        public Quiz? Quiz { get; set; }

        public ICollection<Option> Options { get; set; } = new List<Option>();
    }
}