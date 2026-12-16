using Microsoft.AspNetCore.Identity;
using QuizMaster.API.Areas.Auth.DTOs.Requests;
using QuizMaster.API.Areas.Auth.DTOs.Responses;
using QuizMaster.API.JwtFeatures;
using QuizMaster.API.Models;
using QuizMaster.API.Utilities.Constants;

namespace QuizMaster.API.Areas.Auth.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null) throw new InvalidOperationException("Email is already in use.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            NormalizedEmail = request.Email.ToUpperInvariant(),
            NormalizedUserName = request.Email.ToUpperInvariant()
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) throw new ArgumentException(string.Join(" | ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, Roles.Student);
        var token = await _tokenService.GenerateTokenAsync(user);

        return new AuthResponse { Token = token, Email = user.Email, FullName = $"{user.FirstName} {user.LastName}", Role = Roles.Student };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive) throw new UnauthorizedAccessException("Account is inactive.");

        var token = await _tokenService.GenerateTokenAsync(user);
        var roles = await _userManager.GetRolesAsync(user);

        return new AuthResponse { Token = token, Email = user.Email!, FullName = $"{user.FirstName} {user.LastName}", Role = roles.FirstOrDefault() ?? Roles.Student };
    }

    public async Task<UserProfileResponse> GetProfileAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) throw new KeyNotFoundException("User not found.");
        var roles = await _userManager.GetRolesAsync(user);

        return new UserProfileResponse { Id = user.Id.ToString(), FirstName = user.FirstName, LastName = user.LastName, Email = user.Email!, Role = roles.FirstOrDefault() ?? Roles.Student, ProfilePictureUrl = user.ProfilePictureUrl};
    }

    public async Task UpdateProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.ProfilePictureUrl = request.ProfilePictureUrl;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded) throw new ArgumentException(string.Join(" | ", result.Errors.Select(e => e.Description)));
    }

    public async Task<IEnumerable<UserListResponse>> GetAllUsersAsync()
    {
        var users = _userManager.Users.ToList();
        var list = new List<UserListResponse>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            list.Add(new UserListResponse { Id = user.Id.ToString(), FullName = $"{user.FirstName} {user.LastName}", Email = user.Email!, Role = roles.FirstOrDefault() ?? Roles.Student, IsActive = user.IsActive });
        }
        return list;
    }

    public async Task ChangeUserRoleAsync(Guid userId, string newRole)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) throw new KeyNotFoundException("User not found.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, newRole);
    }

    public async Task ToggleUserStatusAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user == null)
            throw new KeyNotFoundException(
                "User not found.");

        user.IsActive = !user.IsActive;

        var result = await _userManager
            .UpdateSecurityStampAsync(user);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(" | ",
                    result.Errors.Select(e => e.Description)));
        }
    }
}