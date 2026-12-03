using ClubTrack.Models;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Data;

public sealed class ClubDatabase(DbContextOptions<ClubDatabase> options) : DbContext(options)
{
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<ClubEvent> Events => Set<ClubEvent>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<Attendance> Attendance => Set<Attendance>();
    public DbSet<Feedback> Feedback => Set<Feedback>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Admin>().ToTable("Admin");
        model.Entity<Student>().ToTable("Student");
        model.Entity<Club>().ToTable("Club");
        model.Entity<ClubEvent>().ToTable("ClubEvent", table => table.UseSqlOutputClause(false));
        model.Entity<Registration>().ToTable("Registration", table => table.UseSqlOutputClause(false));
        model.Entity<Attendance>().ToTable("Attendance", table => table.UseSqlOutputClause(false));
        model.Entity<Feedback>().ToTable("Feedback", table => table.UseSqlOutputClause(false));

        model.Entity<Admin>().HasIndex(x => x.Email).IsUnique();
        model.Entity<Student>().HasIndex(x => x.Email).IsUnique();
        model.Entity<Club>().HasIndex(x => x.ClubName).IsUnique();
        model.Entity<Club>().HasIndex(x => x.Email).IsUnique().HasFilter("Email IS NOT NULL");
        if (Database.IsSqlite())
            model.Entity<Club>().Property(x => x.Email).UseCollation("NOCASE");
        model.Entity<Registration>().HasIndex(x => new { x.ClubEventId, x.StudentId }).IsUnique();

        model.Entity<Student>().HasOne<Admin>().WithMany().HasForeignKey(x => x.AdminId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Club>().HasOne<Admin>().WithMany().HasForeignKey(x => x.AdminId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ClubEvent>().HasOne(x => x.Club).WithMany().HasForeignKey(x => x.ClubId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Registration>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Registration>().HasOne(x => x.Event).WithMany(x => x.Registrations).HasForeignKey(x => x.ClubEventId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Registration>().HasOne(x => x.Attendance).WithOne(x => x.Registration).HasForeignKey<Attendance>(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Registration>().HasOne(x => x.Feedback).WithOne(x => x.Registration).HasForeignKey<Feedback>(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);

        foreach (var property in model.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            // Match the column casing in the existing SQL Server schema.
            if (property.Name.EndsWith("Id", StringComparison.Ordinal))
                property.SetColumnName(property.Name[..^2] + "ID");
        }
    }
}
