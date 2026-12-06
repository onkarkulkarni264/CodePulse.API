using CodePulse.API.Models.DTO;

namespace CodePulse.API.Repositories.Interface
{
    public interface IBlogPostRepository
    {
        Task<BlogPostsDTO> createAsync(CreateBlogPostsRequestDto blogPost);
        Task<IEnumerable<BlogPostsDTO>> getAllAsync(
            string? SearchText = null,
            string? SortBy = null,
            string? SortDirection = null,
            int? PageSize = 5,
            int? PageNumber = 1,
            string? categoryHandle = null,
            bool includeHidden = false,
            string? currentUserId = null);
        Task<int?> GetCount(string? SearchText = null, string? categoryHandle = null, bool includeHidden = false);
        Task<BlogPostsDTO?> GetByIdAsync(Guid id, string? currentUserId = null);
        Task<BlogPostsDTO?> UpdateBlogPosts(Guid id, UpdateBlogPostsRequestDto request);
        Task<List<BlogPostsDTO?>> DeleteBlogPost(Guid id);
        Task<BlogPostsDTO?> GetByURLHandleAsync(string urlHandle, string? currentUserId = null);
        Task<int?> IncrementViewCountAsync(Guid id);
        Task<LikeResponseDTO?> ToggleLikeAsync(Guid blogPostId, string userId);
        Task<IEnumerable<BlogPostsDTO>> GetRelatedAsync(string urlHandle, int count = 3, string? currentUserId = null);
        Task<BlogPostStatsDTO> GetStatsAsync();
    }
}
