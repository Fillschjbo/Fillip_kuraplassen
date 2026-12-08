using System;
using System.Collections.Generic;

namespace Fillip_kursplassen.Entities;

public enum CourseStatus { Draft, Published, Cancelled }

public class Course
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public CourseStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    // Navigation properties
    public User Owner { get; set; } = null!;
    public List<Registration> Registrations { get; set; } = new();
}
