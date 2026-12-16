using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Areas.Attempts.DTOs.Responses;
using QuizMaster.API.Areas.Quizzes.DTOs.Responses;
using QuizMaster.API.Data;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.Exceptions;
using QuizMaster.API.Areas.Attempts.DTOs.Requests;

namespace QuizMaster.API.Areas.Attempts.Services
{
    public class AttemptService : IAttemptService
    {
        private readonly ApplicationDbContext _context;

        public AttemptService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<StartAttemptResponse> StartQuizAsync(
            Guid quizId,
            Guid studentId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // 1. Get Quiz and prevent concurrent starts
            var quiz = await _context.Quizzes
                .FromSqlInterpolated(
                    $"SELECT * FROM [Quizzes] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {quizId}")
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            // 2. Check Enrollment
            var isEnrolled = await _context.Enrollments
                .AnyAsync(e =>
                    e.CourseId == quiz.CourseId &&
                    e.StudentId == studentId);

            if (!isEnrolled)
                throw new ForbiddenException(
                    "You are not enrolled in this course.");

            // 3. Validate Quiz Time
            var now = DateTime.UtcNow;

            if (now < quiz.StartTime)
                throw new InvalidOperationException(
                    "The quiz has not started yet.");

            if (now >= quiz.EndTime)
                throw new InvalidOperationException(
                    "The quiz has already ended.");

            // 4. Get Questions Without Correct Answers
            var questions = await _context.Questions
                .AsNoTracking()
                .Where(q => q.QuizId == quizId)
                .OrderBy(q => q.DisplayOrder)
                .Select(q => new StudentQuestionResponse
                {
                    Id = q.Id,
                    Text = q.Text,
                    QuestionType = q.QuestionType,
                    Points = q.Points,
                    DisplayOrder = q.DisplayOrder,

                    Options = q.Options
                        .OrderBy(o => o.Id)
                        .Select(o => new StudentOptionResponse
                        {
                            Id = o.Id,
                            Text = o.Text
                        }).ToList()
                })
                .ToListAsync();

            if (questions.Count == 0)
                throw new InvalidOperationException(
                    "This quiz has no questions.");

            // 5. Get Previous Attempts
            var attempts = await _context.Attempts
                .Where(a =>
                    a.QuizId == quizId &&
                    a.StudentId == studentId)
                .OrderByDescending(a => a.StartedAt)
                .ToListAsync();

            now = DateTime.UtcNow;

            if (now >= quiz.EndTime)
                throw new InvalidOperationException(
                    "The quiz has already ended.");

            // 6. Check For Active Attempt
            var activeAttempt = attempts.FirstOrDefault(a =>
                a.SubmittedAt == null &&
                CalculateExpiration(
                    a.StartedAt,
                    quiz.DurationInMinutes,
                    quiz.EndTime) > now);

            if (activeAttempt != null)
            {
                await RestoreAnswersAsync(
                    activeAttempt.Id,
                    questions);

                await transaction.CommitAsync();

                return MapToResponse(
                    activeAttempt,
                    quiz,
                    questions,
                    attempts.Count,
                    true);
            }

            // 7. Check Maximum Attempts
            if (attempts.Count >= quiz.MaxAttempts)
                throw new InvalidOperationException(
                    "You have reached the maximum number of attempts.");

            // 8. Create New Attempt
            var attempt = new Attempt
            {
                Id = Guid.NewGuid(),
                QuizId = quizId,
                StudentId = studentId,
                StartedAt = now,
                SubmittedAt = null,
                Score = 0
            };

            _context.Attempts.Add(attempt);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            // 9. Return Attempt
            return MapToResponse(
                attempt,
                quiz,
                questions,
                attempts.Count + 1,
                false);
        }

