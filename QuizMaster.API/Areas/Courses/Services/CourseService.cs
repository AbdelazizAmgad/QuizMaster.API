using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Areas.Courses.DTOs.Requests;
using QuizMaster.API.Areas.Courses.DTOs.Responses;
using QuizMaster.API.Data;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.Exceptions;
using Microsoft.Data.SqlClient;

namespace QuizMaster.API.Areas.Courses.Services
{
    public class CourseService : ICourseService
    {
        private readonly ApplicationDbContext _context;

        public CourseService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Create Course
        public async Task<CourseResponse> CreateCourseAsync(
            CreateCourseRequest request,
            Guid instructorId)
        {
            var course = new Course
            {
                Id = Guid.NewGuid(),
                Title = request.Title.Trim(),
                JoinCode = GenerateJoinCode(),
                InstructorId = instructorId
            };

            _context.Courses.Add(course);

            await _context.SaveChangesAsync();

            return await GetCourseByIdAsync(
                course.Id,
                instructorId);
        }

        // Get All Courses
        public async Task<List<CourseResponse>> GetAllCoursesAsync(
            Guid? instructorId)
        {
            return await CourseViews(instructorId)
                .ToListAsync();
        }

        // Get Course By Id
        public async Task<CourseResponse> GetCourseByIdAsync(
            Guid id,
            Guid? instructorId)
        {
            var course = await CourseViews(instructorId)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                throw new KeyNotFoundException(
                    "Course not found.");

            return course;
        }

        // Update Course
        public async Task<CourseResponse> UpdateCourseAsync(
            Guid id,
            UpdateCourseRequest request,
            Guid instructorId)
        {
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                throw new KeyNotFoundException(
                    "Course not found.");

            if (course.InstructorId != instructorId)
                throw new UnauthorizedAccessException(
                    "You cannot modify this course.");

            course.Title = request.Title.Trim();

            await _context.SaveChangesAsync();

            return await GetCourseByIdAsync(id, instructorId);
        }

        // Delete Course
        public async Task DeleteCourseAsync(
            Guid id,
            Guid instructorId)
        {
            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                throw new KeyNotFoundException(
                    "Course not found.");

            if (course.InstructorId != instructorId)
                throw new ForbiddenException(
                    "You cannot delete this course.");

            _context.Courses.Remove(course);

            try
            {
                await _context.SaveChangesAsync();
            }catch (DbUpdateException ex) when (ex.InnerException is SqlException
            {
                Number: 547
            })
            {
                throw new ConflictException("Cannot delete a course that has enrollments or quizzes.", ex);
            }
        }

        // Course Projection
        private IQueryable<CourseResponse> CourseViews(
            Guid? instructorId)
        {
            return _context.Courses
                .AsNoTracking()
                .Select(c => new CourseResponse
                {
                    Id = c.Id,

                    Title = c.Title,

                    JoinCode = c.InstructorId == instructorId
                        ? c.JoinCode
                        : null,

                    InstructorId = c.InstructorId,

                    InstructorName = c.Instructor == null
                        ? string.Empty
                        : c.Instructor.FirstName + " " +
                          c.Instructor.LastName
                });
        }

        // Generate Join Code
        private static string GenerateJoinCode()
        {
            return Guid.NewGuid()
                .ToString("N")[..8]
                .ToUpperInvariant();
        }
    }
}