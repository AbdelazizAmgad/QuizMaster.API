using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Areas.Quizzes.DTOs.Requests;
using QuizMaster.API.Areas.Quizzes.DTOs.Responses;
using QuizMaster.API.Data;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.Constants;
using QuizMaster.API.Utilities.Exceptions;

namespace QuizMaster.API.Areas.Quizzes.Services
{
    public class QuizService : IQuizService
    {
        private readonly ApplicationDbContext _context;

        public QuizService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Create Quiz
        public async Task<QuizResponse> CreateQuizAsync(
            Guid courseId,
            CreateQuizRequest request,
            Guid instructorId)
        {
            var course = await _context.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == courseId);

            if (course == null)
                throw new KeyNotFoundException(
                    "Course not found.");

            if (course.InstructorId != instructorId)
                throw new ForbiddenException(
                    "You are not the owner of this course.");

            ValidateQuizDates(
                request.StartTime,
                request.EndTime,
                request.DurationInMinutes);

            var quiz = new Quiz
            {
                Title = request.Title.Trim(),
                DurationInMinutes = request.DurationInMinutes,
                MaxAttempts = request.MaxAttempts,
                PassingScore = request.PassingScore,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                CourseId = courseId
            };

            _context.Quizzes.Add(quiz);

            await _context.SaveChangesAsync();

            return new QuizResponse
            {
                Id = quiz.Id,
                Title = quiz.Title,
                DurationInMinutes = quiz.DurationInMinutes,
                MaxAttempts = quiz.MaxAttempts,
                PassingScore = quiz.PassingScore,
                StartTime = quiz.StartTime,
                EndTime = quiz.EndTime,
                CourseId = quiz.CourseId,
                CourseTitle = course.Title,
                QuestionsCount = 0,
                TotalPoints = 0
            };
        }

        // Get Course Quizzes
        public async Task<List<QuizResponse>> GetCourseQuizzesAsync(
            Guid courseId,
            Guid userId,
            string role)
        {
            await RequireCourseAccessAsync(
                courseId,
                userId,
                role);

            return await QuizViews()
                .Where(q => q.CourseId == courseId)
                .OrderBy(q => q.StartTime)
                .ToListAsync();
        }

        // Get Quiz By Id
        public async Task<QuizResponse> GetQuizByIdAsync(
            Guid quizId,
            Guid userId,
            string role)
        {
            var courseId = await _context.Quizzes
                .Where(q => q.Id == quizId)
                .Select(q => (Guid?)q.CourseId)
                .FirstOrDefaultAsync();

            if (courseId == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            await RequireCourseAccessAsync(
                courseId.Value,
                userId,
                role);

            var quiz = await QuizViews()
                .FirstOrDefaultAsync(q =>
                    q.Id == quizId &&
                    q.CourseId == courseId.Value);

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            return quiz;
        }

        // Update Quiz
        public async Task<QuizResponse> UpdateQuizAsync(
    Guid quizId,
    UpdateQuizRequest request,
    Guid instructorId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var quiz = await _context.QuizForUpdate(quizId)
                .Include(q => q.Course)
                .FirstOrDefaultAsync();

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            if (quiz.Course!.InstructorId != instructorId)
                throw new ForbiddenException(
                    "You are not the owner of this course.");

            var hasAttempts = await _context.Attempts
                .AnyAsync(a => a.QuizId == quizId);

            if (hasAttempts &&
                (quiz.DurationInMinutes != request.DurationInMinutes ||
                 quiz.StartTime != request.StartTime ||
                 quiz.EndTime != request.EndTime))
            {
                throw new InvalidOperationException(
                    "Cannot change quiz timing after attempts have started.");
            }

            if (hasAttempts &&
                request.PassingScore.HasValue &&
                request.PassingScore.Value != quiz.PassingScore)
            {
                throw new InvalidOperationException(
                    "Cannot change passing score after attempts have started.");
            }

            ValidateQuizDates(
                request.StartTime,
                request.EndTime,
                request.DurationInMinutes);

            quiz.Title = request.Title.Trim();

            quiz.DurationInMinutes = request.DurationInMinutes;

            quiz.MaxAttempts =
                request.MaxAttempts ?? quiz.MaxAttempts;

            quiz.PassingScore =
                request.PassingScore ?? quiz.PassingScore;

            quiz.StartTime = request.StartTime;

            quiz.EndTime = request.EndTime;

            await _context.SaveChangesAsync();

            var response = await QuizViews()
                .SingleAsync(q => q.Id == quizId);

            await transaction.CommitAsync();

            return response;
        }

        // Delete Quiz
        public async Task DeleteQuizAsync(
            Guid quizId,
            Guid instructorId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var quiz = await _context.QuizForUpdate(quizId)
                .Include(q => q.Course)
                .FirstOrDefaultAsync();

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            if (quiz.Course!.InstructorId != instructorId)
                throw new ForbiddenException(
                    "You are not the owner of this course.");

            var hasAttempts = await _context.Attempts
                .AnyAsync(a => a.QuizId == quizId);

            if (hasAttempts)
                throw new InvalidOperationException(
                    "Cannot delete a quiz that has attempts.");

            _context.Quizzes.Remove(quiz);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        // Validate Course Access
        private async Task RequireCourseAccessAsync(
            Guid courseId,
            Guid userId,
            string role)
        {
            var access = await _context.Courses
                .Where(c => c.Id == courseId)
                .Select(c => new
                {
                    c.InstructorId,

                    IsEnrolled = c.Enrollments
                        .Any(e => e.StudentId == userId)
                })
                .FirstOrDefaultAsync();

            if (access == null)
                throw new KeyNotFoundException(
                    "Course not found.");

            if (role == Roles.Instructor &&
                access.InstructorId == userId)
                return;

            if (role == Roles.Student &&
                access.IsEnrolled)
                return;

            throw new ForbiddenException(
                "You do not have access to this course.");
        }

        // Quiz Projection
        private IQueryable<QuizResponse> QuizViews()
        {
            return _context.Quizzes
                .AsNoTracking()
                .Select(q => new QuizResponse
                {
                    Id = q.Id,

                    Title = q.Title,

                    DurationInMinutes = q.DurationInMinutes,

                    MaxAttempts = q.MaxAttempts,

                    PassingScore = q.PassingScore,

                    StartTime = q.StartTime,

                    EndTime = q.EndTime,

                    CourseId = q.CourseId,

                    CourseTitle = q.Course!.Title,

                    QuestionsCount = q.Questions.Count,

                    TotalPoints = q.Questions
                        .Sum(question => (int?)question.Points) ?? 0
                });
        }

        // Validate Quiz Dates
        private static void ValidateQuizDates(
            DateTime startTime,
            DateTime endTime,
            int durationInMinutes)
        {
            if (startTime == default || endTime == default)
                throw new ArgumentException(
                    "Start time and end time are required.");

            if (endTime <= startTime)
                throw new ArgumentException(
                    "End time must be after start time.");

            var availableMinutes =
                (endTime - startTime).TotalMinutes;

            if (durationInMinutes > availableMinutes)
                throw new ArgumentException(
                    "Quiz duration cannot exceed the available time.");
        }
    }
}