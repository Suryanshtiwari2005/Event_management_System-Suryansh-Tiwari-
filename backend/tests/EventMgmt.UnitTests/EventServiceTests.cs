using EventMgmt.Application.DTOs;
using EventMgmt.Application.Services;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Domain.Exceptions;
using EventMgmt.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.UnitTests;

public class EventServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly EventService _sut;
    private readonly ApplicationUser _organiser;
    private readonly ApplicationUser _participant;
    private readonly Category _category;

    public EventServiceTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_conn)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _organiser = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Organiser", Email = "org@test.com", UserName = "org@test.com" };
        _participant = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Participant", Email = "p@test.com", UserName = "p@test.com" };
        _db.Users.AddRange(_organiser, _participant);

        _category = new Category { Name = "Conference" };
        _db.Categories.Add(_category);
        _db.SaveChanges();

        _sut = new EventService(_db);
    }

    [Fact]
    public async Task CreateAndPublishEvent_LifecycleWorks()
    {
        var created = await _sut.CreateAsync(_organiser.Id, new CreateEventRequest(
            "Tech Summit", "Annual tech summit", _category.Id, "Main Hall", null,
            DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(5).AddHours(4), 100));

        created.Status.Should().Be("Draft");

        await _sut.PublishAsync(created.Id, _organiser.Id, UserRoles.EventOrganiser);
        var fetched = await _sut.GetByIdAsync(created.Id, _participant.Id, UserRoles.Participant);
        fetched.Status.Should().Be("Published");
    }

    [Fact]
    public async Task UpdateEvent_WhenCapacityBelowConfirmed_ThrowsBadRequest()
    {
        var created = await _sut.CreateAsync(_organiser.Id, new CreateEventRequest(
            "Workshop", "Desc", _category.Id, "Room 1", null,
            DateTime.UtcNow.AddDays(3), DateTime.UtcNow.AddDays(3).AddHours(2), 2));
        await _sut.PublishAsync(created.Id, _organiser.Id, UserRoles.EventOrganiser);

        var bookingSvc = new BookingService(_db);
        await bookingSvc.BookEventAsync(created.Id, _participant.Id);

        Func<Task> act = () => _sut.UpdateAsync(created.Id, _organiser.Id, UserRoles.EventOrganiser,
            new UpdateEventRequest("Workshop", "Desc", _category.Id, "Room 1", null,
                DateTime.UtcNow.AddDays(3), DateTime.UtcNow.AddDays(3).AddHours(2), 0));

        await act.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task CancelEvent_CancelsActiveBookingsAndNotifiesParticipants()
    {
        var created = await _sut.CreateAsync(_organiser.Id, new CreateEventRequest(
            "Hackathon", "Desc", _category.Id, "Hub", null,
            DateTime.UtcNow.AddDays(4), DateTime.UtcNow.AddDays(5), 10));
        await _sut.PublishAsync(created.Id, _organiser.Id, UserRoles.EventOrganiser);

        var bookingSvc = new BookingService(_db);
        var booking = await bookingSvc.BookEventAsync(created.Id, _participant.Id);

        await _sut.CancelAsync(created.Id, _organiser.Id, UserRoles.EventOrganiser, "Weather");

        var updatedBooking = await _db.Bookings.FindAsync(booking.BookingId);
        updatedBooking!.Status.Should().Be(BookingStatus.Cancelled);

        var cancelNotif = await _db.Notifications
            .FirstOrDefaultAsync(n => n.UserId == _participant.Id && n.Type == NotificationType.EventCancelled);
        cancelNotif.Should().NotBeNull();
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}
