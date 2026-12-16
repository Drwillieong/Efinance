using System.Diagnostics;
using System.ComponentModel;
using System.Data;
using System.Runtime.InteropServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TsukidenFinancePortal.Data;
using TsukidenFinancePortal.Models;
using Sap.Data.Hana;
namespace TsukidenFinancePortal.Services;

public class Session { public User? Current { get; set; } public bool IsAdmin => Current?.Role == "Administrator"; }

/// <summary>Runs parameterized queries against SAP HANA independently of the portal's SQL Server store.</summary>
public sealed class HanaQueryService(IConfiguration configuration)
{
    public async Task<DataTable> QueryAsync(string sql, params object?[] parameters)
    {
        var connectionString = configuration.GetConnectionString("Hana");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Hana is missing from appsettings.json.");

        await using var connection = new HanaConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new HanaCommand(sql, connection);
        foreach (var value in parameters)
            command.Parameters.Add(new HanaParameter { Value = value ?? DBNull.Value });

        await using var reader = await command.ExecuteReaderAsync();
        var result = new DataTable();
        result.Load(reader);
        return result;
    }
}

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
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hWnd);

    public static readonly string[] Types = ["Link", "DesktopApp", "File", "Folder"];

    public async Task<List<AppResource>> GetAsync(string? type, string? search = null, bool activeOnly = true)
    {
        await using var db = await f.CreateDbContextAsync();
        var q = db.Apps.AsNoTracking().AsQueryable();
        if (activeOnly) q = q.Where(a => a.IsActive);
        if (type != null) q = q.Where(a => a.ResourceType == type);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(a => a.Name.Contains(search) || a.Description!.Contains(search) || a.Category.Contains(search));
        return await q.OrderBy(a => a.DisplayOrder).ThenBy(a => a.Name).ToListAsync();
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
    IEnumerable<string> ApprovedRoots() => opt.AllowedExecutableRoots.Where(r => !string.IsNullOrWhiteSpace(r));

    bool IsUnderAllowedRoot(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            return ApprovedRoots().Any(root =>
            {
                try
                {
                    var fullRoot = Path.GetFullPath(root);
                    var rootPrefix = Path.EndsInDirectorySeparator(fullRoot)
                        ? fullRoot
                        : fullRoot + Path.DirectorySeparatorChar;
                    return fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase);
                }
                catch (ArgumentException)
                {
                    // Ignore a malformed configured root; other valid roots still apply.
                    return false;
                }
                catch (NotSupportedException)
                {
                    return false;
                }
            });
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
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
                    // File.Exists can block on an unavailable UNC share, so do the I/O
                    // on a worker and stop waiting after two seconds.
                    var existsCheck = Task.Run(() => File.Exists(r.Path));
                    if (!existsCheck.Wait(TimeSpan.FromSeconds(2)))
                        return "The network location is taking too long to respond. Check your network connection and try again.";
                    if (!existsCheck.GetAwaiter().GetResult())
                        return "The application could not be found or accessed. Check that the network location is available and that you have permission to open it.";

                    var startInfo = new ProcessStartInfo
                    {
                        FileName = r.Path,
                        WorkingDirectory = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(r.Path))!,
                        UseShellExecute = false
                    };
                    // This affects only this child process and any children it starts.
                    // Direct process creation above avoids the ShellExecute zone prompt.
                    startInfo.Environment["SEE_MASK_NOZONECHECKS"] = "1";
                    using (var process = Process.Start(startInfo))
                    {
                        if (process is null)
                            return "Windows could not start the application.";

                        // Process.Start returns before the application has created its window.
                        // Keep the portal's loading overlay active until that window is visible.
                        while (true)
                        {
                            process.Refresh();
                            var window = process.MainWindowHandle;
                            if (window != IntPtr.Zero && IsWindowVisible(window)) break;
                            if (process.HasExited)
                                return "The application closed before its window appeared.";
                            Thread.Sleep(50);
                        }
                    }
                    break;
                case "File":
                    if (!File.Exists(r.Path)) return "The file could not be found or accessed. Check that the location is available and that you have permission to open it.";
                    Process.Start(new ProcessStartInfo(r.Path) { UseShellExecute = true }); break; // default installed app
                case "Folder":
                    if (!Directory.Exists(r.Path)) return "The folder could not be found or accessed. Check that the location is available and that you have permission to open it.";
                    Process.Start(new ProcessStartInfo(r.Path) { UseShellExecute = true }); break;
            }
            return null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is Win32Exception || ex is IOException)
        {
            var code = ex switch
            {
                Win32Exception win32 => win32.NativeErrorCode,
                _ => ex.HResult & 0xFFFF
            };
            return code switch
            {
                5 => "Access was denied. Check that you have permission to open this resource.",
                2 or 3 => "The file or path could not be found. Check that the location is available.",
                53 or 64 or 67 or 121 or 1231 => "The network location is unavailable. Check your network connection and try again.",
                _ when ex is UnauthorizedAccessException => "Access was denied. Check that you have permission to open this resource.",
                _ => "Windows could not open this resource. Check that it exists and that you have permission to access it."
            };
        }
        catch (Exception)
        {
            return "Windows could not open this resource. Check that it exists and that you have permission to access it.";
        }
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

}
