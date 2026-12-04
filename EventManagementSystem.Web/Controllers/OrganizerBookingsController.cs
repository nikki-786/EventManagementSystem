
using System.Security.Claims;
using System.Text;
using EventManagementSystem.Web.Data;
using EventManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Web.Controllers
{
    [Authorize(Roles = "Super Admin,Event Organiser")]
    public class OrganizerBookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrganizerBookingsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<Event?> GetAuthorizedEvent(int eventId)
        {
            var eventItem = await _context.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EventId == eventId);

            if (eventItem == null)
                return null;

            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return null;

            if (!User.IsInRole("Super Admin") &&
                eventItem.CreatedByUserId != userId)
            {
                return null;
            }

            return eventItem;
        }

        public async Task<IActionResult> Attendees(int eventId)
        {
            var eventItem = await GetAuthorizedEvent(eventId);

            if (eventItem == null)
                return NotFound();

            var attendees = await (
                from booking in _context.Bookings.AsNoTracking()
                join user in _context.Users.AsNoTracking()
                    on booking.UserId equals user.UserId
                where booking.EventId == eventId
                orderby booking.BookingDate descending
                select new AttendeeViewModel
                {
                    BookingId = booking.BookingId,
                    FullName = user.FullName,
                    Email = user.Email,
                    BookingDate = booking.BookingDate,
                    Status = booking.Status
                }
            ).ToListAsync();

            ViewBag.EventTitle = eventItem.Title;
            ViewBag.EventDate = eventItem.EventDate;
            ViewBag.Venue = eventItem.Venue;
            ViewBag.Capacity = eventItem.Capacity;
            ViewBag.BookedSeats = eventItem.BookedSeats;

            return View(attendees);
        }

        [HttpGet]
        public async Task<IActionResult> ExportAttendees(int eventId)
        {
            var eventItem = await GetAuthorizedEvent(eventId);

            if (eventItem == null)
                return NotFound();

            var attendees = await (
                from booking in _context.Bookings.AsNoTracking()
                join user in _context.Users.AsNoTracking()
                    on booking.UserId equals user.UserId
                where booking.EventId == eventId
                orderby booking.BookingDate descending
                select new AttendeeViewModel
                {
                    BookingId = booking.BookingId,
                    FullName = user.FullName,
                    Email = user.Email,
                    BookingDate = booking.BookingDate,
                    Status = booking.Status
                }
            ).ToListAsync();

            var csv = new StringBuilder();

            csv.AppendLine(
                "Booking ID,Attendee Name,Email,Booking Date,Status");

            foreach (var attendee in attendees)
            {
                csv.AppendLine(string.Join(",",
                    CsvField(attendee.BookingId.ToString()),
                    CsvField(attendee.FullName),
                    CsvField(attendee.Email),
                    CsvField(attendee.BookingDate.ToLocalTime()
                        .ToString("dd MMM yyyy HH:mm")),
                    CsvField(attendee.Status)
                ));
            }

            var fileName =
                $"EventHub_Attendees_{eventItem.EventId}.csv";

            var bytes = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();

            return File(bytes, "text/csv", fileName);
        }

        private static string CsvField(string? value)
        {
            value ??= string.Empty;

            if (value.Length > 0 &&
                "=+-@\t\r".Contains(value[0]))
            {
                value = "'" + value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
