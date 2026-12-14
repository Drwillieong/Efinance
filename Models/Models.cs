namespace TsukidenFinancePortal.Models;

public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    /// <summary>Stores the user's password in plaintext.</summary>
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

/// <summary>Built in employee views. These are supplied by the portal and are not admin managed.</summary>
public class ResourceViewPreset
{
    public string Mode { get; set; } = "Card";
    public int Columns { get; set; } = 5;
    public string Density { get; set; } = "Comfortable"; // Compact | Comfortable | Spacious
    public int TileSize { get; set; } = 150;
    public int Spacing { get; set; } = 12;
    public bool ShowDescription { get; set; } = true;
    public bool ShowImage { get; set; } = true;
    public bool ShowCategory { get; set; } = true;
    public string SortBy { get; set; } = "DisplayOrder"; // DisplayOrder | Name | Newest

    public static ResourceViewPreset Cards => new() { Mode = "Card", Columns = 4, TileSize = 200, Spacing = 12, ShowDescription = true };
    public static ResourceViewPreset Table => new() { Mode = "Table", Columns = 1, TileSize = 150, Spacing = 8, ShowDescription = true };
}
