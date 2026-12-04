
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventManagementSystem.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        if (User.IsInRole("Super Admin"))
            return RedirectToAction("Admin");

        if (User.IsInRole("Event Organiser"))
            return RedirectToAction("Organizer");

        return RedirectToAction("Participant");
    }

    [Authorize(Roles = "Super Admin")]
    public async Task<IActionResult> Admin()
    {
        ViewBag.TotalUsers = await _context.Users.CountAsync();
        ViewBag.TotalOrganisers = await _context.Users.CountAsync(
            u => u.Role == "Event Organiser"
        );
        ViewBag.TotalParticipants = await _context.Users.CountAsync(
            u => u.Role == "Participant"
        );

        ViewBag.TotalEvents = await _context.Events.CountAsync();
        ViewBag.PublishedEvents = await _context.Events.CountAsync(
            e => e.Status == "Published"
        );

        ViewBag.TotalBookings = await _context.Bookings.CountAsync();
        ViewBag.ConfirmedBookings = await _context.Bookings.CountAsync(
            b => b.Status == "Confirmed"
        );
        ViewBag.CancelledBookings = await _context.Bookings.CountAsync(
            b => b.Status == "Cancelled"
        );

        ViewBag.RecentEvents = await _context.Events
            .AsNoTracking()
            .OrderByDescending(e => e.EventDate)
            .Take(5)
            .ToListAsync();

        return View();
    }

    [Authorize(Roles = "Event Organiser")]
    public async Task<IActionResult> Organizer()
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );

        if (!int.TryParse(userIdValue, out int userId))
            return Challenge();

        var myEvents = await _context.Events
            .AsNoTracking()
            .Where(e => e.CreatedByUserId == userId)
            .OrderByDescending(e => e.EventDate)
            .ToListAsync();

        var myEventIds = myEvents
            .Select(e => e.EventId)
            .ToList();

        var myBookings = await _context.Bookings
            .AsNoTracking()
            .Where(b => myEventIds.Contains(b.EventId))
            .ToListAsync();

        ViewBag.TotalEvents = myEvents.Count;

        ViewBag.PublishedEvents = myEvents.Count(
            e => e.Status == "Published"
        );

        ViewBag.DraftEvents = myEvents.Count(
            e => e.Status == "Draft"
        );

        ViewBag.TotalBookings = myBookings.Count;

        ViewBag.ConfirmedBookings = myBookings.Count(
            b => b.Status == "Confirmed"
        );

        ViewBag.CancelledBookings = myBookings.Count(
            b => b.Status == "Cancelled"
        );

        ViewBag.TotalCapacity = myEvents.Sum(
            e => e.Capacity
        );

        ViewBag.BookedSeats = myEvents.Sum(
            e => e.BookedSeats
        );

        return View(myEvents);
    }

    [Authorize(Roles = "Participant")]
    public async Task<IActionResult> Participant()
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );

        if (!int.TryParse(userIdValue, out int userId))
            return Challenge();

        var bookings = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();

        var confirmedBookings = bookings
            .Where(b => b.Status == "Confirmed")
            .ToList();

        ViewBag.TotalBookings = bookings.Count;
        ViewBag.ConfirmedBookings = confirmedBookings.Count;
        ViewBag.CancelledBookings = bookings.Count(
            b => b.Status == "Cancelled"
        );

        ViewBag.UpcomingBookings = confirmedBookings.Count(
            b => b.Event != null &&
                 b.Event.EventDate > DateTime.Now
        );

        return View(bookings);
    }
}
