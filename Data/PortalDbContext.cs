using Microsoft.EntityFrameworkCore;
using TsukidenFinancePortal.Models;
using TsukidenFinancePortal.Services;
namespace TsukidenFinancePortal.Data;

public class PortalDbContext(DbContextOptions<PortalDbContext> o) : DbContext(o)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<AppResource> Apps => Set<AppResource>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e => {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.Password).HasMaxLength(256).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Role).HasMaxLength(20).IsRequired();
        });
        b.Entity<AppResource>(e =>
        {
            e.HasKey(x => x.AppId); // Add this line

            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.ResourceType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Path).HasMaxLength(450).IsRequired();
            e.Property(x => x.FileExtension).HasMaxLength(10);
            e.Property(x => x.Category).HasMaxLength(100).IsRequired();
            e.Property(x => x.IconPath).HasMaxLength(450);

            e.HasIndex(x => new { x.ResourceType, x.Path }).IsUnique();
            e.HasIndex(x => new { x.ResourceType, x.IsActive, x.DisplayOrder });
        });
    }

    public static async Task SeedAsync(PortalDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (!await db.Users.AnyAsync())
        {
            // Initial admin; change the password immediately after first login.
            db.Users.Add(new User { Username = "admin", FullName = "Administrator", Role = "Administrator", Password = "admin123" });
            db.Users.Add(new User { Username = "kevin", FullName = "Employee", Role = "Employee", Password = "admin123" });
        }
        if (!await db.Apps.AnyAsync())
        {
            db.Apps.AddRange(
                new AppResource { Name = "Tsukiden Website", Description = "Company website", ResourceType = "Link", Path = "https://www.example.com", Category = "Web" },
                new AppResource { Name = "Notepad", Description = "Text editor", ResourceType = "DesktopApp", Path = @"C:\Windows\System32\notepad.exe", Category = "Utilities" });
        }
        await db.SaveChangesAsync();
    }
}
