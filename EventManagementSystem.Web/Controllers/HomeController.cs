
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

    public async Task<IActionResult> Index()
    {
        var events = await _context.Events
            .Where(e => e.Status == "Published")
            .OrderBy(e => e.EventDate)
            .ToListAsync();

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

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
