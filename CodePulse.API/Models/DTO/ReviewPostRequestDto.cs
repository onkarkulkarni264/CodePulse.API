namespace CodePulse.API.Models.DTO
{
    public class ReviewPostRequestDto
    {
        public bool Approved { get; set; }
        public string RejectionReason { get; set; } = string.Empty;
    }
}
