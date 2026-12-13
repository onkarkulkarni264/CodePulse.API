using CodePulse.API.Models.DTO;
using CodePulse.API.Models.Domain;
using CodePulse.API.Models.Enums;

namespace CodePulse.API.Repositories.Interface
{
    public interface IBlogPostRepository
    {
        Task<BlogPostsDTO> createAsync(CreateBlogPostRequestDto blogPost, string authorId, bool isAdmin = false);
        Task<IEnumerable<BlogPostsDTO>> getAllAsync(
            string? SearchText = null,
            string? SortBy = null,
            string? SortDirection = null,
            int? PageSize = 5,
            int? PageNumber = 1,
            string? categoryHandle = null,
            bool includeHidden = false,
            string? currentUserId = null,
            PostStatus? status = null,
            string? authorId = null);
        Task<int?> GetCount(
            string? SearchText = null,
            string? categoryHandle = null,
            bool includeHidden = false,
            PostStatus? status = null,
            string? authorId = null);
        Task<BlogPostsDTO?> GetByIdAsync(Guid id, string? currentUserId = null);
        Task<BlogPost?> GetPostEntityAsync(Guid id);
        Task<BlogPostsDTO?> UpdateBlogPosts(Guid id, UpdateBlogPostRequestDto request, bool isAdmin = false);
        Task UpdatePostStatusAsync(BlogPost post);
        Task<bool> DeleteBlogPostAsync(Guid id, string userId, bool isAdmin);
        Task<BlogPostsDTO?> GetByURLHandleAsync(string urlHandle, string? currentUserId = null);
        Task<int?> IncrementViewCountAsync(Guid id);
        Task<LikeResponseDTO?> ToggleLikeAsync(Guid blogPostId, string userId);
        Task<IEnumerable<BlogPostsDTO>> GetRelatedAsync(string urlHandle, int count = 3, string? currentUserId = null);
        Task<BlogPostStatsDTO> GetStatsAsync();
        Task<IEnumerable<BlogPostsDTO>> GetMyPostsAsync(string userId, int pageSize = 10, int pageNumber = 1);
    }
}
