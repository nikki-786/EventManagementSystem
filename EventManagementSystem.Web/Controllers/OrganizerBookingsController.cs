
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
                    Status = booking.Status,
                    TicketNumber = booking.TicketNumber,
                    IsCheckedIn = booking.IsCheckedIn,
                    CheckedInAt = booking.CheckedInAt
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
        public async Task<IActionResult> Scanner(int eventId)
        {
            var eventItem = await GetAuthorizedEvent(eventId);

            if (eventItem == null)
                return NotFound();

            ViewBag.EventId = eventItem.EventId;
            ViewBag.EventTitle = eventItem.Title;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyTicket(
            int eventId,
            string ticketNumber)
        {
            var eventItem = await GetAuthorizedEvent(eventId);

            if (eventItem == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(ticketNumber))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Please scan a valid QR code."
                });
            }

            ticketNumber = ticketNumber.Trim();

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.EventId == eventId &&
                    b.TicketNumber == ticketNumber);

            if (booking == null)
            {
                return Json(new
                {
                    success = false,
                    status = "Invalid",
                    message = "Invalid ticket. This ticket does not belong to this event."
                });
            }

            if (booking.Status != "Confirmed")
            {
                return Json(new
                {
                    success = false,
                    status = "Cancelled",
                    message = "This ticket has been cancelled."
                });
            }

            var checkedInAt = DateTime.UtcNow;

            var updated = await _context.Bookings
                .Where(b =>
                    b.BookingId == booking.BookingId &&
                    b.Status == "Confirmed" &&
                    !b.IsCheckedIn)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.IsCheckedIn, true)
                    .SetProperty(b => b.CheckedInAt, checkedInAt));

            if (updated == 0)
            {
                return Json(new
                {
                    success = false,
                    status = "AlreadyCheckedIn",
                    message = "This ticket has already been used for check-in."
                });
            }

            return Json(new
            {
                success = true,
                status = "Valid",
                message = "Ticket verified! Check-in successful.",
                eventName = eventItem.Title,
                ticketNumber = booking.TicketNumber,
                checkedInAt = checkedInAt.ToLocalTime()
                    .ToString("dd MMM yyyy, hh:mm tt")
            });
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
                    Status = booking.Status,
                    TicketNumber = booking.TicketNumber,
                    IsCheckedIn = booking.IsCheckedIn,
                    CheckedInAt = booking.CheckedInAt
                }
            ).ToListAsync();

            var csv = new StringBuilder();

            csv.AppendLine(
                "Booking ID,Attendee Name,Email,Booking Date,Status,Ticket Number,Checked In,Checked In At");

            foreach (var attendee in attendees)
            {
                csv.AppendLine(string.Join(",",
                    CsvField(attendee.BookingId.ToString()),
                    CsvField(attendee.FullName),
                    CsvField(attendee.Email),
                    CsvField(attendee.BookingDate.ToLocalTime()
                        .ToString("dd MMM yyyy HH:mm")),
                    CsvField(attendee.Status),
                    CsvField(attendee.TicketNumber),
                    CsvField(attendee.IsCheckedIn ? "Yes" : "No"),
                    CsvField(attendee.CheckedInAt?.ToLocalTime()
                        .ToString("dd MMM yyyy HH:mm") ?? "")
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
