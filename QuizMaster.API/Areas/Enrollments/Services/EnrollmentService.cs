
using Microsoft.EntityFrameworkCore;
using QuizMaster.API.Areas.Enrollments.DTOs.Requests;
using QuizMaster.API.Areas.Enrollments.DTOs.Responses;
using QuizMaster.API.Areas.Enrollments.Services;
using QuizMaster.API.Data;
using QuizMaster.API.Models;

namespace QuizMaster.API.Areas.Enrollments.Services
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly ApplicationDbContext _context;

        public EnrollmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<EnrollmentResponse> JoinCourseAsync(
            JoinCourseRequest request,
            Guid studentId)
        {
            // 1. Find course using JoinCode
            var joinCode = request.JoinCode.Trim();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.JoinCode == joinCode);

            if (course == null)
                throw new KeyNotFoundException("Invalid course join code.");

            // 2. Check duplicate enrollment
            var alreadyEnrolled = await _context.Enrollments
                .AnyAsync(e =>
                    e.CourseId == course.Id &&
                    e.StudentId == studentId);

            if (alreadyEnrolled)
                throw new InvalidOperationException(
                    "You are already enrolled in this course.");

            // 3. Find student
            var student = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == studentId);

            if (student == null)
                throw new KeyNotFoundException("Student not found.");

            // 4. Create enrollment
            var enrollment = new Enrollment
            {
                Id = Guid.NewGuid(),
                CourseId = course.Id,
                StudentId = studentId,
                EnrolledAt = DateTime.UtcNow
            };

            _context.Enrollments.Add(enrollment);

            await _context.SaveChangesAsync();

            // 5. Return response
            return new EnrollmentResponse
            {
                Id = enrollment.Id,
                CourseId = course.Id,
                CourseTitle = course.Title,
                JoinCode = course.JoinCode,
                StudentId = student.Id,
                StudentName = $"{student.FirstName} {student.LastName}",
                EnrolledAt = enrollment.EnrolledAt
            };
        }

        public async Task<List<EnrollmentResponse>> GetMyCoursesAsync(
            Guid studentId)
        {
            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                .Include(e => e.Student)
                .Where(e => e.StudentId == studentId)
                .ToListAsync();

            return enrollments.Select(e => new EnrollmentResponse
            {
                Id = e.Id,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                JoinCode = e.Course.JoinCode,
                StudentId = e.StudentId,
                StudentName = $"{e.Student.FirstName} {e.Student.LastName}",
                EnrolledAt = e.EnrolledAt
            }).ToList();
        }
    }
}
