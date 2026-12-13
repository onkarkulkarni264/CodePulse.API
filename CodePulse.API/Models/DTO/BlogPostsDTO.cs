using CodePulse.API.Models.Domain;
using CodePulse.API.Models.Enums;

namespace CodePulse.API.Models.DTO
{
    public class BlogPostsDTO
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string Content { get; set; }
        public string FeaturedImageURL { get; set; }
        public string URLHandle { get; set; }
        public DateTime PublishedDate { get; set; }
        public string Auther { get; set; }
        public string AuthorId { get; set; } = string.Empty;
        public PostStatus Status { get; set; }
        public string RejectionReason { get; set; } = string.Empty;
        public bool IsVisible { get; set; }
        public int ViewCount { get; set; }
        public int LikesCount { get; set; }
        public int CommentsCount { get; set; }
        public bool IsLikedByCurrentUser { get; set; }
        public List<CategoryDTO> Categories { get; set; } = new List<CategoryDTO>();
    }
}
