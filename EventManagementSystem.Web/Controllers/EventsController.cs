
using System.Security.Claims;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.Models;
using EventManagementSystem.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers;

[Authorize(Roles = "Super Admin,Event Organiser")]
public class EventsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly EventImageService _imageService;

    public EventsController(
        ApplicationDbContext context,
        EventImageService imageService)
    {
        _context = context;
        _imageService = imageService;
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
        return View(new EventFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventFormViewModel request)
    {
        if (request.ImageOption == "Custom" &&
            (request.ImageFile == null || request.ImageFile.Length == 0))
        {
            ModelState.AddModelError(
                nameof(request.ImageFile),
                "Please upload an event cover image."
            );
        }

        if (request.IsPaid && request.TicketPrice <= 0)
        {
            ModelState.AddModelError(
                nameof(request.TicketPrice),
                "Paid events must have a ticket price greater than ₹0."
            );
        }

        if (!request.IsPaid)
        {
            request.TicketPrice = 0;
        }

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
            CreatedByUserId = userId,
            ImageOption = request.ImageOption,
            IsPaid = request.IsPaid,
            TicketPrice = request.IsPaid ? request.TicketPrice : 0
        };

        if (request.ImageOption == "Custom")
        {
            try
            {
                newEvent.ImagePath = await _imageService.SaveAsync(
                    request.ImageFile!
                );
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError(
                    nameof(request.ImageFile),
                    ex.Message
                );

                return View(request);
            }
        }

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
        {
            return Forbid();
        }

        var request = new EventFormViewModel
        {
            Title = existingEvent.Title,
            Description = existingEvent.Description,
            EventDate = existingEvent.EventDate,
            Venue = existingEvent.Venue,
            Capacity = existingEvent.Capacity,
            ImageOption = existingEvent.ImageOption,
            IsPaid = existingEvent.IsPaid,
            TicketPrice = existingEvent.TicketPrice
        };

        ViewBag.EventId = id;
        ViewBag.CurrentImagePath = existingEvent.ImagePath;

        return View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        EventFormViewModel request)
    {
        var existingEvent = await _context.Events.FindAsync(id);

        if (existingEvent == null)
            return NotFound();

        if (!User.IsInRole("Super Admin") &&
            existingEvent.CreatedByUserId != int.Parse(
                User.FindFirstValue(ClaimTypes.NameIdentifier)!
            ))
        {
            return Forbid();
        }

        if (request.EventDate <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(request.EventDate),
                "Event date must be in the future."
            );
        }

        if (request.Capacity < existingEvent.BookedSeats)
        {
            ModelState.AddModelError(
                nameof(request.Capacity),
                "Capacity cannot be less than booked seats."
            );
        }

        if (request.IsPaid && request.TicketPrice <= 0)
        {
            ModelState.AddModelError(
                nameof(request.TicketPrice),
                "Paid events must have a ticket price greater than ₹0."
            );
        }

        if (!request.IsPaid)
        {
            request.TicketPrice = 0;
        }

        if (request.ImageOption == "Custom" &&
            request.ImageFile == null &&
            string.IsNullOrWhiteSpace(existingEvent.ImagePath))
        {
            ModelState.AddModelError(
                nameof(request.ImageFile),
                "Please upload an event cover image."
            );
        }

        ViewBag.EventId = id;
        ViewBag.CurrentImagePath = existingEvent.ImagePath;

        if (!ModelState.IsValid)
            return View(request);

        var oldImagePath = existingEvent.ImagePath;
        string? newImagePath = existingEvent.ImagePath;

        if (request.ImageOption == "Custom" &&
            request.ImageFile != null &&
            request.ImageFile.Length > 0)
        {
            try
            {
                newImagePath = await _imageService.SaveAsync(
                    request.ImageFile
                );
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError(
                    nameof(request.ImageFile),
                    ex.Message
                );

                return View(request);
            }
        }
        else if (request.ImageOption != "Custom")
        {
            newImagePath = null;
        }

        existingEvent.Title = request.Title.Trim();
        existingEvent.Description = request.Description.Trim();
        existingEvent.EventDate = request.EventDate;
        existingEvent.Venue = request.Venue.Trim();
        existingEvent.Capacity = request.Capacity;
        existingEvent.ImageOption = request.ImageOption;
        existingEvent.ImagePath = newImagePath;
        existingEvent.IsPaid = request.IsPaid;
        existingEvent.TicketPrice = request.IsPaid
            ? request.TicketPrice
            : 0;

        await _context.SaveChangesAsync();

        if (oldImagePath != newImagePath)
        {
            await _imageService.DeleteAsync(oldImagePath);
        }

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
        {
            return Forbid();
        }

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
