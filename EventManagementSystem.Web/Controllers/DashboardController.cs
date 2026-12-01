
using EventManagementSystem.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    public IActionResult Admin()
    {
        ViewBag.TotalUsers = _context.Users.Count();
        ViewBag.TotalEvents = _context.Events.Count();
        ViewBag.TotalBookings = _context.Bookings.Count();
        ViewBag.PublishedEvents = _context.Events.Count(
            e => e.Status == "Published"
        );

        return View();
    }

    [Authorize(Roles = "Event Organiser")]
    public IActionResult Organizer()
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );

        var myEvents = _context.Events
            .Where(e => e.CreatedByUserId == userId)
            .OrderByDescending(e => e.EventDate)
            .ToList();

        ViewBag.TotalEvents = myEvents.Count;
        ViewBag.PublishedEvents = myEvents.Count(
            e => e.Status == "Published"
        );

        return View(myEvents);
    }

    [Authorize(Roles = "Participant")]
    public IActionResult Participant()
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );

        ViewBag.TotalBookings = _context.Bookings.Count(
            b => b.UserId == userId
        );

        return View();
    }
}
