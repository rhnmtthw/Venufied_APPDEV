using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Venufied_APPDEV.Models
{
    public class BookingEquipment
    {
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }
        public Booking? Booking { get; set; }

        [Required, StringLength(120)]
        public string ItemName { get; set; } = string.Empty;

        [Range(1, 100000)]
        public int Wattage { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0.5, 24)]
        public decimal HoursUsed { get; set; }
    }
}