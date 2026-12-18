
namespace Venufied_APPDEV.Models
{
    public class BookingValidationResult
    {
        public List<(string Field, string Message)> Errors { get; } = new();

        public Venue? Venue { get; set; }

        public decimal EstimatedFee { get; set; }

        public bool IsValid => Errors.Count == 0;
    }
}
