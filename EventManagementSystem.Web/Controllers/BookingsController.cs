
using System.Security.Claims;
using EventManagementSystem.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers;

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
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );

        var eventItem = await _context.Events
            .FirstOrDefaultAsync(e => e.EventId == eventId);

        if (eventItem == null || eventItem.Status != "Published")
        {
            TempData["ErrorMessage"] = "This event is not available.";
            return RedirectToAction(nameof(MyBookings));
        }

        var alreadyBooked = await _context.Bookings.AnyAsync(
            b => b.UserId == userId
                 && b.EventId == eventId
                 && b.Status == "Confirmed"
        );

        if (alreadyBooked)
        {
            TempData["ErrorMessage"] = "You have already booked this event.";
            return RedirectToAction(nameof(MyBookings));
        }

        if (eventItem.BookedSeats >= eventItem.Capacity)
        {
            TempData["ErrorMessage"] = "Sorry, this event is fully booked.";
            return RedirectToAction(nameof(MyBookings));
        }

        var booking = new EventManagementSystem.Web.Models.Booking
        {
            UserId = userId,
            EventId = eventId,
            BookingDate = DateTime.UtcNow,
            Status = "Confirmed"
        };

        _context.Bookings.Add(booking);
        eventItem.BookedSeats++;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Your event booking was successful!";

        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );

        var booking = await _context.Bookings
            .Include(b => b.Event)
            .FirstOrDefaultAsync(
                b => b.BookingId == id && b.UserId == userId
            );

        if (booking == null)
            return NotFound();

        if (booking.Status != "Confirmed")
        {
            TempData["ErrorMessage"] = "This booking is already cancelled.";
            return RedirectToAction(nameof(MyBookings));
        }

        booking.Status = "Cancelled";

        if (booking.Event != null && booking.Event.BookedSeats > 0)
        {
            booking.Event.BookedSeats--;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Booking cancelled successfully.";

        return RedirectToAction(nameof(MyBookings));
    }
}
