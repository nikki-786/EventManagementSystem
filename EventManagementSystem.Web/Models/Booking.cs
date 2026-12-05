
using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Web.Models
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int EventId { get; set; }

        public DateTime BookingDate { get; set; } = DateTime.UtcNow;

        [Required]
        public string Status { get; set; } = "Confirmed";

        [Required]
        [MaxLength(50)]
        public string TicketNumber { get; set; } = string.Empty;

        public bool IsCheckedIn { get; set; } = false;

        public DateTime? CheckedInAt { get; set; }

        public Event? Event { get; set; }
    }
}
