using CodePulse.API.Data;
using CodePulse.API.Models.Domain;
using CodePulse.API.Models.DTO;
using CodePulse.API.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace CodePulse.API.Repositories.Implementation
{
    public class CommentRepository : ICommentRepository
    {
        private readonly ApplicationDbContext _context;

        public CommentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<CommentDTO>> GetByBlogPostIdAsync(Guid blogPostId)
        {
            return await _context.BlogPostComments
                .Where(c => c.BlogPostId == blogPostId)
                .OrderByDescending(c => c.DateAdded)
                .Select(c => new CommentDTO
                {
                    Id = c.Id,
                    BlogPostId = c.BlogPostId,
                    UserId = c.UserId,
                    UserEmail = c.UserEmail,
                    Description = c.Description,
                    DateAdded = c.DateAdded
                })
                .ToListAsync();
        }

        public async Task<CommentDTO?> AddAsync(Guid blogPostId, string userId, string userEmail, string description)
        {
            var postExists = await _context.BlogPosts.AnyAsync(p => p.Id == blogPostId);
            if (!postExists)
            {
                return null;
            }

            var comment = new BlogPostComment
            {
                BlogPostId = blogPostId,
                UserId = userId,
                UserEmail = userEmail,
                Description = description.Trim(),
                DateAdded = DateTime.UtcNow
            };

            await _context.BlogPostComments.AddAsync(comment);
            await _context.SaveChangesAsync();

            return new CommentDTO
            {
                Id = comment.Id,
                BlogPostId = comment.BlogPostId,
                UserId = comment.UserId,
                UserEmail = comment.UserEmail,
                Description = comment.Description,
                DateAdded = comment.DateAdded
            };
        }

        public async Task<(bool Found, bool Forbidden)> DeleteAsync(Guid blogPostId, Guid commentId, string userId, bool isWriter)
        {
            var comment = await _context.BlogPostComments
                .FirstOrDefaultAsync(c => c.Id == commentId && c.BlogPostId == blogPostId);

            if (comment is null)
            {
                return (false, false);
            }

            if (!isWriter && comment.UserId != userId)
            {
                return (true, true);
            }

            _context.BlogPostComments.Remove(comment);
            await _context.SaveChangesAsync();
            return (true, false);
        }
    }
}
