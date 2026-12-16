using QuizMaster.API.Areas.Attempts.DTOs.Requests;
using QuizMaster.API.Areas.Attempts.DTOs.Responses;

namespace QuizMaster.API.Areas.Attempts.Services
{
    public interface IAttemptService
    {
        Task<StartAttemptResponse> StartQuizAsync(
            Guid quizId,
            Guid studentId);

        Task<SaveAnswerResponse> SaveAnswerAsync(
            Guid attemptId,
            SaveAnswerRequest request,
            Guid studentId);

        Task<StartAttemptResponse> GetAttemptAsync(
            Guid attemptId,
            Guid studentId);

        Task<AttemptResultResponse> SubmitQuizAsync(
            Guid attemptId,
            Guid studentId);

        Task<AttemptResultResponse> GetAttemptResultAsync(
            Guid attemptId,
            Guid studentId);

        Task<List<MyResultResponse>> GetMyResultsAsync(
            Guid studentId);

        Task<QuizReportResponse> GetQuizReportAsync(
            Guid quizId,
            Guid instructorId);
    }
}