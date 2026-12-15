using System.ComponentModel.DataAnnotations;

namespace Venufied_APPDEV.Models
{
    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public int UserAccountId { get; set; }
        public UserAccount? UserAccount { get; set; }

        [Required, StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Message { get; set; } = string.Empty;

        [StringLength(300)]
        public string? LinkUrl { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}