        public async Task<SaveAnswerResponse> SaveAnswerAsync(
             Guid attemptId,
             SaveAnswerRequest request,
             Guid studentId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // 1. Validate Request
            if (request.QuestionId == Guid.Empty ||
                request.SelectedOptionId == Guid.Empty)
            {
                throw new ArgumentException(
                    "QuestionId and SelectedOptionId are required.");
            }

            // 2. Get Attempt
            var attempt = await _context.Attempts
                .FromSqlInterpolated(
                    $"SELECT * FROM [Attempts] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {attemptId}")
                .FirstOrDefaultAsync();

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Attempt not found.");

            // 3. Validate Ownership
            if (attempt.StudentId != studentId)
                throw new ForbiddenException(
                    "You cannot access this attempt.");

            // 4. Check Submission
            if (attempt.SubmittedAt != null)
                throw new InvalidOperationException(
                    "This attempt has already been submitted.");

            // 5. Get Quiz
            var quiz = await _context.Quizzes
                .AsNoTracking()
                .FirstOrDefaultAsync(q => q.Id == attempt.QuizId);

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            // 6. Check Remaining Time
            var expiresAt = CalculateExpiration(
                attempt.StartedAt,
                quiz.DurationInMinutes,
                quiz.EndTime);

            if (DateTime.UtcNow >= expiresAt)
                throw new InvalidOperationException(
                    "The attempt time has expired.");

            // 7. Validate Question And Option
            var validOption = await _context.Options
                .AnyAsync(o =>
                    o.Id == request.SelectedOptionId &&
                    o.QuestionId == request.QuestionId &&
                    o.Question!.QuizId == attempt.QuizId);

            if (!validOption)
                throw new ArgumentException(
                    "Invalid question or selected option.");

            // 8. Check Existing Answer
            var existingAnswer = await _context.AttemptAnswers
                .FirstOrDefaultAsync(a =>
                    a.AttemptId == attemptId &&
                    a.QuestionId == request.QuestionId);

            var isUpdated = existingAnswer != null;

            // 9. Insert Or Update Answer
            if (existingAnswer == null)
            {
                var answer = new AttemptAnswer
                {
                    Id = Guid.NewGuid(),
                    AttemptId = attemptId,
                    QuestionId = request.QuestionId,
                    SelectedOptionId = request.SelectedOptionId
                };

                _context.AttemptAnswers.Add(answer);
            }
            else
            {
                existingAnswer.SelectedOptionId =
                    request.SelectedOptionId;
            }

            if (DateTime.UtcNow >= expiresAt)
                throw new InvalidOperationException(
                    "The attempt time has expired.");

            await _context.SaveChangesAsync();

            // 10. Calculate Progress
            var totalQuestions = await _context.Questions
                .CountAsync(q => q.QuizId == attempt.QuizId);

            var answeredQuestions = await _context.AttemptAnswers
                .CountAsync(a =>
                    a.AttemptId == attemptId &&
                    a.SelectedOptionId != null);

            var remainingSeconds = Math.Max(
                0,
                (int)Math.Ceiling(
                    (expiresAt - DateTime.UtcNow).TotalSeconds));

            await transaction.CommitAsync();

            // 11. Return Response
            return new SaveAnswerResponse
            {
                AttemptId = attemptId,
                QuestionId = request.QuestionId,
                SelectedOptionId = request.SelectedOptionId,

                AnsweredQuestions = answeredQuestions,

                TotalQuestions = totalQuestions,

                RemainingQuestions =
                    totalQuestions - answeredQuestions,

                RemainingSeconds = remainingSeconds,

                IsUpdated = isUpdated
            };
        }

