using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizMaster.API.Areas.Attempts.DTOs.Requests;
using QuizMaster.API.Areas.Attempts.Services;
using QuizMaster.API.Utilities.Constants;

namespace QuizMaster.API.Areas.Attempts.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AttemptsController : ControllerBase
    {
        private readonly IAttemptService _attemptService;

        public AttemptsController(
            IAttemptService attemptService)
        {
            _attemptService = attemptService;
        }

        // Start Or Resume Quiz
        [Authorize(Roles = Roles.Student)]
        [HttpPost("~/api/Quizzes/{quizId:guid}/start")]
        public async Task<IActionResult> StartQuiz(
            Guid quizId)
        {
            var result = await _attemptService
                .StartQuizAsync(
                    quizId,
                    GetUserId());

            return Ok(result);
        }

        // Get Attempt
        [Authorize(Roles = Roles.Student)]
        [HttpGet("{attemptId:guid}")]
        public async Task<IActionResult> GetAttempt(
            Guid attemptId)
        {
            var result = await _attemptService
                .GetAttemptAsync(
                    attemptId,
                    GetUserId());

            return Ok(result);
        }

        // Save Answer
        [Authorize(Roles = Roles.Student)]
        [HttpPut("{attemptId:guid}/answers")]
        public async Task<IActionResult> SaveAnswer(
            Guid attemptId,
            [FromBody] SaveAnswerRequest request)
        {
            var result = await _attemptService
                .SaveAnswerAsync(
                    attemptId,
                    request,
                    GetUserId());

            return Ok(result);
        }

        // Submit Quiz
        [Authorize(Roles = Roles.Student)]
        [HttpPost("{attemptId:guid}/submit")]
        public async Task<IActionResult> SubmitQuiz(
            Guid attemptId)
        {
            var result = await _attemptService
                .SubmitQuizAsync(
                    attemptId,
                    GetUserId());

            return Ok(result);
        }

        // Get Attempt Result
        [Authorize(Roles = Roles.Student)]
        [HttpGet("{attemptId:guid}/result")]
        public async Task<IActionResult> GetAttemptResult(
            Guid attemptId)
        {
            var result = await _attemptService
                .GetAttemptResultAsync(
                    attemptId,
                    GetUserId());

            return Ok(result);
        }

        // Get My Results
        [Authorize(Roles = Roles.Student)]
        [HttpGet("my-results")]
        public async Task<IActionResult> GetMyResults()
        {
            var results = await _attemptService
                .GetMyResultsAsync(GetUserId());

            return Ok(results);
        }

        // Instructor Quiz Report
        [Authorize(Roles = Roles.Instructor)]
        [HttpGet("~/api/Quizzes/{quizId:guid}/results")]
        public async Task<IActionResult> GetQuizReport(
            Guid quizId)
        {
            var result = await _attemptService
                .GetQuizReportAsync(
                    quizId,
                    GetUserId());

            return Ok(result);
        }

        // Extract User Id From JWT
        private Guid GetUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var id))
                throw new UnauthorizedAccessException(
                    "Invalid user identity.");

            return id;
        }
    }
}