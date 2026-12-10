# Kursplassen API

REST API for publishing courses and registering participants, built for the Emne 3 exam at Gokstad Akademiet.

Instructors create and manage the courses they own. Participants see open courses, register, and view or cancel their own registrations. A course has a capacity, a participant can only have one active registration per course, and a course can never be overbooked.

## Tech stack

- ASP.NET Core Web API (.NET 10) with controllers, dependency injection and a service layer
- MySQL 8 with Entity Framework Core 9 (Pomelo provider), code-first with migrations
- JWT bearer authentication, passwords hashed with `PasswordHasher<User>` (PBKDF2)
- OpenAPI + Swagger UI, with XML documentation comments on controllers, DTOs and service interfaces (shown as summaries, field descriptions and response codes in Swagger)
- xUnit, Moq, `FakeTimeProvider`, `WebApplicationFactory` and SQLite in-memory for tests

## Project structure

```
Fillip_kursplassen.sln
Fillip_kursplassen/                 API project
  Controllers/                      Auth, Courses, Registrations (HTTP only, no business logic)
  Services/                         Business rules, ownership checks, token creation
  Dtos/                             Request and response records (entities are never returned)
  Entities/                         User, Course, Registration
  Data/                             KursplassenDbContext (Fluent mapping) and DbSeeder
  Migrations/                       EF Core migrations (InitialCreate)
  Errors/                           AppException types and GlobalExceptionHandler
  Extensions/                       Reading the user id from the JWT
  Options/                          JwtOptions
  Fillip_kursplassen.http           Example requests
Fillip_kursplassen.Tests/           Unit and integration tests
```

## Prerequisites

- .NET SDK 10
- Docker (or a local MySQL 8 server)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

## Running the solution

1. Start MySQL in Docker:

   ```bash
   docker run --name kursplassen-mysql -e MYSQL_ROOT_PASSWORD=devpassword -p 3306:3306 -d mysql:8
   ```

   The connection string is in `Fillip_kursplassen/appsettings.Development.json`. Change it if you use another server or password.

2. Create the database and tables from the migrations:

   ```bash
   dotnet ef database update --project Fillip_kursplassen
   ```

3. Start the API:

   ```bash
   dotnet run --project Fillip_kursplassen
   ```

   The API runs on `http://localhost:5156`.

   - Swagger UI: `http://localhost:5156/swagger` (click **Authorize** and paste a token from login)
   - Health check: `http://localhost:5156/health`

4. Try the requests in `Fillip_kursplassen/Fillip_kursplassen.http` (Rider or VS Code REST Client). They are ordered so tokens and ids from earlier requests are reused later.

### Test data

In the Development environment the API seeds the test data from appendix 1 of the exam the first time it starts (only if the `users` table is empty): 6 users, 6 courses and 5 registrations.

All seeded users have the password `FillipIsAwsome123!`.

| User | Email | Role |
|---|---|---|
| Ida Hansen | ida@example.com | Instructor |
| Omar Ali | omar@example.com | Instructor |
| Nora Berg | nora@example.com | Participant |
| Emil Olsen | emil@example.com | Participant |
| Sara Nilsen | sara@example.com | Participant |
| Jonas Lund | jonas@example.com | Participant |

To reset the database to the original test data:

```bash
dotnet ef database drop --project Fillip_kursplassen -f
```
```bash
dotnet ef database update --project Fillip_kursplassen
```

Then start the API again.

## Database: code-first

I chose **code-first** with EF Core. The entities and the Fluent API mapping in `KursplassenDbContext` are the source of truth, and the migration `InitialCreate` creates the schema. The mapping follows the ER diagram:

- Table and column names in snake_case (`users`, `courses`, `registrations`, `owner_user_id`, ...)
- `char(36)` ids, `datetime(6)` timestamps, `varchar` lengths from the diagram, `text` description, `int unsigned` capacity
- `role` and `status` stored as MySQL `enum(...)` columns
- Unique index on `users.email`
- `courses.owner_user_id` → `users.id` (restrict), `registrations.course_id` → `courses.id` (cascade), `registrations.participant_user_id` → `users.id` (restrict)

Code-first made it easy to keep the model, the migrations and the tests in sync, and the migration files document exactly how the database was created.

### One active registration per participant and course

`registrations.active_participant_user_id` is set to the participant's id while the registration is active and set to `NULL` when it is cancelled. A unique index on `(course_id, active_participant_user_id)` makes the database itself reject a second active registration, while cancelled rows (with `NULL`) can exist many times as history.

