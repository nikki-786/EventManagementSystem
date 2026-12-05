using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace EventManagementSystem.Web.Models
{
    public class EventFormViewModel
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

        [Required]
        [RegularExpression(
            "^(Automatic|Custom|None)$",
            ErrorMessage = "Please select a valid image option."
        )]
        public string ImageOption { get; set; } = "Automatic";

        public IFormFile? ImageFile { get; set; }
    }
}