using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizMaster.API.Areas.Courses.DTOs.Requests;
using QuizMaster.API.Areas.Courses.Services;
using QuizMaster.API.Utilities.Constants;

namespace QuizMaster.API.Areas.Courses.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _courseService;

        public CoursesController(ICourseService courseService)
        {
            _courseService = courseService;
        }

        // Create Course
        [Authorize(Roles = Roles.Instructor)]
        [HttpPost]
        public async Task<IActionResult> CreateCourse(
            [FromBody] CreateCourseRequest request)
        {
            var instructorId = GetUserId();

            var course = await _courseService.CreateCourseAsync(
                request,
                instructorId);

            return CreatedAtAction(
                nameof(GetCourseById),
                new { id = course.Id },
                course);
        }

        // Get All Courses
        [HttpGet]
        public async Task<IActionResult> GetAllCourses()
        {
            var courses = await _courseService
                .GetAllCoursesAsync(ViewerInstructorId);

            return Ok(courses);
        }

        // Get Course By Id
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetCourseById(Guid id)
        {
            var course = await _courseService
                .GetCourseByIdAsync(id, ViewerInstructorId);

            return Ok(course);
        }

        // Update Course
        [Authorize(Roles = Roles.Instructor)]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateCourse(
            Guid id,
            [FromBody] UpdateCourseRequest request)
        {
            var instructorId = GetUserId();

            var course = await _courseService.UpdateCourseAsync(
                id,
                request,
                instructorId);

            return Ok(course);
        }

        // Delete Course
        [Authorize(Roles = Roles.Instructor)]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteCourse(Guid id)
        {
            var instructorId = GetUserId();

            await _courseService.DeleteCourseAsync(
                id,
                instructorId);

            return Ok(new
            {
                message = "Course deleted successfully."
            });
        }

        // Get Current User Id
        private Guid GetUserId()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var id))
                throw new UnauthorizedAccessException(
                    "Invalid user identity.");

            return id;
        }

        // Return Instructor Id Only For Instructors
        private Guid? ViewerInstructorId =>
            User.IsInRole(Roles.Instructor)
                ? GetUserId()
                : null;
    }
}