using CodePulse.API.Data;
using CodePulse.API.Models.Domain;
using CodePulse.API.Models.DTO;
using CodePulse.API.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace CodePulse.API.Repositories.Implementation
{
    public class UserProfileRepository : IUserProfileRepository
    {
        private readonly ApplicationDbContext _context;

        public UserProfileRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<UserProfileDTO?> GetProfileAsync(string userId)
        {
            var profile = await _context.AspNetUserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile is null)
                return null;

            var publishedPostCount = await _context.BlogPosts
                .CountAsync(p => p.AuthorId == userId && p.Status == Models.Enums.PostStatus.Published);

            return MapToDto(profile, publishedPostCount);
        }

        public async Task<UserProfileDTO?> UpdateProfileAsync(string userId, UserProfileUpdateDto request)
        {
            var profile = await _context.AspNetUserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile is null)
                return null;

            profile.FirstName = request.FirstName ?? profile.FirstName;
            profile.LastName = request.LastName ?? profile.LastName;
            profile.Avatar = request.Avatar ?? profile.Avatar;
            profile.Bio = request.Bio ?? profile.Bio;
            profile.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var publishedPostCount = await _context.BlogPosts
                .CountAsync(p => p.AuthorId == userId && p.Status == Models.Enums.PostStatus.Published);

            return MapToDto(profile, publishedPostCount);
        }

        public async Task<UserProfileDTO?> GetOrCreateProfileAsync(string userId, string email)
        {
            var profile = await _context.AspNetUserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile is not null)
            {
                var publishedPostCount = await _context.BlogPosts
                    .CountAsync(p => p.AuthorId == userId && p.Status == Models.Enums.PostStatus.Published);
                return MapToDto(profile, publishedPostCount);
            }

            var newProfile = new AspNetUserProfile
            {
                UserId = userId,
                FirstName = email.Split('@')[0],
                LastName = string.Empty,
                Avatar = string.Empty,
                Bio = string.Empty,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _context.AspNetUserProfiles.AddAsync(newProfile);
            await _context.SaveChangesAsync();

            return MapToDto(newProfile, 0);
        }

        private static UserProfileDTO MapToDto(AspNetUserProfile profile, int publishedPostCount)
        {
            return new UserProfileDTO
            {
                UserId = profile.UserId,
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                Avatar = profile.Avatar,
                Bio = profile.Bio,
                CreatedAt = profile.CreatedAt,
                PublishedPostCount = publishedPostCount
            };
        }
    }
}
