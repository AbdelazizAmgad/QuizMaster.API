using QuizMaster.API.Areas.Quizzes.DTOs.Requests;
using QuizMaster.API.Areas.Quizzes.DTOs.Responses;

namespace QuizMaster.API.Areas.Quizzes.Services
{
    public interface IQuestionService
    {
        Task<QuestionResponse> CreateQuestionAsync(
            Guid quizId,
            CreateQuestionRequest request,
            Guid instructorId);

        Task<List<QuestionResponse>> GetQuizQuestionsAsync(
            Guid quizId,
            Guid instructorId);

        Task<QuestionResponse> GetQuestionByIdAsync(
            Guid questionId,
            Guid instructorId);

        Task<QuestionResponse> UpdateQuestionAsync(
            Guid questionId,
            UpdateQuestionRequest request,
            Guid instructorId);

        Task DeleteQuestionAsync(
            Guid questionId,
            Guid instructorId);
    }
}