using QuizMaster.API.Areas.Auth.DTOs.Requests;
using QuizMaster.API.Areas.Auth.DTOs.Responses;


namespace QuizMaster.API.Areas.Auth.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<UserProfileResponse> GetProfileAsync(Guid userId);
    Task UpdateProfileAsync(Guid userId, UpdateProfileRequest request);

    // Admin Methods
    Task<IEnumerable<UserListResponse>> GetAllUsersAsync();
    Task ChangeUserRoleAsync(Guid userId, string newRole);
    Task ToggleUserStatusAsync(Guid userId);
}