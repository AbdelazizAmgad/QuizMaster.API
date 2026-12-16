using QuizMaster.API.Areas.Courses.DTOs.Requests;
using QuizMaster.API.Areas.Courses.DTOs.Responses;

namespace QuizMaster.API.Areas.Courses.Services
{
    public interface ICourseService
    {
        Task<CourseResponse> CreateCourseAsync(
            CreateCourseRequest request,
            Guid instructorId);

        Task<List<CourseResponse>> GetAllCoursesAsync(
            Guid? instructorId);

        Task<CourseResponse> GetCourseByIdAsync(
            Guid id,
            Guid? instructorId);

        Task<CourseResponse> UpdateCourseAsync(
            Guid id,
            UpdateCourseRequest request,
            Guid instructorId);

        Task DeleteCourseAsync(
            Guid id,
            Guid instructorId);
    }
}