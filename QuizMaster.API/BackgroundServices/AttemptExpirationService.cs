using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Areas.Attempts.Services;
using QuizMaster.API.Data;

namespace QuizMaster.API.BackgroundServices
{
    public class AttemptExpirationService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<AttemptExpirationService> _logger;

        public AttemptExpirationService(
            IServiceScopeFactory scopeFactory,
            ILogger<AttemptExpirationService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Attempt expiration service started.");

            using var timer = new PeriodicTimer(
                TimeSpan.FromSeconds(30));

            try
            {
                do
                {
                    try
                    {
                        await ProcessExpiredAttemptsAsync(
                            stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Error processing expired attempts.");
                    }

                } while (await timer.WaitForNextTickAsync(
                    stoppingToken));
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Application is shutting down
            }
        }

        private async Task ProcessExpiredAttemptsAsync(
            CancellationToken cancellationToken)
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var now = DateTime.UtcNow;

            var expiredAttempts = await context.Attempts
                .AsNoTracking()
                .Where(a =>
                    a.SubmittedAt == null &&
                    (
                        a.Quiz!.EndTime <= now ||

                        a.StartedAt.AddMinutes(
                            a.Quiz.DurationInMinutes) <= now
                    ))
                .Select(a => new
                {
                    a.Id,
                    a.StudentId
                })
                .ToListAsync(cancellationToken);

            foreach (var attempt in expiredAttempts)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    await using var attemptScope =
                        _scopeFactory.CreateAsyncScope();

                    var attemptService = attemptScope
                        .ServiceProvider
                        .GetRequiredService<IAttemptService>();

                    await attemptService.SubmitQuizAsync(
                        attempt.Id,
                        attempt.StudentId);

                    _logger.LogInformation(
                        "Expired attempt processed: {AttemptId}",
                        attempt.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to submit attempt: {AttemptId}",
                        attempt.Id);
                }
            }
        }
    }
}