using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TsukidenFinancePortal.Data;
using TsukidenFinancePortal.Models;
namespace TsukidenFinancePortal.Services;

public class Session { public User? Current { get; set; } public bool IsAdmin => Current?.Role == "Administrator"; }

public class AuthService(IDbContextFactory<PortalDbContext> f, Session session)
{
    public async Task<(bool ok, string message)> LoginAsync(string username, string password)
    {
        await using var db = await f.CreateDbContextAsync();
        var u = await db.Users.FirstOrDefaultAsync(x => x.Username == username);
        if (u == null) return (false, "Invalid username or password.");
        if (u.LockoutUntil > DateTime.UtcNow) return (false, "Too many attempts. Try again in a few minutes.");
        if (!string.Equals(password, u.Password, StringComparison.Ordinal))
        {
            u.FailedAttempts++;
            if (u.FailedAttempts >= 5) { u.LockoutUntil = DateTime.UtcNow.AddMinutes(5); u.FailedAttempts = 0; }
            await db.SaveChangesAsync();
            return (false, "Invalid username or password.");
        }
        if (!u.IsActive) return (false, "This account is deactivated.");
        u.FailedAttempts = 0; u.LockoutUntil = null;
        await db.SaveChangesAsync();
        session.Current = u;
        return (true, "");
    }
    public void Logout() => session.Current = null;

    // ---- admin-only user management ----
    void RequireAdmin() { if (!session.IsAdmin) throw new UnauthorizedAccessException(); }
    public async Task<List<User>> ListUsersAsync(string? q = null)
    {
        RequireAdmin(); await using var db = await f.CreateDbContextAsync();
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(u => u.Username.Contains(q) || u.FullName.Contains(q));
        return await query.OrderBy(u => u.Username).ToListAsync();
    }
    public async Task<string?> SaveUserAsync(int id, string username, string fullName, string role, string? newPassword)
    {
        RequireAdmin();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName)) return "Username and full name are required.";
        if (role is not ("Employee" or "Administrator")) return "Role must be Employee or Administrator.";
        await using var db = await f.CreateDbContextAsync();
        if (await db.Users.AnyAsync(u => u.Username == username && u.UserId != id)) return "Username already exists.";
        User u;
        if (id == 0)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 8) return "Password must be at least 8 characters.";
            u = new User(); db.Users.Add(u);
        }
        else u = await db.Users.FindAsync(id) ?? throw new InvalidOperationException();
        u.Username = username.Trim(); u.FullName = fullName.Trim(); u.Role = role; u.UpdatedAt = DateTime.UtcNow;
        if (!string.IsNullOrEmpty(newPassword)) { if (newPassword.Length < 8) return "Password must be at least 8 characters."; u.Password = newPassword; }
        await db.SaveChangesAsync(); return null;
    }
    public async Task SetActiveAsync(int id, bool active)
    {
        RequireAdmin(); await using var db = await f.CreateDbContextAsync();
        var u = await db.Users.FindAsync(id); if (u == null || u.UserId == session.Current!.UserId) return;
        u.IsActive = active; u.UpdatedAt = DateTime.UtcNow; await db.SaveChangesAsync();
    }
}

public class PortalOptions
{
    public string FileStorageRoot { get; set; } = "";
    public string[] AllowedExtensions { get; set; } = [];
    public string[] AllowedExecutableRoots { get; set; } = [];
    public int MaxUploadMB { get; set; } = 50;
}

public class ResourceService(IDbContextFactory<PortalDbContext> f, Session session, PortalOptions opt)
{
    // Network shares that are always approved for desktop apps. Add more here if needed.
    static readonly string[] CompanyShares = [@"\\192.168.0.66\System"];
    public static readonly string[] Types = ["Link", "DesktopApp", "File", "Folder"];
    public static string TypeFor(string section) => section switch { "Apps" => "Link", "Folders" => "Folder", "Files" => "File", "DesktopApps" => "DesktopApp", _ => "Link" };

