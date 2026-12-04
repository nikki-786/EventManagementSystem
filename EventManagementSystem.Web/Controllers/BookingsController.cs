
using System.Security.Claims;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers
{
    [Authorize(Roles = "Participant")]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> MyBookings()
        {
            var userId = int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!
            );

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Event)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int eventId)
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (!int.TryParse(userIdValue, out int userId))
                return Challenge();

            var eventInfo = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventInfo == null)
            {
                TempData["BookingError"] = "Event not found.";
                return RedirectToAction("Index", "Home", null, "events");
            }

            if (eventInfo.Status != "Published")
            {
                TempData["BookingError"] =
                    "This event is not available for booking.";

                return RedirectToAction("Index", "Home", null, "events");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var seatTaken = await _context.Events
                .Where(e => e.EventId == eventId
                         && e.Status == "Published"
                         && e.BookedSeats < e.Capacity)
                .ExecuteUpdateAsync(s =>
                    s.SetProperty(
                        e => e.BookedSeats,
                        e => e.BookedSeats + 1
                    )
                );

            if (seatTaken == 0)
            {
                TempData["BookingError"] =
                    "Sorry, this event just got fully booked.";

                return RedirectToAction("Index", "Home", null, "events");
            }

            var alreadyBooked = await _context.Bookings
                .AnyAsync(b => b.EventId == eventId
                            && b.UserId == userId
                            && b.Status == "Confirmed");

            if (alreadyBooked)
            {
                TempData["BookingError"] =
                    "You have already booked this event.";

                return RedirectToAction("Index", "Home", null, "events");
            }

            _context.Bookings.Add(new Booking
            {
                UserId = userId,
                EventId = eventId,
                BookingDate = DateTime.UtcNow,
                Status = "Confirmed"
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["BookingSuccess"] =
                $"You're booked for {eventInfo.Title}!";

            return RedirectToAction("Index", "Home", null, "events");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (!int.TryParse(userIdValue, out int userId))
                return Challenge();

            var booking = await _context.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.BookingId == id &&
                    b.UserId == userId &&
                    b.Status == "Confirmed"
                );

            if (booking == null)
            {
                TempData["ErrorMessage"] =
                    "Booking not found or already cancelled.";

                return RedirectToAction(nameof(MyBookings));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var updated = await _context.Bookings
                .Where(b =>
                    b.BookingId == id &&
                    b.UserId == userId &&
                    b.Status == "Confirmed"
                )
                .ExecuteUpdateAsync(s =>
                    s.SetProperty(b => b.Status, "Cancelled")
                );

            if (updated == 0)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "This booking has already been cancelled.";

                return RedirectToAction(nameof(MyBookings));
            }

            await _context.Events
                .Where(e =>
                    e.EventId == booking.EventId &&
                    e.BookedSeats > 0
                )
                .ExecuteUpdateAsync(s =>
                    s.SetProperty(
                        e => e.BookedSeats,
                        e => e.BookedSeats - 1
                    )
                );

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Your booking has been cancelled successfully.";

            return RedirectToAction(nameof(MyBookings));
        }
    }
}
