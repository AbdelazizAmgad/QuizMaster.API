using System.ComponentModel.DataAnnotations;

namespace QuizMaster.API.Areas.Attempts.DTOs.Requests
{
    public class SaveAnswerRequest
    {
        [Required]
        public Guid QuestionId { get; set; }
        [Required]
        public Guid SelectedOptionId { get; set; }
    }
}
