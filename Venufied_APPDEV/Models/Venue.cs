using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Venufied_APPDEV.Models
{
    public class Venue
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Location { get; set; } = string.Empty;

        [Range(1, 50000)]
        public int Capacity { get; set; }

        [StringLength(100)]
        public string? Amenity { get; set; }

        [StringLength(500)]
        public string? Guidelines { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal DayInitialFourHoursFee { get; set; } = 0;

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal DayExtensionHourlyRate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal? NightInitialFourHoursFee { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal? NightExtensionHourlyRate { get; set; }

        public bool IsRentable { get; set; } = true;

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}