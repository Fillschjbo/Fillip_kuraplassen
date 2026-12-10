using System;
using System.Collections.Generic;

namespace Fillip_kursplassen.Entities;

public enum UserRole { Participant, Instructor }

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    // Navigation properties: relationships, not columns
    public List<Course> OwnedCourses { get; set; } = new();
    public List<Registration> Registrations { get; set; } = new();
}
