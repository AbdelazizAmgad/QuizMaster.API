namespace QuizMaster.API.Areas.Quizzes.DTOs.Responses
{
    public class StudentQuestionResponse
    {
        public Guid Id { get; set; }

        public string Text { get; set; } = string.Empty;

        public string QuestionType { get; set; } = string.Empty;

        public int Points { get; set; }

        public int DisplayOrder { get; set; }

        public Guid? SelectedOptionId { get; set; }

        public List<StudentOptionResponse> Options { get; set; }
            = new();
    }
}