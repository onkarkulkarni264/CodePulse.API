namespace CodePulse.API.Models.DTO
{
    public class UpdateBlogPostRequestDto
    {
        public string Title { get; set; }
        public string ShortDescription { get; set; }
        public string Content { get; set; }
        public string FeaturedImageURL { get; set; }
        public string URLHandle { get; set; }
        public bool IsVisible { get; set; } = true;
        public Guid[] CategoryIds { get; set; }
    }
}
