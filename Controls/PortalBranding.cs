using System.Runtime.InteropServices;

namespace TsukidenFinancePortal.Controls;

public static class PortalBranding
{
    static readonly string AssetsPath = Path.Combine(AppContext.BaseDirectory, "img");

    public static Image Logo { get; } = LoadLogo();
    public static Icon Icon { get; } = LoadIcon();

    static Image LoadLogo()
    {
        using var source = Image.FromFile(Path.Combine(AssetsPath, "Efinance.png"));
        return new Bitmap(source);
    }

    static Icon LoadIcon()
    {
        using var source = Image.FromFile(Path.Combine(AssetsPath, "Efinance.png"));
        using var bitmap = new Bitmap(source);
        var handle = bitmap.GetHicon();
        try
        {
            using var icon = System.Drawing.Icon.FromHandle(handle);
            return (System.Drawing.Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool DestroyIcon(IntPtr handle);
}