        public async Task<StartAttemptResponse> GetAttemptAsync(
    Guid attemptId,
    Guid studentId)
        {
            // 1. Get Attempt
            var attempt = await _context.Attempts
                .AsNoTracking()
                .Include(a => a.Quiz)
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Attempt not found.");

            // 2. Validate Ownership
            if (attempt.StudentId != studentId)
                throw new ForbiddenException(
                    "You cannot access this attempt.");

            // 3. Validate Submission
            if (attempt.SubmittedAt != null)
                throw new InvalidOperationException(
                    "This attempt has already been submitted.");

            var quiz = attempt.Quiz
                ?? throw new KeyNotFoundException(
                    "Quiz not found.");

            // 4. Validate Enrollment
            var isEnrolled = await _context.Enrollments
                .AnyAsync(e =>
                    e.CourseId == quiz.CourseId &&
                    e.StudentId == studentId);

            if (!isEnrolled)
                throw new ForbiddenException(
                    "You are not enrolled in this course.");

            // 5. Validate Time
            var expiresAt = CalculateExpiration(
                attempt.StartedAt,
                quiz.DurationInMinutes,
                quiz.EndTime);

            if (DateTime.UtcNow >= expiresAt)
                throw new InvalidOperationException(
                    "The attempt time has expired.");

            // 6. Get Questions
            var questions = await _context.Questions
                .AsNoTracking()
                .Where(q => q.QuizId == quiz.Id)
                .OrderBy(q => q.DisplayOrder)
                .Select(q => new StudentQuestionResponse
                {
                    Id = q.Id,
                    Text = q.Text,
                    QuestionType = q.QuestionType,
                    Points = q.Points,
                    DisplayOrder = q.DisplayOrder,

                    Options = q.Options
                        .OrderBy(o => o.Id)
                        .Select(o => new StudentOptionResponse
                        {
                            Id = o.Id,
                            Text = o.Text
                        }).ToList()
                })
                .ToListAsync();

            // 7. Restore Saved Answers
            await RestoreAnswersAsync(attemptId, questions);

            // 8. Calculate Attempt Number
            var attemptNumber = await _context.Attempts
                .CountAsync(a =>
                    a.StudentId == studentId &&
                    a.QuizId == quiz.Id &&
                    a.StartedAt <= attempt.StartedAt);

            // 9. Return Response
            return MapToResponse(
                attempt,
                quiz,
                questions,
                attemptNumber,
                true);
        }

        private async Task RestoreAnswersAsync(
    Guid attemptId,
    List<StudentQuestionResponse> questions)
        {
            var savedAnswers = await _context.AttemptAnswers
                .AsNoTracking()
                .Where(a => a.AttemptId == attemptId)
                .ToDictionaryAsync(
                    a => a.QuestionId,
                    a => a.SelectedOptionId);

            foreach (var question in questions)
            {
                if (savedAnswers.TryGetValue(
                    question.Id,
                    out var selectedOptionId))
                {
                    question.SelectedOptionId = selectedOptionId;
                }
            }
        }

        // Calculate Attempt Expiration
        private static DateTime CalculateExpiration(
            DateTime startedAt,
            int durationInMinutes,
            DateTime quizEndTime)
        {
            var expiration = startedAt
                .AddMinutes(durationInMinutes);

            return expiration < quizEndTime
                ? expiration
                : quizEndTime;
        }

        // Map Attempt To Response
        private static StartAttemptResponse MapToResponse(
    Attempt attempt,
    Quiz quiz,
    List<StudentQuestionResponse> questions,
    int attemptNumber,
    bool isResumed)
        {
            var expiresAt = CalculateExpiration(
                attempt.StartedAt,
                quiz.DurationInMinutes,
                quiz.EndTime);

            var remainingSeconds = Math.Max(
                0,
                (int)Math.Ceiling(
                    (expiresAt - DateTime.UtcNow).TotalSeconds));

            var answeredQuestions = questions.Count(
                q => q.SelectedOptionId.HasValue);

            return new StartAttemptResponse
            {
                AttemptId = attempt.Id,

                QuizId = quiz.Id,

                QuizTitle = quiz.Title,

                AttemptNumber = attemptNumber,

                MaxAttempts = quiz.MaxAttempts,

                PassingScore = quiz.PassingScore,

                DurationInMinutes = quiz.DurationInMinutes,

                StartedAt = DateTime.SpecifyKind(
                    attempt.StartedAt,
                    DateTimeKind.Utc),

                ExpiresAt = DateTime.SpecifyKind(
                    expiresAt,
                    DateTimeKind.Utc),

                RemainingSeconds = remainingSeconds,

                TotalPoints = questions.Sum(q => q.Points),

                QuestionsCount = questions.Count,

                AnsweredQuestions = answeredQuestions,

                RemainingQuestions =
                    questions.Count - answeredQuestions,

                IsResumed = isResumed,

                Questions = questions
            };
        }

        private static bool HasPassed(
    double score,
    int totalPoints,
    int passingScore)
        {
            if (totalPoints <= 0)
                return false;

            return score * 100 >=
                   (double)passingScore * totalPoints;
        }

