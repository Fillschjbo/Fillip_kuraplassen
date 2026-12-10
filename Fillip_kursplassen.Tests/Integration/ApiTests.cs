using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fillip_kursplassen.Dtos;
using Fillip_kursplassen.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Fillip_kursplassen.Tests.Integration;

public class ApiTests(KursplassenApiFactory factory) : IClassFixture<KursplassenApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static CourseRequest NewCourse(int capacity = 10, CourseStatus status = CourseStatus.Published)
    {
        var start = DateTime.UtcNow.AddDays(30);
        return new CourseRequest("Integrasjonskurs", "Kurs laget i en test", start, start.AddHours(3), "Oslo",
            capacity, status);
    }

    private async Task<CourseDetailsResponse> CreateCourseAsync(HttpClient instructor, CourseRequest request)
    {
        var response = await instructor.PostAsJsonAsync("/api/courses", request, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CourseDetailsResponse>(Json))!;
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy_database()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"Healthy\"", body);
        Assert.Contains("\"name\":\"database\"", body);
    }

    [Fact]
    public async Task Register_then_login_returns_participant_token()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@test.no";

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(email, "Passord123!", "Ny Bruker"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Passord123!"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(Json);
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
        Assert.Equal("Participant", auth.Role);
    }

    [Fact]
    public async Task Create_course_without_token_returns_401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/courses", NewCourse(), Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Participant_cannot_create_course()
    {
        var participant = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Participant, "Omar"));

        var response = await participant.PostAsJsonAsync("/api/courses", NewCourse(), Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_course_returns_400_problem_details()
    {
        var instructor = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Instructor, "Ida"));
        var invalid = NewCourse(capacity: 0) with { Title = "" };

        var response = await instructor.PostAsJsonAsync("/api/courses", invalid, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.Equal(400, problem!.Status);
        Assert.Contains("Title", problem.Errors.Keys);
        Assert.Contains("Capacity", problem.Errors.Keys);
    }

    [Fact]
    public async Task Instructor_cannot_change_another_instructors_course()
    {
        var owner = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Instructor, "Ida"));
        var other = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Instructor, "Emil"));
        var course = await CreateCourseAsync(owner, NewCourse());

        var response = await other.PutAsJsonAsync($"/api/courses/{course.Id}", NewCourse(), Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Registration_flow_respects_capacity_and_frees_spot_on_cancel()
    {
        var instructor = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Instructor, "Ida"));
        var omar = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Participant, "Omar"));
        var nora = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Participant, "Nora"));
        var course = await CreateCourseAsync(instructor, NewCourse(capacity: 1));

        var omarRegisters = await omar.PostAsync($"/api/courses/{course.Id}/registrations", null);
        Assert.Equal(HttpStatusCode.Created, omarRegisters.StatusCode);
        var registration = (await omarRegisters.Content.ReadFromJsonAsync<RegistrationResponse>(Json))!;

        var noraWhenFull = await nora.PostAsync($"/api/courses/{course.Id}/registrations", null);
        Assert.Equal(HttpStatusCode.Conflict, noraWhenFull.StatusCode);

        var noraCancelsOmars = await nora.DeleteAsync($"/api/registrations/{registration.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, noraCancelsOmars.StatusCode);

        var mine = await omar.GetFromJsonAsync<List<RegistrationResponse>>("/api/registrations/mine", Json);
        Assert.Contains(mine!, r => r.Id == registration.Id && r.IsActive);

        var omarCancels = await omar.DeleteAsync($"/api/registrations/{registration.Id}");
        Assert.Equal(HttpStatusCode.NoContent, omarCancels.StatusCode);

        var noraAfterCancel = await nora.PostAsync($"/api/courses/{course.Id}/registrations", null);
        Assert.Equal(HttpStatusCode.Created, noraAfterCancel.StatusCode);

        var details = await factory.CreateClient()
            .GetFromJsonAsync<CourseDetailsResponse>($"/api/courses/{course.Id}", Json);
        Assert.Equal(1, details!.ActiveRegistrations);
        Assert.Equal(0, details.AvailableSpots);
    }

    [Fact]
    public async Task Instructor_cannot_delete_course_with_active_registrations()
    {
        var instructor = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Instructor, "Ida"));
        var participant = factory.CreateClientFor(await factory.AddUserAsync(UserRole.Participant, "Omar"));
        var course = await CreateCourseAsync(instructor, NewCourse());
        await participant.PostAsync($"/api/courses/{course.Id}/registrations", null);

        var response = await instructor.DeleteAsync($"/api/courses/{course.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
