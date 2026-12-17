using System.Data;
using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Areas.Quizzes.DTOs.Requests;
using QuizMaster.API.Areas.Quizzes.DTOs.Responses;
using QuizMaster.API.Data;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.Exceptions;

namespace QuizMaster.API.Areas.Quizzes.Services
{
    public class QuestionService : IQuestionService
    {
        private readonly ApplicationDbContext _context;

        public QuestionService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Create Question
        public async Task<QuestionResponse> CreateQuestionAsync(
            Guid quizId,
            CreateQuestionRequest request,
            Guid instructorId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            await ValidateQuizOwnershipAsync(quizId, instructorId);
            await LockQuizAsync(quizId);
            await EnsureQuizIsEditableAsync(quizId);
            await ValidateDisplayOrderAsync(
                quizId,
                request.DisplayOrder);

            var question = new Question
            {
                QuizId = quizId,
                Text = request.Text.Trim(),
                QuestionType = request.QuestionType,
                Points = request.Points,
                DisplayOrder = request.DisplayOrder,

                Options = request.Options.Select(o => new Option
                {
                    Text = o.Text.Trim(),
                    IsCorrect = o.IsCorrect
                }).ToList()
            };

            _context.Set<Question>().Add(question);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return MapToResponse(question);
        }

        // Get All Questions
        public async Task<List<QuestionResponse>> GetQuizQuestionsAsync(
            Guid quizId,
            Guid instructorId)
        {
            await ValidateQuizOwnershipAsync(quizId, instructorId);

            var questions = await _context.Set<Question>()
                .AsNoTracking()
                .Where(q => q.QuizId == quizId &&
                            q.Quiz!.Course!.InstructorId == instructorId)
                .Include(q => q.Options)
                .OrderBy(q => q.DisplayOrder)
                .ToListAsync();

            return questions
                .Select(MapToResponse)
                .ToList();
        }

        // Get Question By Id
        public async Task<QuestionResponse> GetQuestionByIdAsync(
            Guid questionId,
            Guid instructorId)
        {
            var question = await _context.Set<Question>()
                .AsNoTracking()
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q =>
                    q.Id == questionId &&
                    q.Quiz!.Course!.InstructorId == instructorId);

            if (question == null)
                throw new KeyNotFoundException(
                    "Question not found.");

            return MapToResponse(question);
        }

        // Update Question
        public async Task<QuestionResponse> UpdateQuestionAsync(
            Guid questionId,
            UpdateQuestionRequest request,
            Guid instructorId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var question = await GetOwnedQuestionAsync(
                questionId,
                instructorId);

            await EnsureQuizIsEditableAsync(question.QuizId);

            await ValidateDisplayOrderAsync(
                question.QuizId,
                request.DisplayOrder,
                questionId);

            question.Text = request.Text.Trim();
            question.QuestionType = request.QuestionType;
            question.Points = request.Points;
            question.DisplayOrder = request.DisplayOrder;

            // Remove old options
            _context.Set<Option>().RemoveRange(question.Options);

            // Add new options
            question.Options = request.Options.Select(o => new Option
            {
                QuestionId = question.Id,
                Text = o.Text.Trim(),
                IsCorrect = o.IsCorrect
            }).ToList();

            _context.Set<Option>().AddRange(question.Options);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return MapToResponse(question);
        }

        // Delete Question
        public async Task DeleteQuestionAsync(
            Guid questionId,
            Guid instructorId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var question = await GetOwnedQuestionAsync(
                questionId,
                instructorId);

            await EnsureQuizIsEditableAsync(question.QuizId);

            _context.Set<Option>().RemoveRange(question.Options);

            _context.Set<Question>().Remove(question);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        // Validate Quiz Ownership
        private async Task ValidateQuizOwnershipAsync(
            Guid quizId,
            Guid instructorId)
        {
            var quiz = await _context.Quizzes
                .AsNoTracking()
                .Where(q => q.Id == quizId)
                .Select(q => new
                {
                    q.Id,
                    q.Course!.InstructorId
                })
                .FirstOrDefaultAsync();

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            if (quiz.InstructorId != instructorId)
                throw new ForbiddenException(
                    "You are not the owner of this quiz.");
        }

        // Get Question And Validate Ownership
        private async Task<Question> GetOwnedQuestionAsync(
    Guid questionId,
    Guid instructorId)
        {
            var quizId = await _context.Questions
                .Where(q => q.Id == questionId &&
                            q.Quiz!.Course!.InstructorId == instructorId)
                .Select(q => (Guid?)q.QuizId)
                .FirstOrDefaultAsync();

            if (quizId is null)
                throw new KeyNotFoundException("Question not found.");

            await LockQuizAsync(quizId.Value);

            return await _context.Questions
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == questionId)
                ?? throw new KeyNotFoundException("Question not found.");
        }
        private async Task LockQuizAsync(Guid quizId)
        {
            var quiz = await _context.QuizForUpdate(quizId)
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (quiz is null)
                throw new KeyNotFoundException("Quiz not found.");
        }

        // Prevent Changes After Attempts
        private async Task EnsureQuizIsEditableAsync(Guid quizId)
        {
            var hasAttempts = await _context.Quizzes
                .AnyAsync(q =>
                    q.Id == quizId &&
                    q.Attempts.Any());

            if (hasAttempts)
                throw new InvalidOperationException(
                    "Cannot modify questions after students have started the quiz.");
        }

        // Prevent Duplicate Display Order
        private async Task ValidateDisplayOrderAsync(
            Guid quizId,
            int displayOrder,
            Guid? excludedQuestionId = null)
        {
            var query = _context.Set<Question>()
                .Where(q =>
                    q.QuizId == quizId &&
                    q.DisplayOrder == displayOrder);

            if (excludedQuestionId.HasValue)
            {
                query = query.Where(q =>
                    q.Id != excludedQuestionId.Value);
            }

            if (await query.AnyAsync())
                throw new InvalidOperationException(
                    "This question order already exists in the quiz.");
        }

        // Mapping
        private static QuestionResponse MapToResponse(
            Question question)
        {
            return new QuestionResponse
            {
                Id = question.Id,
                Text = question.Text,
                QuestionType = question.QuestionType,
                Points = question.Points,
                DisplayOrder = question.DisplayOrder,
                QuizId = question.QuizId,

                Options = question.Options.Select(o =>
                    new OptionResponse
                    {
                        Id = o.Id,
                        Text = o.Text,
                        IsCorrect = o.IsCorrect
                    }).ToList()
            };
        }
    }
}