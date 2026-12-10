using Fillip_kursplassen.Entities;
using Microsoft.EntityFrameworkCore;

namespace Fillip_kursplassen.Data;

public class KursplassenDbContext : DbContext
{
    public KursplassenDbContext(DbContextOptions<KursplassenDbContext> options)
        : base(options)
    {
    }
    
    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Registration> Registrations => Set<Registration>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(u => u.Id);

            e.Property(u => u.Id).HasColumnName("id").HasColumnType("char(36)");
            e.Property(u => u.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
            e.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(u => u.DisplayName).HasColumnName("display_name").HasMaxLength(120).IsRequired();
            e.Property(u => u.Role).HasColumnName("role").HasConversion<string>().HasColumnType("enum('Participant','Instructor')");
            e.Property(u => u.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)");

            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Course>(e =>
        {
            e.ToTable("courses");
            e.HasKey(c => c.Id);
            
            e.Property(c => c.Id).HasColumnName("id").HasColumnType("char(36)");
            e.Property(c => c.OwnerUserId).HasColumnName("owner_user_id").HasColumnType("char(36)");
            e.Property(c => c.Title).HasColumnName("title").HasMaxLength(180).IsRequired();
            e.Property(c => c.Description).HasColumnName("description").HasColumnType("text").IsRequired();
            e.Property(c => c.StartsAtUtc).HasColumnName("starts_at_utc").HasColumnType("datetime(6)");
            e.Property(c => c.EndsAtUtc).HasColumnName("ends_at_utc").HasColumnType("datetime(6)");
            e.Property(c => c.Location).HasColumnName("location").HasMaxLength(180).IsRequired();
            e.Property(c => c.CreatedAtUtc).HasColumnName("created_at_utc").HasColumnType("datetime(6)");
            e.Property(c => c.Capacity).HasColumnName("capacity").HasColumnType("int unsigned").IsRequired();
            e.Property(c => c.Status).HasColumnName("status").HasConversion<string>().HasColumnType("enum('Draft','Published','Cancelled')");
            e.Property(c => c.UpdatedAtUtc).HasColumnName("updated_at_utc").HasColumnType("datetime(6)");
            
            e.HasOne(c => c.Owner).WithMany(u => u.OwnedCourses).HasForeignKey(c => c.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Registration>(e =>
            {
                e.ToTable("registrations");
                e.HasKey(r => r.Id);
                
                e.Property(r => r.Id).HasColumnName("id").HasColumnType("char(36)");
                e.Property(r => r.CourseId).HasColumnName("course_id").HasColumnType("char(36)");
                e.Property(r => r.ParticipantUserId).HasColumnName("participant_user_id").HasColumnType("char(36)");
                e.Property(r => r.RegisteredAtUtc).HasColumnName("registered_at_utc").HasColumnType("datetime(6)");
                e.Property(r => r.CancelledAtUtc).HasColumnName("cancelled_at_utc").HasColumnType("datetime(6)");
                e.Property(r => r.ActiveParticipantUserId).HasColumnName("active_participant_user_id").HasColumnType("char(36)");
                
                e.HasIndex(r => new { r.CourseId, r.ActiveParticipantUserId }).IsUnique();
                e.HasOne(r => r.Course)
                    .WithMany(c => c.Registrations)
                    .HasForeignKey(r => r.CourseId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(r => r.Participant)
                    .WithMany(u => u.Registrations)
                    .HasForeignKey(r => r.ParticipantUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                
            });
    }
}