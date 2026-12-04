using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;
using EventManagementSystem.Models;

namespace EventManagementSystem.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingsController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. Display all published events - Public access
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var events = await _context.Events
                .Where(e => e.IsPublished)
                .ToListAsync();

            return View(events);
        }

        // 2. Display registration form - Participant only
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> Create(int? eventId)
        {
            if (eventId == null)
                return NotFound();

            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e =>
                    e.EventId == eventId && e.IsPublished);

            if (eventItem == null)
                return NotFound();

            if (eventItem.AvailableSeats <= 0)
                return BadRequest("No seats available.");

            ViewBag.EventItem = eventItem;

            return View();
        }

        // 3. Save participant registration
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> Create(int eventId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
                return Unauthorized();

            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e =>
                    e.EventId == eventId && e.IsPublished);

            if (eventItem == null)
                return NotFound();

            if (eventItem.AvailableSeats <= 0)
                return BadRequest("No seats available.");

            // Prevent duplicate active bookings.
            var alreadyBooked = await _context.Bookings
                .AnyAsync(b =>
                    b.EventId == eventId &&
                    b.ParticipantEmail == user.Email &&
                    b.Status == "Confirmed");

            if (alreadyBooked)
                return BadRequest("You have already booked this event.");

            var booking = new Booking
            {
                EventId = eventId,
                ParticipantName = user.FullName,
                ParticipantEmail = user.Email,
                BookingDate = DateTime.UtcNow,
                Status = "Confirmed"
            };

            eventItem.AvailableSeats--;

            _context.Bookings.Add(booking);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // 4. Display only the logged-in participant's booking history
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> History()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
                return Unauthorized();

            var bookings = await _context.Bookings
                .Include(b => b.Event)
                .Where(b => b.ParticipantEmail == user.Email)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            ViewBag.SearchEmail = user.Email;

            return View(bookings);
        }

        // 5. Cancel only the logged-in participant's booking
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> Cancel(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
                return Unauthorized();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                .FirstOrDefaultAsync(b =>
                    b.BookingId == id &&
                    b.ParticipantEmail == user.Email);

            if (booking == null)
                return NotFound();

            if (booking.Status == "Cancelled")
                return BadRequest("This booking is already cancelled.");

            booking.Status = "Cancelled";

            if (booking.Event != null)
            {
                booking.Event.AvailableSeats = Math.Min(
                    booking.Event.AvailableSeats + 1,
                    booking.Event.Capacity
                );
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(History));
        }
    }
}
