
using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Web.DTOs
{
    public class CreateEventRequest
    {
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

        [Range(1, 100000)]
        public int Capacity { get; set; }
    }
}
