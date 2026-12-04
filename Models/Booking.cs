using System;
using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        [Required]
        public int EventId { get; set; }

        [Required]
        [StringLength(100)]
        public string ParticipantName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string ParticipantEmail { get; set; } = string.Empty;

        public DateTime BookingDate { get; set; } = DateTime.UtcNow;

        public string Status { get; set; } = "Confirmed";

        public Event? Event { get; set; }
    }
}
