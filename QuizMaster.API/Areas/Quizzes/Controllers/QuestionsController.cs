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
    [Authorize(Roles = Roles.Instructor)]
    public class QuestionsController : ControllerBase
    {
        private readonly IQuestionService _questionService;

        public QuestionsController(IQuestionService questionService)
        {
            _questionService = questionService;
        }

        // Create Question
        [HttpPost("~/api/Quizzes/{quizId:guid}/questions")]
        public async Task<IActionResult> CreateQuestion(
            Guid quizId,
            [FromBody] CreateQuestionRequest request)
        {
            var instructorId = GetInstructorId();

            var question = await _questionService.CreateQuestionAsync(
                quizId,
                request,
                instructorId);

            return CreatedAtAction(
                nameof(GetQuestionById),
                new { questionId = question.Id },
                question);
        }

        // Get All Quiz Questions
        [HttpGet("~/api/Quizzes/{quizId:guid}/questions")]
        public async Task<IActionResult> GetQuizQuestions(
            Guid quizId)
        {
            var instructorId = GetInstructorId();

            var questions = await _questionService
                .GetQuizQuestionsAsync(quizId, instructorId);

            return Ok(questions);
        }

        // Get Question By Id
        [HttpGet("{questionId:guid}")]
        public async Task<IActionResult> GetQuestionById(
            Guid questionId)
        {
            var instructorId = GetInstructorId();

            var question = await _questionService
                .GetQuestionByIdAsync(questionId, instructorId);

            return Ok(question);
        }

        // Update Question
        [HttpPut("{questionId:guid}")]
        public async Task<IActionResult> UpdateQuestion(
            Guid questionId,
            [FromBody] UpdateQuestionRequest request)
        {
            var instructorId = GetInstructorId();

            var question = await _questionService.UpdateQuestionAsync(
                questionId,
                request,
                instructorId);

            return Ok(question);
        }

        // Delete Question
        [HttpDelete("{questionId:guid}")]
        public async Task<IActionResult> DeleteQuestion(
            Guid questionId)
        {
            var instructorId = GetInstructorId();

            await _questionService.DeleteQuestionAsync(
                questionId,
                instructorId);

            return NoContent();
        }

        // Extract Instructor Id From JWT
        private Guid GetInstructorId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var instructorId))
                throw new UnauthorizedAccessException(
                    "Invalid user identity.");

            return instructorId;
        }
    }
}