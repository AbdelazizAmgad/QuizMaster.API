
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizMaster.API.Areas.Enrollments.DTOs.Requests;
using QuizMaster.API.Areas.Enrollments.Services;
using QuizMaster.API.Utilities.Constants;

namespace QuizMaster.API.Areas.Enrollments.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Roles.Student)]
    public class EnrollmentsController : ControllerBase
    {
        private readonly IEnrollmentService _enrollmentService;

        public EnrollmentsController(
            IEnrollmentService enrollmentService)
        {
            _enrollmentService = enrollmentService;
        }

        [HttpPost("join")]
        public async Task<IActionResult> JoinCourse(
            [FromBody] JoinCourseRequest request)
        {
            var studentId = Guid.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var enrollment = await _enrollmentService.JoinCourseAsync(
                request, studentId);

            return Ok(enrollment);
        }

        [HttpGet("my-courses")]
        public async Task<IActionResult> GetMyCourses()
        {
            var studentId = Guid.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var courses = await _enrollmentService.GetMyCoursesAsync(
                studentId);

            return Ok(courses);
        }
    }
}