### No overbooking

`RegistrationService.RegisterAsync` runs in a transaction and locks the course row with `SELECT ... FOR UPDATE` before counting active registrations. Two requests for the last spot are serialized: the second one waits for the first to commit and then sees that the course is full. I tested this against MySQL with 8 simultaneous requests for 1 free spot, and exactly one got `201 Created`.

## Endpoints

| Method | Route | Access | Success |
|---|---|---|---|
| POST | `/api/auth/register` | Anonymous | 201 |
| POST | `/api/auth/login` | Anonymous | 200 |
| GET | `/api/courses` | Anonymous | 200 |
| GET | `/api/courses/{courseId}` | Anonymous (drafts only for the owner) | 200 |
| GET | `/api/courses/mine` | Instructor | 200 |
| POST | `/api/courses` | Instructor | 201 |
| PUT | `/api/courses/{courseId}` | CourseOwner | 200 |
| DELETE | `/api/courses/{courseId}` | CourseOwner | 204 |
| POST | `/api/courses/{courseId}/registrations` | Participant | 201 |
| GET | `/api/registrations/mine` | Participant | 200 |
| DELETE | `/api/registrations/{registrationId}` | RegistrationOwner | 204 |
| GET | `/health` | Anonymous | 200 |

`GET /api/courses/mine` is an extra endpoint so instructors can see their own drafts and cancelled courses.

## Security and authorization

- Register always creates a **Participant**. The role is set by the system and never read from the request body.
- The JWT contains the user id, email and role. Controllers read the user id from the token (`User.GetUserId()`), never from the body.
- `[Authorize(Roles = ...)]` checks the account role. **CourseOwner** and **RegistrationOwner** are checked in the service layer by comparing the owner id with the id from the token:
  - Changing or deleting another instructor's course → `403 Forbidden`
  - Cancelling another participant's registration → `403 Forbidden`
  - Drafts and cancelled courses return `404` to everyone except the owner, so their existence is not revealed.
- Login returns the same `401` message for an unknown email and a wrong password, to avoid revealing which emails are registered.
- The JWT signing key in `appsettings.Development.json` is a development-only key. In production it should come from an environment variable or a secret store.

## Validation and error handling

- Request DTOs use data annotations (`[Required]`, `[StringLength]`, `[EmailAddress]`, `[Range(1, 10000)]`). `CourseRequest` also implements `IValidatableObject` to require that the end time is after the start time. Invalid input returns `400` with a `ValidationProblemDetails` body listing each field.
- Business rule violations throw small exception types (`NotFoundException`, `ConflictException`, `ForbiddenException`, `UnauthorizedException`). `GlobalExceptionHandler` turns them into `ProblemDetails` with the right status code.
- Any unexpected exception is logged with full details and returns a generic `500` with no stack trace or internal information.

