
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Models;

namespace QuizMaster.API.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Courses
        public DbSet<Course> Courses { get; set; }

        public DbSet<Enrollment> Enrollments { get; set; }

        // Quizzes
        public DbSet<Quiz> Quizzes { get; set; }

        public DbSet<Question> Questions { get; set; }

        public DbSet<Option> Options { get; set; }

        // Attempts
        public DbSet<Attempt> Attempts { get; set; }

        public DbSet<AttemptAnswer> AttemptAnswers { get; set; }
        internal IQueryable<Quiz> QuizForUpdate(Guid quizId)
        {
            return Quizzes.FromSqlInterpolated(
                $"SELECT * FROM [Quizzes] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {quizId}");
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // 1. Course - Instructor
            builder.Entity<Course>()
                .HasOne(c => c.Instructor)
                .WithMany()
                .HasForeignKey(c => c.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);

            // 2. Enrollment - Course
            builder.Entity<Enrollment>()
                .HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // 3. Enrollment - Student
            builder.Entity<Enrollment>()
                .HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4. Quiz - Course
            builder.Entity<Quiz>()
                .HasOne(q => q.Course)
                .WithMany(c => c.Quizzes)
                .HasForeignKey(q => q.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // 5. Attempt - Quiz
            builder.Entity<Attempt>()
                .HasOne(a => a.Quiz)
                .WithMany(q => q.Attempts)
                .HasForeignKey(a => a.QuizId)
                .OnDelete(DeleteBehavior.Restrict);

            // 6. Attempt - Student
            builder.Entity<Attempt>()
                .HasOne(a => a.Student)
                .WithMany()
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // 7. AttemptAnswer - Attempt
            builder.Entity<AttemptAnswer>()
                .HasOne(aa => aa.Attempt)
                .WithMany(a => a.Answers)
                .HasForeignKey(aa => aa.AttemptId)
                .OnDelete(DeleteBehavior.Restrict);

            // 8. AttemptAnswer - Question
            builder.Entity<AttemptAnswer>()
                .HasOne(aa => aa.Question)
                .WithMany()
                .HasForeignKey(aa => aa.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);

            // 9. AttemptAnswer - SelectedOption
            builder.Entity<AttemptAnswer>()
                .HasOne(aa => aa.SelectedOption)
                .WithMany()
                .HasForeignKey(aa => aa.SelectedOptionId)
                .OnDelete(DeleteBehavior.Restrict);

            // 10. Prevent Duplicate Enrollment
            builder.Entity<Enrollment>()
                .HasIndex(e => new
                {
                    e.CourseId,
                    e.StudentId
                })
                .IsUnique();
            // Default maximum attempts
            builder.Entity<Quiz>()
                .Property(q => q.MaxAttempts)
                .HasDefaultValue(1);
            // Prevent Duplicate Answers
            builder.Entity<AttemptAnswer>()
                .HasIndex(a => new
                {
                    a.AttemptId,
                    a.QuestionId
                })
                .IsUnique();
            // Default Passing Score
            builder.Entity<Quiz>()
                .Property(q => q.PassingScore)
                .HasDefaultValue(50);
        }
    }
}