using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Infrastructure.Services;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole<Guid>> roleManager)
    {
        foreach (var roleName in UserRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }

        var admin = await EnsureUserAsync(userManager, "Super Admin", "admin@xyzevents.com", "Admin@123", UserRoles.SuperAdmin, "Management");
        var organiser = await EnsureUserAsync(userManager, "Priya Sharma", "organiser@xyzevents.com", "Organiser@123", UserRoles.EventOrganiser, "Events Team");
        var participant = await EnsureUserAsync(userManager, "Rahul Verma", "participant@xyzevents.com", "Participant@123", UserRoles.Participant, "Engineering");

        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Technical Conference", Description = "Large-scale tech summits and keynotes" },
                new Category { Name = "Workshop", Description = "Hands-on technical and skill-building sessions" },
                new Category { Name = "Webinar", Description = "Online interactive sessions" },
                new Category { Name = "Hackathon", Description = "Collaborative coding and innovation sprints" },
                new Category { Name = "Cultural Event", Description = "Team celebrations and cultural programs" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.AppSettings.AnyAsync())
        {
            db.AppSettings.AddRange(
                new AppSetting { Key = "ReminderHoursBeforeEvent", Value = "24", Description = "Hours before event start to trigger in-app reminders" },
                new AppSetting { Key = "AllowWaitlistAutoPromote", Value = "true", Description = "Automatically promote earliest waitlisted participant on cancellation" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Events.AnyAsync())
        {
            var categories = await db.Categories.ToListAsync();
            var now = DateTime.UtcNow;

            db.Events.AddRange(
                new Event
                {
                    Title = ".NET 8 & Azure Cloud Summit 2026",
                    Description = "Full-day technical conference covering ASP.NET Core 8, Clean Architecture, GitHub Actions CI/CD, and Azure App Service.",
                    CategoryId = categories.First(c => c.Name == "Technical Conference").Id,
                    OrganiserId = organiser.Id,
                    Location = "Bengaluru Tech Park - Main Auditorium",
                    StartDateTime = now.AddDays(5),
                    EndDateTime = now.AddDays(5).AddHours(6),
                    Capacity = 50,
                    Status = EventStatus.Published
                },
                new Event
                {
                    Title = "React + TypeScript Hands-on Workshop",
                    Description = "Interactive workshop on building modern SPAs with React 18, TanStack Query, and Tailwind CSS.",
                    CategoryId = categories.First(c => c.Name == "Workshop").Id,
                    OrganiserId = organiser.Id,
                    Location = "Online (Microsoft Teams)",
                    StartDateTime = now.AddDays(2),
                    EndDateTime = now.AddDays(2).AddHours(3),
                    Capacity = 2,
                    Status = EventStatus.Published
                },
                new Event
                {
                    Title = "XYZ Annual Innovation Hackathon",
                    Description = "24-hour internal hackathon to build AI-powered productivity tools.",
                    CategoryId = categories.First(c => c.Name == "Hackathon").Id,
                    OrganiserId = admin.Id,
                    Location = "Hyderabad Innovation Hub",
                    StartDateTime = now.AddDays(12),
                    EndDateTime = now.AddDays(13),
                    Capacity = 30,
                    Status = EventStatus.Published
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Bookings.AnyAsync())
        {
            var summit = await db.Events.FirstOrDefaultAsync(e => e.Title == ".NET 8 & Azure Cloud Summit 2026");
            if (summit != null)
            {
                db.Bookings.Add(new Booking
                {
                    EventId = summit.Id,
                    ParticipantId = participant.Id,
                    Status = BookingStatus.Confirmed,
                    BookedAt = DateTime.UtcNow
                });
                db.Notifications.Add(new Notification
                {
                    UserId = participant.Id,
                    EventId = summit.Id,
                    Type = NotificationType.BookingConfirmed,
                    Title = $"Booking Confirmed: {summit.Title}",
                    Message = $"Your seat for '{summit.Title}' on {summit.StartDateTime:dd MMM yyyy HH:mm} UTC is confirmed.",
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string fullName,
        string email,
        string password,
        string role,
        string department)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                FullName = fullName,
                Email = email,
                UserName = email,
                Department = department,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };
            await userManager.CreateAsync(user, password);
            await userManager.AddToRoleAsync(user, role);
        }
        return user;
    }
}