    public async Task<List<AppResource>> GetAsync(string? type, string? search = null, bool activeOnly = true, int? favoritesOf = null)
    {
        await using var db = await f.CreateDbContextAsync();
        var q = db.Apps.AsNoTracking().AsQueryable();
        if (activeOnly) q = q.Where(a => a.IsActive);
        if (type != null) q = q.Where(a => a.ResourceType == type);
        if (favoritesOf != null) q = q.Where(a => db.UserFavorites.Any(x => x.UserId == favoritesOf && x.AppId == a.AppId));
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(a => a.Name.Contains(search) || a.Description!.Contains(search) || a.Category.Contains(search));
        return await q.OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name).ToListAsync();
    }
    public async Task<HashSet<int>> FavoriteIdsAsync(int userId)
    { await using var db = await f.CreateDbContextAsync(); return (await db.UserFavorites.Where(x => x.UserId == userId).Select(x => x.AppId).ToListAsync()).ToHashSet(); }
    public async Task ToggleFavoriteAsync(int userId, int appId)
    {
        await using var db = await f.CreateDbContextAsync();
        var fav = await db.UserFavorites.FindAsync(userId, appId);
        if (fav == null) db.UserFavorites.Add(new UserFavorite { UserId = userId, AppId = appId }); else db.UserFavorites.Remove(fav);
        await db.SaveChangesAsync();
    }

    // ---- validation + safe launch ----
    public string? Validate(AppResource r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return "Name is required.";
        if (!Types.Contains(r.ResourceType)) return "Invalid resource type.";
        if (string.IsNullOrWhiteSpace(r.Path)) return "Path is required.";
        switch (r.ResourceType)
        {
            case "Link":
                if (!Uri.TryCreate(r.Path, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps)) return "Links must be http(s) URLs.";
                break;
            case "DesktopApp":
                if (!r.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return "Desktop apps must be .exe files.";
                if (!IsUnderAllowedRoot(r.Path) && !IsUnderManagedRoot(r.Path))
                    return "Executable is outside the approved folders.\n\nApproved:\n" + string.Join("\n", ApprovedRoots());
                break;
            case "File":
                var ext = System.IO.Path.GetExtension(r.Path).ToLowerInvariant();
                if (!opt.AllowedExtensions.Contains(ext)) return $"Extension '{ext}' is not allowed.";
                r.FileExtension = ext.TrimStart('.').ToUpperInvariant();
                break;
        }
        return null;
    }
    IEnumerable<string> ApprovedRoots() => CompanyShares.Concat(opt.AllowedExecutableRoots).Where(r => !string.IsNullOrWhiteSpace(r));

    bool IsUnderAllowedRoot(string path)
    {
        var full = System.IO.Path.GetFullPath(path);
        return ApprovedRoots().Any(root => full.StartsWith(System.IO.Path.GetFullPath(root).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
    }
    bool IsUnderManagedRoot(string path)
    {
        if (string.IsNullOrWhiteSpace(opt.FileStorageRoot)) return false;
        var root = System.IO.Path.GetFullPath(System.IO.Path.Combine(opt.FileStorageRoot, "Applications")) + System.IO.Path.DirectorySeparatorChar;
        return System.IO.Path.GetFullPath(path).StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    public string? Launch(AppResource r)
    {
        try
        {
            if (Validate(r) is { } err && r.ResourceType != "Folder") return err;
            switch (r.ResourceType)
            {
                case "Link": Process.Start(new ProcessStartInfo(r.Path) { UseShellExecute = true }); break;
                case "DesktopApp":
                    if (!File.Exists(r.Path)) return "Executable not found.";
                    Process.Start(new ProcessStartInfo(r.Path) { UseShellExecute = true, WorkingDirectory = System.IO.Path.GetDirectoryName(r.Path)! }); break;
                case "File":
                    if (!File.Exists(r.Path)) return "File not found or not accessible.";
                    Process.Start(new ProcessStartInfo(r.Path) { UseShellExecute = true }); break; // default installed app
                case "Folder":
                    if (!Directory.Exists(r.Path)) return "Folder not found or not accessible.";
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{r.Path}\"") { UseShellExecute = false }); break;
            }
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    // ---- admin CRUD ----
    void RequireAdmin() { if (!session.IsAdmin) throw new UnauthorizedAccessException(); }
    public async Task<string?> SaveAsync(AppResource r)
    {
        RequireAdmin();
        if (Validate(r) is { } err) return err;
        await using var db = await f.CreateDbContextAsync();
        if (await db.Apps.AnyAsync(a => a.ResourceType == r.ResourceType && a.Path == r.Path && a.AppId != r.AppId)) return "This resource already exists.";
        if (r.AppId == 0) db.Apps.Add(r); else db.Apps.Update(r);
        await db.SaveChangesAsync(); return null;
    }
    public async Task DeleteAsync(int id)
    { RequireAdmin(); await using var db = await f.CreateDbContextAsync(); var a = await db.Apps.FindAsync(id); if (a != null) { db.Apps.Remove(a); await db.SaveChangesAsync(); } }

    /// <summary>Copies a document into controlled storage and registers it.</summary>
    public async Task<string?> UploadFileAsync(string sourcePath, string name, string category)
    {
        RequireAdmin();
        var ext = System.IO.Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!opt.AllowedExtensions.Contains(ext)) return $"Extension '{ext}' is not allowed.";
        if (new FileInfo(sourcePath).Length > opt.MaxUploadMB * 1024L * 1024) return $"File exceeds {opt.MaxUploadMB} MB.";
        Directory.CreateDirectory(opt.FileStorageRoot);
        var dest = System.IO.Path.Combine(opt.FileStorageRoot, $"{Guid.NewGuid():N}{ext}");
        File.Copy(sourcePath, dest);
        var err = await SaveAsync(new AppResource { Name = name, ResourceType = "File", Path = dest, Category = category });
        if (err != null) File.Delete(dest);
        return err;
    }

    // ---- layouts ----
    public async Task<Dictionary<string, LayoutSetting>> GetLayoutsAsync()
    { await using var db = await f.CreateDbContextAsync(); return await db.Layouts.AsNoTracking().ToDictionaryAsync(l => l.Section); }
    public async Task SaveLayoutAsync(LayoutSetting l)
    { RequireAdmin(); await using var db = await f.CreateDbContextAsync(); db.Layouts.Update(l); await db.SaveChangesAsync(); }
}