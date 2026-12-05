using System.ComponentModel.DataAnnotations;

namespace Venufied_APPDEV.Models
{
    public enum UserRole
    {
        Student = 1,
        EmployeeFaculty = 2,
        Admin = 3
    }

    public class UserAccount
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string IdNumber { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public DateOnly Birthdate { get; set; }

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }

        [StringLength(150)]
        public string? OrgOrPosition { get; set; }

        [StringLength(150)]
        public string? DepartmentOrOffice { get; set; }

        [StringLength(100)]
        public string? AdminInviteTokenUsed { get; set; }

        public bool IsEmailVerified { get; set; } = false;

        [StringLength(6)]
        public string? EmailOtpCode { get; set; }

        public DateTime? OtpExpiresAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}