
using QuizMaster.API.Areas.Enrollments.DTOs.Requests;
using QuizMaster.API.Areas.Enrollments.DTOs.Responses;

namespace QuizMaster.API.Areas.Enrollments.Services
{
    public interface IEnrollmentService
    {
        Task<EnrollmentResponse> JoinCourseAsync(JoinCourseRequest request, Guid studentId);
        Task<List<EnrollmentResponse>> GetMyCoursesAsync(Guid studentId);
    }
}
