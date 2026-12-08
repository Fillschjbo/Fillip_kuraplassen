using Fillip_kursplassen.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Data;

public static class DbSeeder
{
    public const string DemoPassword = "FillipIsAwsome123!";

    public static async Task SeedAsync(KursplassenDbContext db)
    {
        if (await db.Users.AnyAsync())
            return;

        var hasher = new PasswordHasher<User>();
        var now =  DateTime.UtcNow;
        
        User CreateUser(string name, string email, UserRole role)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                DisplayName = name,
                Email = email,
                Role = role,
                CreatedAtUtc = now
            };
            user.PasswordHash = hasher.HashPassword(user, DemoPassword);
            return user;
        }

        Course CreateCourse(User owner, string title, string description, DateTime startsAtUtc,
            DateTime endsAtUtc, string location, int capacity, CourseStatus status)
        {
            return new Course
            {
                Id = Guid.NewGuid(),
                OwnerUserId = owner.Id,
                Title = title,
                Description = description,
                StartsAtUtc = startsAtUtc,
                EndsAtUtc = endsAtUtc,
                Location = location,
                Capacity = capacity,
                Status = status,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
        }

        // Active registration
        Registration CreateActiveRegistration(Course course, User participant)
        {
            return new Registration
            {
                Id = Guid.NewGuid(),
                CourseId = course.Id,
                ParticipantUserId = participant.Id,
                ActiveParticipantUserId = participant.Id,
                RegisteredAtUtc = now,
                CancelledAtUtc = null
            };
        }

        // Cancelled registration
        Registration CreateCancelledRegistration(Course course, User participant)
        {
            return new Registration
            {
                Id = Guid.NewGuid(),
                CourseId = course.Id,
                ParticipantUserId = participant.Id,
                ActiveParticipantUserId = null,
                RegisteredAtUtc = now,
                CancelledAtUtc = now
            };
        }

        static DateTime Utc(int month, int day, int hour) =>
            new(2026, month, day, hour, 0, 0, DateTimeKind.Utc);

        //Users
        var ida = CreateUser("Ida Hansen", "ida@example.com", UserRole.Instructor);
        var omar = CreateUser("Omar Ali", "omar@example.com", UserRole.Instructor);
        var nora = CreateUser("Nora Berg", "nora@example.com", UserRole.Participant);
        var emil = CreateUser("Emil Olsen", "emil@example.com", UserRole.Participant);
        var sara = CreateUser("Sara Nilsen", "sara@example.com", UserRole.Participant);
        var jonas = CreateUser("Jonas Lund", "jonas@example.com", UserRole.Participant);

        db.Users.AddRange(ida, omar, nora, emil, sara, jonas);

        // Courses
        var python = CreateCourse(ida, "Grunnleggende Python",
            "Introduksjon til Python: variabler, løkker, funksjoner og enkle skript.",
            Utc(12, 15, 9), Utc(12, 15, 14), "Sandefjord, rom A", 12, CourseStatus.Published);
        
        var sql = CreateCourse(omar, "Introduksjon til SQL",
            "Grunnleggende SQL: SELECT, JOIN, GROUP BY og enkel datamodellering.",
            Utc(12, 16, 9), Utc(12, 16, 12), "Nettbasert", 2, CourseStatus.Published);
        
        var restApi = CreateCourse(ida, "REST API med ASP.NET Core",
            "Bygg et REST API med controllere, DTO-er, EF Core og JWT.",
            Utc(12, 17, 9), Utc(12, 17, 15), "Sandefjord, rom B", 10, CourseStatus.Draft);
        
        var git = CreateCourse(omar, "Git og GitHub",
            "Versjonskontroll med Git: commits, brancher, merge og pull requests.",
            Utc(12, 18, 9), Utc(12, 18, 12), "Nettbasert", 8, CourseStatus.Cancelled);
        
        var docker = CreateCourse(omar, "Docker for utviklere",
            "Containere, images, Dockerfile og docker compose for utviklere.",
            Utc(11, 10, 9), Utc(11, 10, 14), "Sandefjord, rom A", 10, CourseStatus.Published);

        var security = CreateCourse(ida, "Sikkerhet i webapplikasjoner",
            "OWASP Top 10, autentisering, autorisasjon og sikker håndtering av data.",
            Utc(12, 21, 9), Utc(12, 21, 13), "Nettbasert", 6, CourseStatus.Published);

        db.Courses.AddRange(python, sql, restApi, git, docker, security);

        //Registrations
        db.Registrations.AddRange(
            CreateActiveRegistration(python, nora),
            CreateActiveRegistration(python, emil),
            CreateActiveRegistration(sql, nora),
            CreateActiveRegistration(sql, sara),
            CreateCancelledRegistration(security, jonas));

        await db.SaveChangesAsync();
    }
}