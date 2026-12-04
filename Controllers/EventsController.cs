using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EventManagementSystem.Data;
using EventManagementSystem.Models;

namespace EventManagementSystem.Controllers
{
    [Authorize]
    public class EventsController : Controller
    {
        private readonly AppDbContext _context;

        public EventsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Display all events - Organiser and SuperAdmin
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public async Task<IActionResult> Index()
        {
            var events = await _context.Events.ToListAsync();
            return View(events);
        }

        // 2. Display event details
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (eventItem == null)
                return NotFound();

            return View(eventItem);
        }

        // 3. Show create event form
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public IActionResult Create()
        {
            return View();
        }

        // 4. Save a new event
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public async Task<IActionResult> Create(Event eventItem)
        {
            if (eventItem.Capacity <= 0)
            {
                ModelState.AddModelError(
                    nameof(eventItem.Capacity),
                    "Capacity must be greater than zero.");
            }

            if (ModelState.IsValid)
            {
                eventItem.AvailableSeats = eventItem.Capacity;
                eventItem.CreatedAt = DateTime.UtcNow;

                // New events must start as drafts.
                eventItem.IsPublished = false;

                _context.Events.Add(eventItem);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(eventItem);
        }

        // 5. Show edit event form
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var eventItem = await _context.Events.FindAsync(id);

            if (eventItem == null)
                return NotFound();

            return View(eventItem);
        }

        // 6. Update an existing event
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public async Task<IActionResult> Edit(int id, Event eventItem)
        {
            if (id != eventItem.EventId)
                return NotFound();

            if (eventItem.Capacity <= 0)
            {
                ModelState.AddModelError(
                    nameof(eventItem.Capacity),
                    "Capacity must be greater than zero.");
            }

            var existingEvent = await _context.Events.FindAsync(id);

            if (existingEvent == null)
                return NotFound();

            // Count bookings that are still confirmed.
            var confirmedBookings = await _context.Bookings
                .CountAsync(b =>
                    b.EventId == id && b.Status == "Confirmed");

            if (eventItem.Capacity < confirmedBookings)
            {
                ModelState.AddModelError(
                    nameof(eventItem.Capacity),
                    $"Capacity cannot be less than the {confirmedBookings} confirmed bookings.");
            }

            if (ModelState.IsValid)
            {
                existingEvent.Title = eventItem.Title;
                existingEvent.Description = eventItem.Description;
                existingEvent.Venue = eventItem.Venue;
                existingEvent.EventDate = eventItem.EventDate;
                existingEvent.Capacity = eventItem.Capacity;

                // Preserve seats already occupied by confirmed bookings.
                existingEvent.AvailableSeats =
                    eventItem.Capacity - confirmedBookings;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(eventItem);
        }

        // 7. Show delete confirmation - SuperAdmin only
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var eventItem = await _context.Events
                .FirstOrDefaultAsync(e => e.EventId == id);

            if (eventItem == null)
                return NotFound();

            return View(eventItem);
        }

        // 8. Delete an event - SuperAdmin only
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var eventItem = await _context.Events.FindAsync(id);

            if (eventItem == null)
                return NotFound();

            // Do not delete events that have booking records.
            var hasBookings = await _context.Bookings
                .AnyAsync(b => b.EventId == id);

            if (hasBookings)
            {
                return BadRequest(
                    "This event cannot be deleted because booking records exist.");
            }

            _context.Events.Remove(eventItem);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // 9. Publish an event
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,EventOrganiser")]
        public async Task<IActionResult> Publish(int id)
        {
            var eventItem = await _context.Events.FindAsync(id);

            if (eventItem == null)
                return NotFound();

            eventItem.IsPublished = true;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
