using QuizMaster.API.Models;

namespace QuizMaster.API.JwtFeatures
{
    public interface ITokenService
    {
        Task<string> GenerateTokenAsync(ApplicationUser user);
    }
}
