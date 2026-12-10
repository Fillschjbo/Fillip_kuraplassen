using Fillip_kursplassen.Data;
using Fillip_kursplassen.Entities;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Tests.TestSupport;

public class SqliteKursplassenDbContext(DbContextOptions<KursplassenDbContext> options) : KursplassenDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>().Property(u => u.Role).HasColumnType("TEXT");
        modelBuilder.Entity<Course>().Property(c => c.Status).HasColumnType("TEXT");
    }
}
