namespace CodePulse.API.Models.DTO
{
    public class PaginatedBlogPostResponseDto
    {
        public IEnumerable<BlogPostsDTO> Data { get; set; } = Enumerable.Empty<BlogPostsDTO>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
    }
}