        public async Task<AttemptResultResponse> SubmitQuizAsync(
    Guid attemptId,
    Guid studentId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // 1. Get and lock attempt
            var attempt = await _context.Attempts
                .FromSqlInterpolated(
                    $"SELECT * FROM [Attempts] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {attemptId}")
                .FirstOrDefaultAsync();

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Attempt not found.");

            // 2. Validate ownership
            if (attempt.StudentId != studentId)
                throw new ForbiddenException(
                    "You cannot submit this attempt.");

            // 3. Get quiz
            var quiz = await _context.Quizzes
                .AsNoTracking()
                .FirstOrDefaultAsync(q => q.Id == attempt.QuizId);

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            // 4. Return existing result if already submitted
            if (attempt.SubmittedAt.HasValue)
            {
                var existingResult = await BuildResultAsync(
                    attempt,
                    quiz);

                await transaction.CommitAsync();

                return existingResult;
            }

            // 5. Calculate expiration
            var expiresAt = CalculateExpiration(
                attempt.StartedAt,
                quiz.DurationInMinutes,
                quiz.EndTime);

            var now = DateTime.UtcNow;

            // 6. Set submission time
            attempt.SubmittedAt = now >= expiresAt
                ? expiresAt
                : now;

            // 7. Calculate result
            var result = await BuildResultAsync(
                attempt,
                quiz,
                calculateScore: true);

            // 8. Save score
            attempt.Score = result.Score;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return result;
        }

        private async Task<AttemptResultResponse> BuildResultAsync(
    Attempt attempt,
    Quiz quiz,
    bool calculateScore = false)
        {
            // 1. Get Quiz Questions
            var questions = await _context.Questions
                .AsNoTracking()
                .Where(q => q.QuizId == quiz.Id)
                .Select(q => new
                {
                    q.Id,
                    q.Points
                })
                .ToListAsync();

            if (questions.Count == 0)
                throw new InvalidOperationException(
                    "This quiz has no questions.");

            // 2. Get Saved Answers
            var answers = await _context.AttemptAnswers
                .AsNoTracking()
                .Where(a =>
                    a.AttemptId == attempt.Id &&
                    a.SelectedOptionId != null)
                .Select(a => new
                {
                    a.QuestionId,

                    IsCorrect =
                        a.SelectedOption != null &&
                        a.SelectedOption.QuestionId == a.QuestionId &&
                        a.SelectedOption.IsCorrect
                })
                .ToDictionaryAsync(
                    a => a.QuestionId,
                    a => a.IsCorrect);

            // 3. Initialize Counters
            int correctAnswers = 0;
            int wrongAnswers = 0;
            int unansweredQuestions = 0;

            double calculatedScore = 0;

            // 4. Automatic Grading
            foreach (var question in questions)
            {
                if (!answers.TryGetValue(
                    question.Id,
                    out var isCorrect))
                {
                    unansweredQuestions++;
                    continue;
                }

                if (isCorrect)
                {
                    correctAnswers++;
                    calculatedScore += question.Points;
                }
                else
                {
                    wrongAnswers++;
                }
            }

            // 5. Calculate Total Points
            var totalPoints = questions.Sum(q => q.Points);

            var score = calculateScore
                ? calculatedScore
                : attempt.Score;

            // 6. Calculate Percentage
            var percentage = totalPoints > 0
                ? Math.Round(
                    (score / totalPoints) * 100,
                    2)
                : 0;

            // 7. Determine Pass Or Fail
            var isPassed = HasPassed(
                score,
                totalPoints,
                quiz.PassingScore);

            // 8. Calculate Attempt Number
            var attemptNumber = await _context.Attempts
                .CountAsync(a =>
                    a.QuizId == attempt.QuizId &&
                    a.StudentId == attempt.StudentId &&
                    a.StartedAt <= attempt.StartedAt);

            // 9. Calculate Time Taken
            var submittedAt = attempt.SubmittedAt
                ?? throw new InvalidOperationException(
                    "Attempt has not been submitted.");

            var timeTaken = Math.Max(
                0,
                (int)(submittedAt - attempt.StartedAt)
                    .TotalSeconds);

            var expiresAt = CalculateExpiration(
                attempt.StartedAt,
                quiz.DurationInMinutes,
                quiz.EndTime);

            // 10. Return Result
            return new AttemptResultResponse
            {
                AttemptId = attempt.Id,

                QuizId = quiz.Id,

                QuizTitle = quiz.Title,

                AttemptNumber = attemptNumber,

                MaxAttempts = quiz.MaxAttempts,

                TotalQuestions = questions.Count,

                CorrectAnswers = correctAnswers,

                WrongAnswers = wrongAnswers,

                UnansweredQuestions = unansweredQuestions,

                Score = score,

                TotalPoints = totalPoints,

                Percentage = percentage,

                PassingScore = quiz.PassingScore,

                IsPassed = isPassed,

                StartedAt = DateTime.SpecifyKind(
                    attempt.StartedAt,
                    DateTimeKind.Utc),

                SubmittedAt = DateTime.SpecifyKind(
                    submittedAt,
                    DateTimeKind.Utc),

                TimeTakenInSeconds = timeTaken,

                IsTimeExpired = submittedAt >= expiresAt
            };
        }
        public async Task<AttemptResultResponse> GetAttemptResultAsync(
    Guid attemptId,
    Guid studentId)
        {
            var attempt = await _context.Attempts
                .AsNoTracking()
                .Include(a => a.Quiz)
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Attempt not found.");

            if (attempt.StudentId != studentId)
                throw new ForbiddenException(
                    "You cannot access this result.");

            var quiz = attempt.Quiz
                ?? throw new KeyNotFoundException(
                    "Quiz not found.");

            if (!attempt.SubmittedAt.HasValue)
            {
                var expiresAt = CalculateExpiration(
                    attempt.StartedAt,
                    quiz.DurationInMinutes,
                    quiz.EndTime);

                if (DateTime.UtcNow >= expiresAt)
                {
                    return await SubmitQuizAsync(
                        attemptId,
                        studentId);
                }

                throw new InvalidOperationException(
                    "You must submit the quiz first.");
            }

            return await BuildResultAsync(
                attempt,
                quiz);
        }


