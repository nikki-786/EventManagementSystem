
using System.Security.Claims;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.DTOs;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public EventController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/event
        // Anyone can view published events
        [HttpGet]
        public async Task<IActionResult> GetEvents()
        {
            var events = await _context.Events
                .AsNoTracking()
                .Where(e => e.Status == "Published")
                .ToListAsync();

            return Ok(events);
        }

        // GET: api/event/manage
        // Only Admins and Organisers can view all events
        [Authorize(Roles = "Super Admin,Event Organiser")]
        [HttpGet("manage")]
        public async Task<IActionResult> GetAllEvents()
        {
            var events = await _context.Events
                .AsNoTracking()
                .ToListAsync();

            return Ok(events);
        }

        // POST: api/event
        // Only Admins and Organisers can create events
        [Authorize(Roles = "Super Admin,Event Organiser")]
        [HttpPost]
        public async Task<IActionResult> CreateEvent(
            CreateEventRequest request)
        {
            if (request.EventDate <= DateTime.Now)
            {
                return BadRequest(new
                {
                    message = "Event date must be in the future."
                });
            }

            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Unauthorized();
            }

            var newEvent = new Event
            {
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                EventDate = request.EventDate,
                Venue = request.Venue.Trim(),
                Capacity = request.Capacity,
                BookedSeats = 0,
                Status = "Draft",
                CreatedByUserId = userId
            };

            _context.Events.Add(newEvent);
            await _context.SaveChangesAsync();

            return Ok(newEvent);
        }

        // PUT: api/event/{id}
        // Only Admins and Organisers can edit events
        [Authorize(Roles = "Super Admin,Event Organiser")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEvent(
            int id, CreateEventRequest request)
        {
            var existingEvent = await _context.Events
                .FindAsync(id);

            if (existingEvent == null)
            {
                return NotFound(new
                {
                    message = "Event not found."
                });
            }

            if (request.EventDate <= DateTime.Now)
            {
                return BadRequest(new
                {
                    message = "Event date must be in the future."
                });
            }

            if (request.Capacity < existingEvent.BookedSeats)
            {
                return BadRequest(new
                {
                    message = "Capacity cannot be less than booked seats."
                });
            }

            existingEvent.Title = request.Title.Trim();
            existingEvent.Description = request.Description.Trim();
            existingEvent.EventDate = request.EventDate;
            existingEvent.Venue = request.Venue.Trim();
            existingEvent.Capacity = request.Capacity;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Event updated successfully.",
                eventDetails = existingEvent
            });
        }

        // PATCH: api/event/{id}/publish
        // Only Admins and Organisers can publish events
        [Authorize(Roles = "Super Admin,Event Organiser")]
        [HttpPatch("{id}/publish")]
        public async Task<IActionResult> PublishEvent(int id)
        {
            var existingEvent = await _context.Events
                .FindAsync(id);

            if (existingEvent == null)
            {
                return NotFound(new
                {
                    message = "Event not found."
                });
            }

            existingEvent.Status = "Published";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Event published successfully.",
                eventId = existingEvent.EventId,
                status = existingEvent.Status
            });
        }
    }
}
