
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizMaster.API.Areas.Auth.DTOs.Requests;
using QuizMaster.API.Areas.Auth.Services;
using QuizMaster.API.Utilities.Constants; 

namespace QuizMaster.API.Areas.Auth.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(
            RegisterRequest request)
        {
            var result = await _authService.RegisterAsync(request);

            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(
            LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);

            return Ok(result);
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var id))
                return Unauthorized();

            var result = await _authService.GetProfileAsync(id);

            return Ok(result);
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(
            UpdateProfileRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userId, out var id))
                return Unauthorized();

            await _authService.UpdateProfileAsync(id, request);

            return Ok(new
            {
                message = "Profile updated successfully."
            });
        }

        // Get All Users - Admin Only
        [Authorize(Roles = Roles.Admin)]
        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _authService.GetAllUsersAsync();

            return Ok(users);
        }

        // Change User Role - Admin Only
        [Authorize(Roles = Roles.Admin)]
        [HttpPut("users/{id:guid}/role")]
        public async Task<IActionResult> ChangeUserRole(
            Guid id,
            [FromBody] ChangeRoleRequest request)
        {
            await _authService.ChangeUserRoleAsync(id, request.NewRole);

            return Ok(new
            {
                message = "User role updated successfully."
            });
        }

        // Toggle User Status - Admin Only
        [Authorize(Roles = Roles.Admin)]
        [HttpPatch("users/{id:guid}/status")]
        public async Task<IActionResult> ToggleUserStatus(Guid id)
        {
            await _authService.ToggleUserStatusAsync(id);

            return Ok(new
            {
                message = "User status updated successfully."
            });
        }

    }
}
