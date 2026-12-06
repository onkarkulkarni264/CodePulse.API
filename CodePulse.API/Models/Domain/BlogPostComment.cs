namespace CodePulse.API.Models.Domain
{
    public class BlogPostComment
    {
        public Guid Id { get; set; }
        public Guid BlogPostId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime DateAdded { get; set; } = DateTime.UtcNow;

        public BlogPost BlogPost { get; set; } = null!;
    }
}
