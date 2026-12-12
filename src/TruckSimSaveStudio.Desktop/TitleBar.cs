using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TruckSimSaveStudio.Desktop;

/// <summary>
/// Paints the Windows title bar in the colours of the theme. The bar stays the system one, so snapping,
/// maximizing and accessibility keep working; Windows 10 ignores the request.
/// </summary>
internal static class TitleBar
{
    private const int CaptionColor = 35, TextColor = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    public static void Paint(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
            return;
        Set(handle, CaptionColor, "SidebarBackground");
        Set(handle, TextColor, "TextPrimary");
    }

    private static void Set(IntPtr handle, int attribute, string brush)
    {
        if (Application.Current.TryFindResource(brush) is not SolidColorBrush { Color: var c })
            return;
        var value = c.R | c.G << 8 | c.B << 16; // COLORREF is 0x00BBGGRR
        _ = DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));
    }
}
