
using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Web.Models
{
    public class Event
    {
        [Key]
        public int EventId { get; set; }

        [Required]
        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public DateTime EventDate { get; set; }

        [Required]
        [MaxLength(200)]
        public string Venue { get; set; } = string.Empty;

        [Required]
        public int Capacity { get; set; }

        public int BookedSeats { get; set; } = 0;

        [Required]
        public string Status { get; set; } = "Draft";

        public int CreatedByUserId { get; set; }

        [Required]
        [MaxLength(20)]
        public string ImageOption { get; set; } = "Automatic";

        [MaxLength(500)]
        public string? ImagePath { get; set; }

        // Ticket pricing
        public bool IsPaid { get; set; } = false;

        public decimal TicketPrice { get; set; } = 0;
    }
}
