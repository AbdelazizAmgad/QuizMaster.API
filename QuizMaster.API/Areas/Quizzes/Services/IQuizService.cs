using QuizMaster.API.Areas.Quizzes.DTOs.Requests;
using QuizMaster.API.Areas.Quizzes.DTOs.Responses;

namespace QuizMaster.API.Areas.Quizzes.Services
{
    public interface IQuizService
    {
        Task<QuizResponse> CreateQuizAsync(
            Guid courseId,
            CreateQuizRequest request,
            Guid instructorId);

        Task<List<QuizResponse>> GetCourseQuizzesAsync(
            Guid courseId,
            Guid userId,
            string role);

        Task<QuizResponse> GetQuizByIdAsync(
            Guid quizId,
            Guid userId,
            string role);

        Task<QuizResponse> UpdateQuizAsync(
            Guid quizId,
            UpdateQuizRequest request,
            Guid instructorId);

        Task DeleteQuizAsync(
            Guid quizId,
            Guid instructorId);
    }
}