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
        [HttpPost("{eventId}")]
        public async Task<IActionResult> BookEvent(int eventId)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            var eventInfo = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventInfo == null)
                return NotFound(new { message = "Event not found." });

            if (eventInfo.Status != "Published")
                return BadRequest(new { message = "This event is not available for booking." });

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Atomic seat reservation: only succeeds if a seat is still free.
            // This also takes the database write lock, so the checks below are safe.
            var seatTaken = await _context.Events
                .Where(e => e.EventId == eventId
                         && e.Status == "Published"
                         && e.BookedSeats < e.Capacity)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.BookedSeats, e => e.BookedSeats + 1));

            if (seatTaken == 0)
                return BadRequest(new { message = "Event is fully booked." });

            var alreadyBooked = await _context.Bookings
                .AnyAsync(b => b.EventId == eventId
                            && b.UserId == userId
                            && b.Status == "Confirmed");

            if (alreadyBooked)
                return Conflict(new { message = "You have already booked this event." });

            var booking = new Booking
            {
                UserId = userId,
                EventId = eventId,
                BookingDate = DateTime.UtcNow,
                Status = "Confirmed"
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var remaining = await _context.Events
                .AsNoTracking()
                .Where(e => e.EventId == eventId)
                .Select(e => e.Capacity - e.BookedSeats)
                .FirstAsync();

            return Ok(new
            {
                message = "Event booked successfully.",
                bookingId = booking.BookingId,
                eventId = eventId,
                status = booking.Status,
                remainingSeats = remaining
            });
        }

        // GET: api/booking/my
        [HttpGet("my")]
        public async Task<IActionResult> GetMyBookings()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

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
        [HttpDelete("{bookingId}")]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            var booking = await _context.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId);

            if (booking == null)
                return NotFound(new { message = "Booking not found." });

            if (booking.Status == "Cancelled")
                return BadRequest(new { message = "Booking is already cancelled." });

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Only the request that flips Confirmed -> Cancelled frees the seat.
            var cancelled = await _context.Bookings
                .Where(b => b.BookingId == bookingId
                         && b.UserId == userId
                         && b.Status == "Confirmed")
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, "Cancelled"));

            if (cancelled == 0)
                return BadRequest(new { message = "Booking is already cancelled." });

            await _context.Events
                .Where(e => e.EventId == booking.EventId && e.BookedSeats > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.BookedSeats, e => e.BookedSeats - 1));

            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Booking cancelled successfully.",
                bookingId = bookingId,
                status = "Cancelled"
            });
        }
    }
}