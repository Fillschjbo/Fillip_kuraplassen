using System.Net.Http.Headers;
using Fillip_kursplassen.Data;
using Fillip_kursplassen.Entities;
using Fillip_kursplassen.Services;
using Fillip_kursplassen.Tests.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Fillip_kursplassen.Tests.Integration;

public class KursplassenApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Kursplassen", "Server=not-used-in-tests");
        builder.UseSetting("Jwt:Key", "integration-test-signing-key-that-is-long-enough-1234567890");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<KursplassenDbContext>();
            services.RemoveAll<DbContextOptions<KursplassenDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<KursplassenDbContext>));

            var options = new DbContextOptionsBuilder<KursplassenDbContext>().UseSqlite(_connection).Options;
            services.AddSingleton(options);
            services.AddScoped<KursplassenDbContext>(_ => new SqliteKursplassenDbContext(options));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<KursplassenDbContext>().Database.EnsureCreated();
        return host;
    }

    public async Task<User> AddUserAsync(UserRole role, string name)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KursplassenDbContext>();
        var user = TestDatabase.NewUser(role, name);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public HttpClient CreateClientFor(User user)
    {
        using var scope = Services.CreateScope();
        var (token, _) = scope.ServiceProvider.GetRequiredService<ITokenService>().CreateToken(user);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
