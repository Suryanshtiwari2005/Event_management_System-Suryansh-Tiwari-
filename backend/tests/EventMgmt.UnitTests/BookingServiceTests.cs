using EventMgmt.Application.Services;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Domain.Exceptions;
using EventMgmt.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.UnitTests;

public class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly BookingService _sut;

    private readonly ApplicationUser _organiser;
    private readonly ApplicationUser _p1;
    private readonly ApplicationUser _p2;
    private readonly ApplicationUser _p3;
    private readonly Event _event;

    public BookingServiceTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_conn)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _organiser = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Organiser", Email = "org@test.com", UserName = "org@test.com" };
        _p1 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Participant 1", Email = "p1@test.com", UserName = "p1@test.com" };
        _p2 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Participant 2", Email = "p2@test.com", UserName = "p2@test.com" };
        _p3 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Participant 3", Email = "p3@test.com", UserName = "p3@test.com" };
        _db.Users.AddRange(_organiser, _p1, _p2, _p3);

        var cat = new Category { Name = "Workshop" };
        _db.Categories.Add(cat);
        _db.SaveChanges();

        _event = new Event
        {
            Title = "Test Workshop",
            Description = "Hands-on",
            CategoryId = cat.Id,
            OrganiserId = _organiser.Id,
            Location = "Online",
            StartDateTime = DateTime.UtcNow.AddDays(2),
            EndDateTime = DateTime.UtcNow.AddDays(2).AddHours(2),
            Capacity = 1,
            Status = EventStatus.Published
        };
        _db.Events.Add(_event);
        _db.SaveChanges();

        _sut = new BookingService(_db);
    }

    [Fact]
    public async Task BookEvent_WhenCapacityAvailable_ReturnsConfirmedAndCreatesNotification()
    {
        var result = await _sut.BookEventAsync(_event.Id, _p1.Id);

        result.Status.Should().Be("Confirmed");
        result.WaitlistPosition.Should().BeNull();

        var notif = await _db.Notifications.FirstOrDefaultAsync(n => n.UserId == _p1.Id);
        notif.Should().NotBeNull();
        notif!.Type.Should().Be(NotificationType.BookingConfirmed);
    }

    [Fact]
    public async Task BookEvent_WhenAlreadyBooked_ThrowsConflictException()
    {
        await _sut.BookEventAsync(_event.Id, _p1.Id);

        Func<Task> act = () => _sut.BookEventAsync(_event.Id, _p1.Id);
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task BookEvent_WhenFull_AddsToWaitlistInOrder()
    {
        await _sut.BookEventAsync(_event.Id, _p1.Id);
        var w1 = await _sut.BookEventAsync(_event.Id, _p2.Id);
        var w2 = await _sut.BookEventAsync(_event.Id, _p3.Id);

        w1.Status.Should().Be("Waitlisted");
        w1.WaitlistPosition.Should().Be(1);
        w2.Status.Should().Be("Waitlisted");
        w2.WaitlistPosition.Should().Be(2);
    }

    [Fact]
    public async Task CancelBooking_WhenConfirmedCancelled_AutoPromotesEarliestWaitlisted()
    {
        var b1 = await _sut.BookEventAsync(_event.Id, _p1.Id);
        var w1 = await _sut.BookEventAsync(_event.Id, _p2.Id);
        var w2 = await _sut.BookEventAsync(_event.Id, _p3.Id);

        await _sut.CancelBookingAsync(b1.BookingId, _p1.Id, UserRoles.Participant);

        var promoted = await _db.Bookings.FindAsync(w1.BookingId);
        promoted!.Status.Should().Be(BookingStatus.Confirmed);
        promoted.WaitlistPosition.Should().BeNull();

        var stillWaitlisted = await _db.Bookings.FindAsync(w2.BookingId);
        stillWaitlisted!.Status.Should().Be(BookingStatus.Waitlisted);
        stillWaitlisted.WaitlistPosition.Should().Be(1);

        var promoNotif = await _db.Notifications
            .FirstOrDefaultAsync(n => n.UserId == _p2.Id && n.Type == NotificationType.Promoted);
        promoNotif.Should().NotBeNull();
    }

    [Fact]
    public async Task CancelBooking_ByUnauthorizedParticipant_ThrowsForbiddenException()
    {
        var b1 = await _sut.BookEventAsync(_event.Id, _p1.Id);

        Func<Task> act = () => _sut.CancelBookingAsync(b1.BookingId, _p2.Id, UserRoles.Participant);
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}