        public async Task<List<MyResultResponse>> GetMyResultsAsync(
    Guid studentId)
        {
            var attempts = await _context.Attempts
                .AsNoTracking()
                .Where(a =>
                    a.StudentId == studentId &&
                    a.SubmittedAt != null)
                .OrderByDescending(a => a.SubmittedAt)
                .Select(a => new
                {
                    a.Id,

                    a.QuizId,

                    QuizTitle = a.Quiz!.Title,

                    CourseId = a.Quiz.CourseId,

                    CourseTitle = a.Quiz.Course!.Title,

                    PassingScore = a.Quiz.PassingScore,

                    a.Score,

                    TotalPoints = a.Quiz.Questions
                        .Sum(q => (int?)q.Points) ?? 0,

                    a.StartedAt,

                    SubmittedAt = a.SubmittedAt!.Value
                })
                .ToListAsync();

            return attempts.Select(a => new MyResultResponse
            {
                AttemptId = a.Id,

                QuizId = a.QuizId,

                QuizTitle = a.QuizTitle,

                CourseId = a.CourseId,

                CourseTitle = a.CourseTitle,

                Score = a.Score,

                TotalPoints = a.TotalPoints,

                Percentage = a.TotalPoints > 0
                    ? Math.Round(
                        (a.Score / a.TotalPoints) * 100,
                        2)
                    : 0,

                PassingScore = a.PassingScore,

                IsPassed = HasPassed(
                    a.Score,
                    a.TotalPoints,
                    a.PassingScore),

                StartedAt = DateTime.SpecifyKind(
                    a.StartedAt,
                    DateTimeKind.Utc),

                SubmittedAt = DateTime.SpecifyKind(
                    a.SubmittedAt,
                    DateTimeKind.Utc)

            }).ToList();
        }

