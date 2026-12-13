using CodePulse.API.Models.DTO;

namespace CodePulse.API.Repositories.Interface
{
    public interface IUserProfileRepository
    {
        Task<UserProfileDTO?> GetProfileAsync(string userId);
        Task<UserProfileDTO?> UpdateProfileAsync(string userId, UserProfileUpdateDto request);
        Task<UserProfileDTO?> GetOrCreateProfileAsync(string userId, string email);
    }
}
