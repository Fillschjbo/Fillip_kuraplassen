using System.ComponentModel.DataAnnotations;
using Fillip_kursplassen.Dtos;

namespace Fillip_kursplassen.Tests.Unit;

public class CourseRequestValidationTests
{
    private static readonly DateTime Start = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);

    private static List<ValidationResult> Validate(CourseRequest request)
        => request.Validate(new ValidationContext(request)).ToList();

    [Fact]
    public void End_before_start_is_invalid()
    {
        var request = new CourseRequest("Kurs", "Beskrivelse", Start, Start.AddHours(-1), "Oslo", 10, null);

        var error = Assert.Single(Validate(request));
        Assert.Contains(nameof(CourseRequest.EndsAtUtc), error.MemberNames);
    }

    [Fact]
    public void End_equal_to_start_is_invalid()
    {
        var request = new CourseRequest("Kurs", "Beskrivelse", Start, Start, "Oslo", 10, null);

        Assert.Single(Validate(request));
    }

    [Fact]
    public void End_after_start_is_valid()
    {
        var request = new CourseRequest("Kurs", "Beskrivelse", Start, Start.AddHours(2), "Oslo", 10, null);

        Assert.Empty(Validate(request));
    }
}
