using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizMaster.API.Areas.Quizzes.DTOs.Requests;
using QuizMaster.API.Areas.Quizzes.Services;
using QuizMaster.API.Utilities.Constants;

namespace QuizMaster.API.Areas.Quizzes.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class QuizzesController : ControllerBase
    {
        private readonly IQuizService _quizService;

        public QuizzesController(IQuizService quizService)
        {
            _quizService = quizService;
        }

        // Create Quiz
        [HttpPost("~/api/Courses/{courseId:guid}/quizzes")]
        [Authorize(Roles = Roles.Instructor)]
        public async Task<IActionResult> CreateQuiz(
            Guid courseId,
            [FromBody] CreateQuizRequest request)
        {
            var instructorId = GetUserId();

            var quiz = await _quizService.CreateQuizAsync(
                courseId,
                request,
                instructorId);

            return Ok(quiz);
        }

        // Get Course Quizzes
        [HttpGet("~/api/Courses/{courseId:guid}/quizzes")]
        public async Task<IActionResult> GetCourseQuizzes(
            Guid courseId)
        {
            var quizzes = await _quizService
                .GetCourseQuizzesAsync(
                    courseId,
                    GetUserId(),
                    GetUserRole());

            return Ok(quizzes);
        }

        // Get Quiz By Id
        [HttpGet("{quizId:guid}")]
        public async Task<IActionResult> GetQuizById(
            Guid quizId)
        {
            var quiz = await _quizService.GetQuizByIdAsync(
                quizId,
                GetUserId(),
                GetUserRole());

            return Ok(quiz);
        }

        // Update Quiz
        [HttpPut("{quizId:guid}")]
        [Authorize(Roles = Roles.Instructor)]
        public async Task<IActionResult> UpdateQuiz(
            Guid quizId,
            [FromBody] UpdateQuizRequest request)
        {
            var instructorId = GetUserId();

            var quiz = await _quizService.UpdateQuizAsync(
                quizId,
                request,
                instructorId);

            return Ok(quiz);
        }

        // Delete Quiz
        [HttpDelete("{quizId:guid}")]
        [Authorize(Roles = Roles.Instructor)]
        public async Task<IActionResult> DeleteQuiz(
            Guid quizId)
        {
            var instructorId = GetUserId();

            await _quizService.DeleteQuizAsync(
                quizId,
                instructorId);

            return NoContent();
        }

        // Get Current User Id
        private Guid GetUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var id))
                throw new UnauthorizedAccessException(
                    "Invalid user identity.");

            return id;
        }

        // Get Current User Role
        private string GetUserRole()
        {
            return User.FindFirstValue(ClaimTypes.Role)
                ?? throw new UnauthorizedAccessException(
                    "Invalid user role.");
        }
    }
}