
namespace EventManagementSystem.Web.Models
{
    public class AttendeeViewModel
    {
        public int BookingId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public DateTime BookingDate { get; set; }

        public string Status { get; set; } = string.Empty;

        public string TicketNumber { get; set; } = string.Empty;

        public bool IsCheckedIn { get; set; }

        public DateTime? CheckedInAt { get; set; }
    }
}
