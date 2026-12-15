using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Venufied_APPDEV.Models
{
    public enum NatureOfActivity
    {
        [Display(Name = "Administrative Office")]
        AdministrativeOffice = 1,

        [Display(Name = "Subject / Academic Program Requirement")]
        AcademicRequirement = 2,

        [Display(Name = "Student Org Non-Academic Activity")]
        StudentOrgNonAcademic = 3,

        [Display(Name = "Research / Extension Activity")]
        ResearchOrExtension = 4
    }

    public enum BookingStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Cancelled = 4
    }

    public class Booking
    {
        public int Id { get; set; }

        // Relationships to UserAccount and Venue
        [Required]
        public int UserAccountId { get; set; }
        public UserAccount? UserAccount { get; set; }

        [Required]
        public int VenueId { get; set; }
        public Venue? Venue { get; set; }

        // Section 1: Requesting Party Details
        [Required, StringLength(150)]
        public string RequestingPartyOrOrg { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string PersonInCharge { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Position { get; set; } = string.Empty;

        [Required, StringLength(40)]
        public string ContactNumber { get; set; } = string.Empty;

        // Section 2: Activity & Endorsement Upload
        [Required]
        public NatureOfActivity NatureOfActivity { get; set; }

        [Required, StringLength(150)]
        public string EventTitle { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Purpose { get; set; } = string.Empty;

        [Required]
        public DateTime StartDateTime { get; set; }

        [Required]
        public DateTime EndDateTime { get; set; }

        [Range(1, 50000)]
        public int ExpectedAttendees { get; set; }

        [StringLength(150)]
        public string? EndorserOrAdviserName { get; set; }

        [StringLength(300)]
        public string? EndorsementPdfPath { get; set; }

        // Section 3: Fee Estimation, FaMO Assessment & Waivers
        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal EstimatedVenueRentalFee { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal? AssessedEnergyFee { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Range(0, 1000000)]
        public decimal? FinalTotalFee { get; set; }

        public bool IsVenueRentalWaived { get; set; } = false;

        public bool IsEnergyFeeWaived { get; set; } = false;

        // Warnings, Status & FaMO Remarks
        public bool HasScheduleConflictWarning { get; set; } = false;

        public bool HasCapacityWarning { get; set; } = false;

        [Required]
        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [StringLength(500)]
        public string? FamoRemarks { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAtUtc { get; set; }
    }
}