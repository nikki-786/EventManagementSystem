
using System.Security.Claims;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.DTOs;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers;

[Authorize(Roles = "Super Admin,Event Organiser")]
public class EventsController : Controller
{
    private readonly ApplicationDbContext _context;

    public EventsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Manage()
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );

        var events = await _context.Events
            .AsNoTracking()
            .Where(e => User.IsInRole("Super Admin") ||
                        e.CreatedByUserId == userId)
            .OrderByDescending(e => e.EventDate)
            .ToListAsync();

        return View(events);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateEventRequest());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateEventRequest request)
    {
        if (!ModelState.IsValid)
            return View(request);

        if (request.EventDate <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(request.EventDate),
                "Event date must be in the future."
            );

            return View(request);
        }

        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!
        );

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

        TempData["SuccessMessage"] = "Event created successfully.";

        return RedirectToAction(nameof(Manage));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var existingEvent = await _context.Events.FindAsync(id);

        if (existingEvent == null)
            return NotFound();

        if (!User.IsInRole("Super Admin") &&
            existingEvent.CreatedByUserId != int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!
            ))
            return Forbid();

        var request = new CreateEventRequest
        {
            Title = existingEvent.Title,
            Description = existingEvent.Description,
            EventDate = existingEvent.EventDate,
            Venue = existingEvent.Venue,
            Capacity = existingEvent.Capacity
        };

        ViewBag.EventId = id;

        return View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, CreateEventRequest request)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.EventId = id;
            return View(request);
        }

        var existingEvent = await _context.Events.FindAsync(id);

        if (existingEvent == null)
            return NotFound();

        if (!User.IsInRole("Super Admin") &&
            existingEvent.CreatedByUserId != int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!
            ))
            return Forbid();

        if (request.EventDate <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(request.EventDate),
                "Event date must be in the future."
            );

            ViewBag.EventId = id;
            return View(request);
        }

        if (request.Capacity < existingEvent.BookedSeats)
        {
            ModelState.AddModelError(
                nameof(request.Capacity),
                "Capacity cannot be less than booked seats."
            );

            ViewBag.EventId = id;
            return View(request);
        }

        existingEvent.Title = request.Title.Trim();
        existingEvent.Description = request.Description.Trim();
        existingEvent.EventDate = request.EventDate;
        existingEvent.Venue = request.Venue.Trim();
        existingEvent.Capacity = request.Capacity;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Event updated successfully.";

        return RedirectToAction(nameof(Manage));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id)
    {
        var existingEvent = await _context.Events.FindAsync(id);

        if (existingEvent == null)
            return NotFound();

        if (!User.IsInRole("Super Admin") &&
            existingEvent.CreatedByUserId != int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!
            ))
            return Forbid();

        if (existingEvent.EventDate <= DateTime.Now)
        {
            TempData["ErrorMessage"] =
                "Past events cannot be published.";

            return RedirectToAction(nameof(Manage));
        }

        existingEvent.Status = "Published";

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Event published successfully.";

        return RedirectToAction(nameof(Manage));
    }
}
