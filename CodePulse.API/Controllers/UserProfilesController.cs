using System.Security.Claims;
using CodePulse.API.Models.DTO;
using CodePulse.API.Models.Enums;
using CodePulse.API.Repositories.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CodePulse.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserProfilesController : ControllerBase
    {
        private readonly IUserProfileRepository _userProfileRepository;
        private readonly IBlogPostRepository _blogPostRepository;

        public UserProfilesController(
            IUserProfileRepository userProfileRepository,
            IBlogPostRepository blogPostRepository)
        {
            _userProfileRepository = userProfileRepository;
            _blogPostRepository = blogPostRepository;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(ClaimTypes.Email);
        }

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetPublicProfile([FromRoute] string userId)
        {
            var profile = await _userProfileRepository.GetProfileAsync(userId);
            if (profile is null)
                return NotFound(new { message = "User profile not found" });

            return Ok(profile);
        }

        [HttpGet("me/profile")]
        [Authorize]
        public async Task<IActionResult> GetMyProfile()
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var profile = await _userProfileRepository.GetOrCreateProfileAsync(userId, userId);
            return Ok(profile);
        }

        [HttpPut("me/profile")]
        [Authorize]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UserProfileUpdateDto request)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var profile = await _userProfileRepository.UpdateProfileAsync(userId, request);
            if (profile is null)
            {
                var newProfile = await _userProfileRepository.GetOrCreateProfileAsync(userId, userId);
                if (newProfile is not null)
                {
                    newProfile = await _userProfileRepository.UpdateProfileAsync(userId, request);
                }
                profile = newProfile;
            }

            return Ok(profile);
        }

        [HttpGet("{userId}/posts")]
        public async Task<IActionResult> GetAuthorPosts(
            [FromRoute] string userId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 6)
        {
            var posts = await _blogPostRepository.getAllAsync(
                PageNumber: pageNumber,
                PageSize: pageSize,
                currentUserId: GetCurrentUserId(),
                status: PostStatus.Published,
                authorId: userId);

            var count = await _blogPostRepository.GetCount(
                status: PostStatus.Published,
                authorId: userId) ?? 0;

            return Ok(new PaginatedBlogPostResponseDto
            {
                Data = posts,
                TotalCount = count,
                PageNumber = pageNumber,
                PageSize = pageSize
            });
        }
    }
}
