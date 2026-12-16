namespace QuizMaster.API.Areas.Attempts.DTOs.Responses
{
    public class SaveAnswerResponse
    {
        public Guid AttemptId { get; set; }
        public Guid QuestionId { get; set; }
        public Guid SelectedOptionId { get; set; }
        public int AnsweredQuestions { get; set; }
        public int TotalQuestions { get; set; }
        public int RemainingQuestions { get; set; }
        public int RemainingSeconds { get; set; }
        public bool IsUpdated { get; set; }
    }
}
