using System.Security.Claims;
using CodePulse.API.Models.DTO;
using CodePulse.API.Repositories.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CodePulse.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BlogPostsController : ControllerBase
    {
        private readonly IBlogPostRepository _blogPostRepository;
        private readonly ICommentRepository _commentRepository;
        private readonly IUserProfileRepository _userProfileRepository;

        public BlogPostsController(
            IBlogPostRepository blogPostRepository,
            ICommentRepository commentRepository,
            IUserProfileRepository userProfileRepository)
        {
            _blogPostRepository = blogPostRepository;
            _commentRepository = commentRepository;
            _userProfileRepository = userProfileRepository;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(ClaimTypes.Email);
        }

        [HttpPost]
        [Authorize(Roles = "Reader")]
        public async Task<IActionResult> CreateBlogPost([FromBody] CreateBlogPostRequestDto request)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? userId;
            await _userProfileRepository.GetOrCreateProfileAsync(userId, userEmail);

            var isAdmin = User.IsInRole("Writer");
            var response = await _blogPostRepository.createAsync(request, userId, isAdmin);
            return Ok(response);
        }

        [HttpGet]
        public async Task<IActionResult> getAllBlogPosts(
            [FromQuery] string? SearchText = null,
            [FromQuery] string? SortBy = null,
            [FromQuery] string? SortDirection = null,
            [FromQuery] int? PageSize = null,
            [FromQuery] int? PageNumber = null,
            [FromQuery] string? category = null,
            [FromQuery] bool includeHidden = false)
        {
            var allowHidden = includeHidden && User.IsInRole("Writer");
            var response = await _blogPostRepository.getAllAsync(
                SearchText,
                SortBy,
                SortDirection,
                PageSize,
                PageNumber,
                category,
                allowHidden,
                GetCurrentUserId());
            return Ok(response);
        }

        [HttpGet]
        [Route("count")]
        public async Task<IActionResult> GetCount(
            [FromQuery] string? SearchText = null,
            [FromQuery] string? category = null,
            [FromQuery] bool includeHidden = false)
        {
            var allowHidden = includeHidden && User.IsInRole("Writer");
            var count = await _blogPostRepository.GetCount(SearchText, category, allowHidden);
            return Ok(count);
        }

        [HttpGet]
        [Route("stats")]
        [Authorize(Roles = "Writer")]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _blogPostRepository.GetStatsAsync();
            return Ok(stats);
        }

        [HttpGet]
        [Route("my-posts")]
        [Authorize(Roles = "Reader")]
        public async Task<IActionResult> GetMyPosts(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var posts = await _blogPostRepository.GetMyPostsAsync(userId, pageSize, pageNumber);
            var totalCount = await _blogPostRepository.GetCount(includeHidden: true, authorId: userId) ?? 0;

            return Ok(new PaginatedBlogPostResponseDto
            {
                Data = posts,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            });
        }

        [HttpGet]
        [Route("{id:Guid}")]
        public async Task<IActionResult> GetBlogPostById([FromRoute] Guid id)
        {
            var response = await _blogPostRepository.GetByIdAsync(id, GetCurrentUserId());
            if (response is null)
            {
                return NotFound();
            }
            return Ok(response);
        }

        [HttpGet]
        [Route("{urlHandle}")]
        public async Task<IActionResult> GetBlogPostByURLHandle([FromRoute] string urlHandle)
        {
            var response = await _blogPostRepository.GetByURLHandleAsync(urlHandle, GetCurrentUserId());
            if (response is null)
            {
                return NotFound();
            }
            return Ok(response);
        }

        [HttpGet]
        [Route("{urlHandle}/related")]
        public async Task<IActionResult> GetRelatedPosts([FromRoute] string urlHandle, [FromQuery] int count = 3)
        {
            var safeCount = Math.Clamp(count, 1, 6);
            var response = await _blogPostRepository.GetRelatedAsync(urlHandle, safeCount, GetCurrentUserId());
            return Ok(response);
        }

        [HttpPut]
        [Route("{id:Guid}")]
        [Authorize(Roles = "Reader")]
        public async Task<IActionResult> EditBlogPost([FromRoute] Guid id, [FromBody] UpdateBlogPostRequestDto request)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var post = await _blogPostRepository.GetPostEntityAsync(id);
            if (post is null)
                return NotFound(new { message = "Post not found" });

            var isAdmin = User.IsInRole("Writer");
            var isOwner = string.IsNullOrEmpty(post.AuthorId) || post.AuthorId == userId;
            if (!isOwner)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = isAdmin
                        ? "Admins can only approve or reject reader-submitted posts, not edit them."
                        : "You can only edit your own posts."
                });
            }

            var response = await _blogPostRepository.UpdateBlogPosts(id, request, isAdmin);
            return Ok(response);
        }

        [HttpDelete]
        [Route("{id:Guid}")]
        [Authorize(Roles = "Reader")]
        public async Task<IActionResult> DeleteBlogPost([FromRoute] Guid id)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var isAdmin = User.IsInRole("Writer");
            var success = await _blogPostRepository.DeleteBlogPostAsync(id, userId, isAdmin);

            if (!success)
            {
                var post = await _blogPostRepository.GetPostEntityAsync(id);
                if (post is null)
                    return NotFound(new { message = "Post not found" });

                if (post.AuthorId != userId && !isAdmin)
                    return Forbid("You can only delete your own posts");

                if (!isAdmin && post.Status == Models.Enums.PostStatus.Published)
                    return BadRequest(new { message = "Cannot delete published posts. Please contact an admin for assistance." });

                return BadRequest(new { message = "Post cannot be deleted" });
            }

            return Ok(new { message = "Post deleted successfully" });
        }

        [HttpPost]
        [Route("{id:Guid}/view")]
        public async Task<IActionResult> IncrementView([FromRoute] Guid id)
        {
            var viewCount = await _blogPostRepository.IncrementViewCountAsync(id);
            if (viewCount is null)
            {
                return NotFound();
            }
            return Ok(new { viewCount });
        }

        [HttpPost]
        [Route("{id:Guid}/like")]
        [Authorize]
        public async Task<IActionResult> ToggleLike([FromRoute] Guid id)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _blogPostRepository.ToggleLikeAsync(id, userId);
            if (result is null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpGet]
        [Route("{id:Guid}/comments")]
        public async Task<IActionResult> GetComments([FromRoute] Guid id)
        {
            var comments = await _commentRepository.GetByBlogPostIdAsync(id);
            return Ok(comments);
        }

        [HttpPost]
        [Route("{id:Guid}/comments")]
        [Authorize]
        public async Task<IActionResult> AddComment([FromRoute] Guid id, [FromBody] CreateCommentRequestDTO request)
        {
            var userId = GetCurrentUserId();
            var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? "Reader";
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var comment = await _commentRepository.AddAsync(id, userId, userEmail, request.Description);
            if (comment is null)
            {
                return NotFound();
            }
            return Ok(comment);
        }

        [HttpDelete]
        [Route("{id:Guid}/comments/{commentId:Guid}")]
        [Authorize]
        public async Task<IActionResult> DeleteComment([FromRoute] Guid id, [FromRoute] Guid commentId)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var isWriter = User.IsInRole("Writer");
            var (found, forbidden) = await _commentRepository.DeleteAsync(id, commentId, userId, isWriter);
            if (!found)
            {
                return NotFound();
            }
            if (forbidden)
            {
                return Forbid();
            }
            return NoContent();
        }
    }
}
