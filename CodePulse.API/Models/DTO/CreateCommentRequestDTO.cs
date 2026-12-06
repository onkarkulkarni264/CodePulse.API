using System.ComponentModel.DataAnnotations;

namespace CodePulse.API.Models.DTO
{
    public class CreateCommentRequestDTO
    {
        [Required]
        [StringLength(2000, MinimumLength = 1)]
        public string Description { get; set; } = string.Empty;
    }
}
