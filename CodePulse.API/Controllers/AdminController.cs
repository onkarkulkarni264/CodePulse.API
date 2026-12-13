using System.Security.Claims;
using CodePulse.API.Models.DTO;
using CodePulse.API.Models.Enums;
using CodePulse.API.Repositories.Interface;
using CodePulse.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CodePulse.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Writer")]
    public class AdminController : ControllerBase
    {
        private readonly IBlogPostRepository _blogPostRepository;
        private readonly INotificationService _notificationService;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminController(
            IBlogPostRepository blogPostRepository,
            INotificationService notificationService,
            UserManager<IdentityUser> userManager)
        {
            _blogPostRepository = blogPostRepository;
            _notificationService = notificationService;
            _userManager = userManager;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(ClaimTypes.Email);
        }

        [HttpGet("review-queue")]
        public async Task<IActionResult> GetReviewQueue(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var pendingPosts = await _blogPostRepository.getAllAsync(
                PageNumber: pageNumber,
                PageSize: pageSize,
                includeHidden: true,
                currentUserId: GetCurrentUserId(),
                status: PostStatus.PendingReview);

            var totalCount = await _blogPostRepository.GetCount(
                includeHidden: true,
                status: PostStatus.PendingReview) ?? 0;

            return Ok(new PaginatedBlogPostResponseDto
            {
                Data = pendingPosts,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            });
        }

        [HttpPut("posts/{id:Guid}/review")]
        public async Task<IActionResult> ReviewPost([FromRoute] Guid id, [FromBody] ReviewPostRequestDto request)
        {
            var post = await _blogPostRepository.GetPostEntityAsync(id);
            if (post is null)
                return NotFound(new { message = "Post not found" });

            if (post.Status != PostStatus.PendingReview)
                return BadRequest(new { message = "Only pending posts can be reviewed" });

            // Fetch author's email from IdentityUser
            var author = await _userManager.FindByIdAsync(post.AuthorId);
            if (author is null)
                return NotFound(new { message = "Author user not found" });

            var authorEmail = author.Email;
            if (string.IsNullOrEmpty(authorEmail))
                return BadRequest(new { message = "Author has no email configured" });

            if (request.Approved)
            {
                post.Status = PostStatus.Published;
                post.PublishedDate = DateTime.UtcNow;
                post.UpdatedDate = DateTime.UtcNow;
                post.RejectionReason = string.Empty;
            }
            else
            {
                post.Status = PostStatus.Rejected;
                post.UpdatedDate = DateTime.UtcNow;
                post.RejectionReason = request.RejectionReason ?? "No reason provided";
            }

            await _blogPostRepository.UpdatePostStatusAsync(post);

            var updatedPost = await _blogPostRepository.GetByIdAsync(id, GetCurrentUserId());

            if (request.Approved)
            {
                await _notificationService.SendPostApprovedEmailAsync(
                    email: authorEmail,
                    postTitle: post.Title,
                    postUrl: $"https://codepulse-rho.vercel.app/post/{post.URLHandle}");
            }
            else
            {
                await _notificationService.SendPostRejectedEmailAsync(
                    email: authorEmail,
                    postTitle: post.Title,
                    rejectionReason: post.RejectionReason);
            }

            return Ok(new
            {
                message = request.Approved ? "Post approved and published" : "Post rejected",
                post = updatedPost
            });
        }

        [HttpGet("posts/{id:Guid}")]
        public async Task<IActionResult> GetPostForReview([FromRoute] Guid id)
        {
            var post = await _blogPostRepository.GetByIdAsync(id, GetCurrentUserId());
            if (post is null)
                return NotFound(new { message = "Post not found" });

            return Ok(post);
        }
    }
}
