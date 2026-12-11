using Microsoft.EntityFrameworkCore;
namespace TsukidenFinancePortal.Models;

public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    /// <summary>Stores a salted PBKDF2 hash (not plaintext). See README note.</summary>
    public string Password { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "Employee"; // Employee | Administrator
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int FailedAttempts { get; set; }
    public DateTime? LockoutUntil { get; set; }
}

public class AppResource
{
    public int AppId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string ResourceType { get; set; } = "Link"; // Link | DesktopApp | File | Folder
    public string Path { get; set; } = "";
    public string? FileExtension { get; set; }
    public string Category { get; set; } = "General";
    public string? IconPath { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class UserFavorite { public int UserId { get; set; } public int AppId { get; set; } }

/// <summary>Admin layout per section: Apps | Folders | Files | DesktopApps.</summary>
public class LayoutSetting
{
    public int Id { get; set; }
    public string Section { get; set; } = "Apps";
    public string Mode { get; set; } = "Grid";      // Grid | Card | Table | Spotlight
    public int Columns { get; set; } = 5;
    public string Density { get; set; } = "Comfortable"; // Compact | Comfortable | Spacious
    public int TileSize { get; set; } = 150;
    public int Spacing { get; set; } = 12;
    public bool ShowDescription { get; set; } = true;
    public bool ShowImage { get; set; } = true;
    public bool ShowCategory { get; set; } = true;
    public string SortBy { get; set; } = "DisplayOrder"; // DisplayOrder | Name | Newest
}
