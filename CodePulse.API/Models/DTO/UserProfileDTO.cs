namespace CodePulse.API.Models.DTO
{
    public class UserProfileDTO
    {
        public string UserId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Avatar { get; set; }
        public string Bio { get; set; }
        public DateTime CreatedAt { get; set; }
        public int PublishedPostCount { get; set; }
    }
}
