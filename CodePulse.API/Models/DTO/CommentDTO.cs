namespace CodePulse.API.Models.DTO
{
    public class CommentDTO
    {
        public Guid Id { get; set; }
        public Guid BlogPostId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime DateAdded { get; set; }
    }
}
