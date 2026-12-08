using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Data;

public class KursplassenDbContext : DbContext
{
    public KursplassenDbContext(DbContextOptions<KursplassenDbContext> options)
        : base(options)
    {
    }
}