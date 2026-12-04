using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;
using System.Text;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        // Display Reports
        public async Task<IActionResult> Index()
        {
            ViewBag.TotalEvents = await _context.Events.CountAsync();

            ViewBag.TotalCapacity = await _context.Events
                .SumAsync(e => (int?)e.Capacity) ?? 0;

            ViewBag.PublishedEvents = await _context.Events
                .CountAsync(e => e.IsPublished);

            ViewBag.TotalBookings = await _context.Bookings
                .CountAsync();

            ViewBag.ConfirmedBookings = await _context.Bookings
                .CountAsync(b => b.Status == "Confirmed");

            ViewBag.CancelledBookings = await _context.Bookings
                .CountAsync(b => b.Status == "Cancelled");

            var reports = await _context.Events
                .Select(e => new EventReportViewModel
                {
                    EventId = e.EventId,
                    EventTitle = e.Title,
                    Capacity = e.Capacity,
                    AvailableSeats = e.AvailableSeats,

                    TotalBookings = _context.Bookings.Count(
                        b => b.EventId == e.EventId),

                    ConfirmedBookings = _context.Bookings.Count(
                        b => b.EventId == e.EventId &&
                             b.Status == "Confirmed"),

                    CancelledBookings = _context.Bookings.Count(
                        b => b.EventId == e.EventId &&
                             b.Status == "Cancelled")
                })
                .OrderBy(r => r.EventTitle)
                .ToListAsync();

            return View(reports);
        }

        // Download Event Reports as CSV
        public async Task<IActionResult> ExportCsv()
        {
            var reports = await _context.Events
                .Select(e => new
                {
                    e.EventId,
                    e.Title,
                    e.Capacity,
                    e.AvailableSeats,

                    TotalBookings = _context.Bookings.Count(
                        b => b.EventId == e.EventId),

                    ConfirmedBookings = _context.Bookings.Count(
                        b => b.EventId == e.EventId &&
                             b.Status == "Confirmed"),

                    CancelledBookings = _context.Bookings.Count(
                        b => b.EventId == e.EventId &&
                             b.Status == "Cancelled")
                })
                .OrderBy(e => e.Title)
                .ToListAsync();

            var csv = new StringBuilder();

            csv.AppendLine(
                "Event ID,Event Title,Capacity,Available Seats,Total Bookings,Confirmed Bookings,Cancelled Bookings");

            foreach (var item in reports)
            {
                // Escape double quotes in event titles
                var safeTitle = item.Title.Replace("\"", "\"\"");

                csv.AppendLine(
                    $"{item.EventId},\"{safeTitle}\"," +
                    $"{item.Capacity},{item.AvailableSeats}," +
                    $"{item.TotalBookings},{item.ConfirmedBookings}," +
                    $"{item.CancelledBookings}");
            }

            // UTF-8 encoding for Excel compatibility
            var bytes = new UTF8Encoding(true).GetBytes(csv.ToString());

            return File(
                bytes,
                "text/csv",
                $"EventReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            );
        }
    }

    // ViewModel for Event Reports
    public class EventReportViewModel
    {
        public int EventId { get; set; }

        public string EventTitle { get; set; } = string.Empty;

        public int Capacity { get; set; }

        public int AvailableSeats { get; set; }

        public int TotalBookings { get; set; }

        public int ConfirmedBookings { get; set; }

        public int CancelledBookings { get; set; }
    }
}
