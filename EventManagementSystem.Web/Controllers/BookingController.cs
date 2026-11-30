
using System.Security.Claims;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Participant")]
    public class BookingController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BookingController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/booking/1
        // Register for an event
        [HttpPost("{eventId}")]
        public async Task<IActionResult> BookEvent(int eventId)
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var existingEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (existingEvent == null)
                return NotFound(new { message = "Event not found." });

            if (existingEvent.Status != "Published")
                return BadRequest(new { message = "This event is not available for booking." });

            var existingBooking = await _context.Bookings
                .AnyAsync(b => b.EventId == eventId &&
                               b.UserId == userId &&
                               b.Status == "Confirmed");

            if (existingBooking)
                return Conflict(new { message = "You have already booked this event." });

            if (existingEvent.BookedSeats >= existingEvent.Capacity)
                return BadRequest(new { message = "Event is fully booked." });

            var booking = new Booking
            {
                UserId = userId,
                EventId = eventId,
                BookingDate = DateTime.UtcNow,
                Status = "Confirmed"
            };

            existingEvent.BookedSeats++;

            _context.Bookings.Add(booking);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Event booked successfully.",
                bookingId = booking.BookingId,
                eventId = eventId,
                status = booking.Status,
                remainingSeats = existingEvent.Capacity - existingEvent.BookedSeats
            });
        }

        // GET: api/booking/my
        // View booking history
        [HttpGet("my")]
        public async Task<IActionResult> GetMyBookings()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.UserId == userId)
                .Join(
                    _context.Events,
                    booking => booking.EventId,
                    eventDetails => eventDetails.EventId,
                    (booking, eventDetails) => new
                    {
                        booking.BookingId,
                        booking.EventId,
                        EventTitle = eventDetails.Title,
                        EventDate = eventDetails.EventDate,
                        Venue = eventDetails.Venue,
                        booking.BookingDate,
                        booking.Status
                    })
                .ToListAsync();

            return Ok(bookings);
        }

        // DELETE: api/booking/1
        // Cancel a booking
        [HttpDelete("{bookingId}")]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.BookingId == bookingId &&
                    b.UserId == userId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (booking.Status == "Cancelled")
                return BadRequest(new { message = "Booking is already cancelled." });

            var existingEvent = await _context.Events
                .FindAsync(booking.EventId);

            if (existingEvent != null && booking.Status == "Confirmed")
            {
                existingEvent.BookedSeats--;
            }

            booking.Status = "Cancelled";

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Booking cancelled successfully.",
                bookingId = booking.BookingId,
                status = booking.Status
            });
        }
    }
}
