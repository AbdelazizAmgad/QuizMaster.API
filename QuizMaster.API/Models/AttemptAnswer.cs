namespace QuizMaster.API.Models
{
    public class AttemptAnswer
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid AttemptId { get; set; }
        public Attempt? Attempt { get; set; }
        public Guid QuestionId { get; set; }
        public Question? Question { get; set; }
        public Guid? SelectedOptionId { get; set; }
        public Option? SelectedOption { get; set; }
    }
}
