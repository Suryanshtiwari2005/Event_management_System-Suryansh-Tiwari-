using EventMgmt.Domain.Enums;

namespace EventMgmt.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;
    public Guid ParticipantId { get; set; }
    public ApplicationUser Participant { get; set; } = null!;
    public BookingStatus Status { get; set; }
    public int? WaitlistPosition { get; set; }
    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
    public bool Attended { get; set; } = false;
}
