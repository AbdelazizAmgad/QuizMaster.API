using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using QuizMaster.API.Areas.Attempts.Services;
using QuizMaster.API.Areas.Auth.Services;
using QuizMaster.API.Areas.Courses.Services;
using QuizMaster.API.Areas.Enrollments.Services;
using QuizMaster.API.Areas.Quizzes.Services;
using QuizMaster.API.BackgroundServices;
using QuizMaster.API.Data;
using QuizMaster.API.JwtFeatures;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.Exceptions;
using System.Security.Claims;
using System.Text;

namespace QuizMaster.API.Extensions
{
    public static class ApplicationConfiguration
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Controllers
            services.AddControllers();

            // OpenAPI & Scalar
            services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer(
                    (document, context, cancellationToken) =>
                    {
                        document.Components ??=
                            new OpenApiComponents();

                        document.Components.SecuritySchemes ??=
                            new Dictionary<string, IOpenApiSecurityScheme>();

                        document.Components.SecuritySchemes["Bearer"] =
                            new OpenApiSecurityScheme
                            {
                                Type = SecuritySchemeType.Http,
                                Scheme = "bearer",
                                BearerFormat = "JWT",
                                Description = "Enter your JWT token"
                            };

                        foreach (var path in document.Paths.Values)
                        {
                            if (path.Operations is not { } operations)
                                continue;

                            foreach (var operation in operations.Values)
                            {
                                operation.Security ??= [];

                                operation.Security.Add(
                                    new OpenApiSecurityRequirement
                                    {
                                        [new OpenApiSecuritySchemeReference(
                                            "Bearer", document)] = []
                                    });
                            }
                        }

                        return Task.CompletedTask;
                    });
            });

            // Database
            var connectionString = configuration
                .GetConnectionString("DefaultConnection");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // Identity
            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            // JWT Settings
            services.Configure<JwtSettings>(
                configuration.GetSection(JwtSettings.SectionName));

            var jwtSettings = configuration
                .GetSection(JwtSettings.SectionName)
                .Get<JwtSettings>()
                ?? throw new InvalidOperationException(
                    "JWT settings are missing.");

            if (string.IsNullOrWhiteSpace(jwtSettings.Key) ||
                Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
            {
                throw new InvalidOperationException(
                    "JWT Key must be at least 32 bytes for HS256.");
            }

            var secretKey = Encoding.UTF8.GetBytes(
                jwtSettings.Key);

            // Authentication
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultScheme =
                    JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                // JWT Validation
                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,

                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,

                        IssuerSigningKey =
                            new SymmetricSecurityKey(secretKey),

                        RoleClaimType = ClaimTypes.Role,

                        NameClaimType =
                            ClaimTypes.NameIdentifier,

                        ClockSkew = TimeSpan.Zero
                    };

                // Validate User Status, Role & Security Stamp
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;

                        var userId = principal?.FindFirstValue(
                            ClaimTypes.NameIdentifier);

                        var role = principal?.FindFirstValue(
                            ClaimTypes.Role);

                        var version = principal?.FindFirstValue(
                            "qm_version");

                        if (!Guid.TryParse(userId, out var id) ||
                            string.IsNullOrEmpty(role) ||
                            string.IsNullOrEmpty(version))
                        {
                            context.Fail("Invalid token.");
                            return;
                        }

                        var db = context.HttpContext
                            .RequestServices
                            .GetRequiredService<ApplicationDbContext>();

                        var securityStamp = await (
                            from user in db.Users

                            join userRole in db.UserRoles
                                on user.Id equals userRole.UserId

                            join userRoleName in db.Roles
                                on userRole.RoleId equals userRoleName.Id

                            where user.Id == id
                                && user.IsActive
                                && userRoleName.Name == role

                            select user.SecurityStamp

                        ).FirstOrDefaultAsync(
                            context.HttpContext.RequestAborted);

                        if (string.IsNullOrEmpty(securityStamp) ||
                            TokenService.SessionVersion(
                                securityStamp) != version)
                        {
                            context.Fail(
                                "Session is no longer valid.");

                            return;
                        }
                    }
                };
            });

            // Authorization
            services.AddAuthorization();

            // Application Services
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICourseService, CourseService>();
            services.AddScoped<IEnrollmentService, EnrollmentService>();
            services.AddScoped<IQuizService, QuizService>();
            services.AddScoped<IQuestionService, QuestionService>();
            services.AddScoped<IAttemptService, AttemptService>();

            // Background Services
            services.AddHostedService<AttemptExpirationService>();

            // Global Exception Handler
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddProblemDetails();

            return services;
        }
    }
}