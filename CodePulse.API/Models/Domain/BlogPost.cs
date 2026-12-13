using CodePulse.API.Models.Enums;

namespace CodePulse.API.Models.Domain
{
    public class BlogPost
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string Content { get; set; }
        public string FeaturedImageURL { get; set; }
        public string URLHandle { get; set; }
        public DateTime PublishedDate { get; set; }
        public string AuthorId { get; set; } = string.Empty;
        public PostStatus Status { get; set; } = PostStatus.Draft;
        public string RejectionReason { get; set; } = string.Empty;
        public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;
        public bool IsVisible { get; set; }
        public int ViewCount { get; set; } = 0;
        public ICollection<Category> Categories { get; set; }
        public ICollection<BlogPostLike> Likes { get; set; } = new List<BlogPostLike>();
        public ICollection<BlogPostComment> Comments { get; set; } = new List<BlogPostComment>();
    }
}