        public async Task<QuizReportResponse> GetQuizReportAsync(
    Guid quizId,
    Guid instructorId)
        {
            // 1. Get Quiz Information
            var quiz = await _context.Quizzes
                .AsNoTracking()
                .Where(q => q.Id == quizId)
                .Select(q => new
                {
                    q.Id,

                    q.Title,

                    q.PassingScore,

                    CourseTitle = q.Course!.Title,

                    InstructorId = q.Course.InstructorId,

                    TotalPoints = q.Questions
                        .Sum(question => (int?)question.Points) ?? 0
                })
                .FirstOrDefaultAsync();

            if (quiz == null)
                throw new KeyNotFoundException(
                    "Quiz not found.");

            // 2. Validate Ownership
            if (quiz.InstructorId != instructorId)
                throw new ForbiddenException(
                    "You cannot access this quiz report.");

            // 3. Get Submitted Attempts
            var attempts = await _context.Attempts
                .AsNoTracking()
                .Where(a =>
                    a.QuizId == quizId &&
                    a.SubmittedAt != null)
                .OrderByDescending(a => a.Score)
                .ThenBy(a => a.SubmittedAt)
                .Select(a => new
                {
                    a.Id,

                    a.StudentId,

                    StudentName =
                        a.Student!.FirstName + " " +
                        a.Student.LastName,

                    a.Score,

                    a.StartedAt,

                    SubmittedAt = a.SubmittedAt!.Value
                })
                .ToListAsync();

            // 4. Map Student Results
            var results = attempts.Select(a =>
                new StudentResultResponse
                {
                    AttemptId = a.Id,

                    StudentId = a.StudentId,

                    StudentName = a.StudentName,

                    Score = a.Score,

                    TotalPoints = quiz.TotalPoints,

                    Percentage = quiz.TotalPoints > 0
                        ? Math.Round(
                            (a.Score / quiz.TotalPoints) * 100,
                            2)
                        : 0,

                    PassingScore = quiz.PassingScore,

                    IsPassed = HasPassed(
                        a.Score,
                        quiz.TotalPoints,
                        quiz.PassingScore),

                    StartedAt = DateTime.SpecifyKind(
                        a.StartedAt,
                        DateTimeKind.Utc),

                    SubmittedAt = DateTime.SpecifyKind(
                        a.SubmittedAt,
                        DateTimeKind.Utc),

                    TimeTakenInSeconds = Math.Max(
                        0,
                        (int)(a.SubmittedAt - a.StartedAt)
                            .TotalSeconds)

                }).ToList();

            // 5. Group Attempts By Student
            var studentGroups = results
                .GroupBy(r => r.StudentId)
                .ToList();

            var totalStudents = studentGroups.Count;

            // 6. Calculate Passed And Failed Students
            var passedStudents = studentGroups
                .Count(group => group.Any(r => r.IsPassed));

            var failedStudents =
                totalStudents - passedStudents;

            // 7. Calculate Pass Rate
            var passRate = totalStudents > 0
                ? Math.Round(
                    (double)passedStudents / totalStudents * 100,
                    2)
                : 0;

            // 8. Calculate Score Statistics
            var highestScore = results.Count > 0
                ? results.Max(r => r.Score)
                : 0;

            var lowestScore = results.Count > 0
                ? results.Min(r => r.Score)
                : 0;

            var averageScore = results.Count > 0
                ? results.Average(r => r.Score)
                : 0;

            var averagePercentage = quiz.TotalPoints > 0
                ? (averageScore / quiz.TotalPoints) * 100
                : 0;

            // 9. Return Report
            return new QuizReportResponse
            {
                QuizId = quiz.Id,

                QuizTitle = quiz.Title,

                CourseTitle = quiz.CourseTitle,

                TotalStudents = totalStudents,

                TotalAttempts = results.Count,

                TotalPoints = quiz.TotalPoints,

                PassingScore = quiz.PassingScore,

                PassedStudents = passedStudents,

                FailedStudents = failedStudents,

                PassRate = passRate,

                HighestScore = highestScore,

                LowestScore = lowestScore,

                AverageScore = Math.Round(averageScore, 2),

                AveragePercentage = Math.Round(
                    averagePercentage,
                    2),

                Results = results
            };
        }
    }
}