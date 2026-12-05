
using System.Diagnostics;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? venue,
        DateTime? date,
        string? ticketType,
        string? sort)
    {
        var eventsQuery = _context.Events
            .Where(e => e.Status == "Published")
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            eventsQuery = eventsQuery.Where(e =>
                e.Title.Contains(search) ||
                e.Description.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(venue))
        {
            eventsQuery = eventsQuery.Where(e =>
                e.Venue.Contains(venue));
        }

        if (date.HasValue)
        {
            var selectedDate = date.Value.Date;

            eventsQuery = eventsQuery.Where(e =>
                e.EventDate.Date == selectedDate);
        }

        if (ticketType == "Free")
        {
            eventsQuery = eventsQuery.Where(e => !e.IsPaid);
        }
        else if (ticketType == "Paid")
        {
            eventsQuery = eventsQuery.Where(e => e.IsPaid);
        }

        eventsQuery = sort switch
        {
            "latest" => eventsQuery.OrderByDescending(e => e.EventDate),
            "price-low" => eventsQuery
                .OrderBy(e => e.TicketPrice)
                .ThenBy(e => e.EventDate),
            "price-high" => eventsQuery
                .OrderByDescending(e => e.TicketPrice)
                .ThenBy(e => e.EventDate),
            _ => eventsQuery.OrderBy(e => e.EventDate)
        };

        var events = await eventsQuery.ToListAsync();

        ViewBag.Search = search;
        ViewBag.Venue = venue;
        ViewBag.Date = date?.ToString("yyyy-MM-dd");
        ViewBag.TicketType = ticketType;
        ViewBag.Sort = sort;

        return View(events);
    }

    public async Task<IActionResult> Details(int id)
    {
        var eventItem = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e =>
                e.EventId == id && e.Status == "Published");

        if (eventItem == null)
            return NotFound();

        return View(eventItem);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
