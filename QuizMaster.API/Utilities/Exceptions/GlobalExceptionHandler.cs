using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace QuizMaster.API.Utilities.Exceptions
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, title) = exception switch
            {
                ForbiddenException =>
                    (StatusCodes.Status403Forbidden,
                    "Forbidden"),

                UnauthorizedAccessException =>
                    (StatusCodes.Status401Unauthorized,
                    "Unauthorized"),

                KeyNotFoundException =>
                    (StatusCodes.Status404NotFound,
                    "Not Found"),

                ArgumentException =>
                    (StatusCodes.Status400BadRequest,
                    "Bad Request"),

                ConflictException =>
                    (StatusCodes.Status409Conflict, "Conflict"),

                InvalidOperationException =>
                    (StatusCodes.Status400BadRequest,
                    "Invalid Operation"),

                _ =>
                    (StatusCodes.Status500InternalServerError,
                    "Internal Server Error")
            };

            if (statusCode == 500)
            {
                _logger.LogError(
                    exception,
                    "An unexpected exception occurred.");
            }
            else
            {
                _logger.LogWarning(
                    "Request failed with status {StatusCode}: {Message}",
                    statusCode,
                    exception.Message);
            }

            httpContext.Response.StatusCode = statusCode;

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,

                Detail = statusCode == 500
                    ? "An unexpected error occurred."
                    : exception.Message,

                Instance = httpContext.Request.Path
            };

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                cancellationToken);

            return true;
        }
    }
}