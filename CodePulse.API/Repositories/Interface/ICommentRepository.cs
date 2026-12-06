using CodePulse.API.Models.DTO;

namespace CodePulse.API.Repositories.Interface
{
    public interface ICommentRepository
    {
        Task<IEnumerable<CommentDTO>> GetByBlogPostIdAsync(Guid blogPostId);
        Task<CommentDTO?> AddAsync(Guid blogPostId, string userId, string userEmail, string description);
        Task<(bool Found, bool Forbidden)> DeleteAsync(Guid blogPostId, Guid commentId, string userId, bool isWriter);
    }
}
