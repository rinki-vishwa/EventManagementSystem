using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;

namespace EventManagementSystem.Controllers
{
    [Authorize(Roles = "SuperAdmin,EventOrganiser")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Event statistics
            ViewBag.TotalEvents = await _context.Events.CountAsync();

            ViewBag.PublishedEvents = await _context.Events
                .CountAsync(e => e.IsPublished);

            // Booking statistics
            ViewBag.TotalBookings = await _context.Bookings.CountAsync();

            ViewBag.ConfirmedBookings = await _context.Bookings
                .CountAsync(b => b.Status == "Confirmed");

            ViewBag.CancelledBookings = await _context.Bookings
                .CountAsync(b => b.Status == "Cancelled");

            // Available seats
            ViewBag.AvailableSeats = await _context.Events
                .Where(e => e.IsPublished)
                .SumAsync(e => (int?)e.AvailableSeats) ?? 0;

            return View();
        }
    }
}