| Situation | Status |
|---|---|
| Invalid fields | 400 |
| Missing or invalid token | 401 |
| Wrong role or not the owner | 403 |
| Course or registration not found (or a draft you don't own) | 404 |
| Course full, started or cancelled; already registered; email taken; deleting a course with active registrations; capacity below active registrations | 409 |
| Too many login/register attempts | 429 |

## Logging

Structured logging through `ILogger` with message templates, for example `User {UserId} registered for course {CourseId}`. Only ids are logged. Passwords, password hashes and JWTs are never logged. Expected errors are logged as warnings, unexpected errors as errors.

## Health check

`GET /health` uses ASP.NET Core health checks with `AddDbContextCheck`, so it reports `Unhealthy` if the API cannot reach MySQL. The API process being up is not enough if the database is down.

```json
{ "status": "Healthy", "checks": [ { "name": "database", "status": "Healthy" } ] }
```

## Rate limiting

`POST /api/auth/register` and `POST /api/auth/login` share a fixed-window limit of **5 requests per minute per IP address**. Further requests get `429 Too Many Requests` with a `Retry-After` header.

**Why these endpoints:** login is where an attacker would guess passwords (brute force and credential stuffing), and register can be abused to create many fake accounts. Both are anonymous and password hashing is deliberately slow, so they are also the most expensive endpoints to call. A normal user never needs more than a few attempts a minute. The course list is left unlimited because it is cheap and public.

**Limitations:** the counters are kept in memory, so they reset on restart and are not shared between several API instances. Users behind the same IP address (for example a school network) share one limit. In production I would use a distributed limiter (for example Redis) and could also limit per email address.

## Tests

Run all tests (MySQL and Docker are **not** needed):

```bash
dotnet test
```

29 tests in `Fillip_kursplassen.Tests`:

**Unit tests** (`Unit/`)

- `AuthServiceTests` mocks `IPasswordHasher<User>` and `ITokenService` with **Moq**. It checks that register creates a Participant with a hashed password and normalized email, that a duplicate email gives a conflict, and that a wrong password or unknown email gives `401` without creating a token.
- `RegistrationServiceTests` uses **FakeTimeProvider** as a stub for the clock, so "the course has started" can be tested without depending on today's date. It covers full, started, draft and duplicate registrations, cancelling someone else's registration, and that cancelling frees the spot.
- `CourseServiceTests` covers ownership (403), lowering capacity below active registrations (409), deleting with active registrations (409), draft visibility and available spots.
- `CourseRequestValidationTests` tests the "end after start" rule.

**Integration tests** (`Integration/`)

- `KursplassenApiFactory` starts the real API in memory with `WebApplicationFactory<Program>` and replaces MySQL with an SQLite in-memory database. Requests go through the whole pipeline: routing, JWT authentication, authorization, validation, controllers, services, EF Core and the exception handler.
- `ApiTests` covers the health check, register and login, `401` without a token, `403` for the wrong role and the wrong owner, `400` for invalid input, the full registration flow (full course → `409`, cancel → `204`, the spot is freed) and deleting a course with registrations (`409`).
- `RateLimitTests` checks that the 6th login attempt within a minute returns `429` with `Retry-After`.

SQLite does not understand MySQL `enum(...)` column types, so the tests use a small subclass (`SqliteKursplassenDbContext`) that maps those two columns as `TEXT`. Everything else uses the same mapping as production.

**Limitation:** the `SELECT ... FOR UPDATE` row lock only exists in MySQL, so the automated tests use a normal read there. The overbooking protection was tested manually against MySQL (see "No overbooking" above).

## Example requests

`Fillip_kursplassen/Fillip_kursplassen.http` contains requests for:

- register and login (tokens are saved automatically for the following requests)
- validation errors (`400`)
- the course flow: list, details, an instructor's own courses, create, publish (update) and delete
- authorization errors: no token (`401`), the wrong role, another instructor's course and another participant's registration (`403`)
- registration: register, full course (`409`), already registered (`409`), my registrations, cancel (`204`), and deleting a course with active registrations (`409`)
- the health check and the rate limit (`429`)

## Known limitations and possible improvements

- Dates read from MySQL come back without a `Z` (`DateTimeKind.Unspecified`), even though they are stored as UTC. A value converter that sets `DateTimeKind.Utc` would fix this.
- Validation errors are returned as `application/json` instead of `application/problem+json`, because of `[Produces("application/json")]` on the controllers. The body is still a `ValidationProblemDetails`.
- The seed data uses fixed dates in December 2026 from the exam appendix, so the "upcoming" courses will be in the past after that.
- Instructor accounts can only be created by the seeder. An admin endpoint for promoting users would be a natural next step.
- Filtering, sorting and pagination on the course list are not implemented.

## Use of AI

I used Claude (Anthropic) as an assistant throughout the project.

**How I used it**

- To break the exam text down into steps and plan the order of the work.
- For explanations while I set up the solution, the projects, the NuGet packages and the `DbContext` myself, for example how the constructor with `DbContextOptions<T>` and `: base(options)` works.
- To review my own Fluent API mapping against the ER diagram. It pointed out mistakes that I then fixed myself: a navigation property mapped as a column, `datetime` instead of `datetime(6)`, wrong string lengths, missing `text`, relationships and the unique index.
- For troubleshooting.

**How it affected the solution**

It sped up the work a lot and influenced several design choices, for example the `active_participant_user_id` + unique index pattern, `SELECT ... FOR UPDATE` against overbooking, the exception types mapped to `ProblemDetails`, and `TimeProvider` so the time rules could be tested.

**Mistakes and limitations I discovered**

- I first put validation attributes on the DTO records as `[property: Required]`. That made ASP.NET Core throw an `InvalidOperationException`, so **every** request returned `500`.
- Some packages pulled in versions of MySqlConnector and Microsoft.OpenApi with known vulnerabilities. `dotnet list package --vulnerable` found them, and they were pinned to patched versions.
- An integration test expected `application/problem+json` on validation errors, but the API returns `application/json`. The test was wrong about the real behavior, which I now document as a limitation instead of hiding it.
