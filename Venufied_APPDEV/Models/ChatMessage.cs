using System.ComponentModel.DataAnnotations;

namespace Venufied_APPDEV.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }

        [Required]
        public int UserAccountId { get; set; }
        public UserAccount? UserAccount { get; set; }

        [Required, StringLength(10)]
        public string Role { get; set; } = "user";

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
