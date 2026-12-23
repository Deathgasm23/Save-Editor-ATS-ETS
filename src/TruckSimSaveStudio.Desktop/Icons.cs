using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

// The pictures of the last map scan, read when a list first needs them.
public sealed partial class MainViewModel
{
    private string _iconFolder = "";
    private readonly Dictionary<string, ImageSource?> _icons = [];

    private void UseIcons(string folder)
    {
        _iconFolder = folder;
        _icons.Clear();
    }

    /// <summary>Null when there is no scan or the game has no picture, as for most mods.</summary>
    private ImageSource? Icon(string name)
    {
        if (!HasMap || name.Length == 0)
            return null;
        if (_icons.TryGetValue(name, out var icon))
            return icon;
        return _icons[name] = ReadPicture(Path.Combine(_iconFolder, GameIcons.Key(name)));
    }

    private static ImageSource? ReadPicture(string file)
    {
        try
        {
            if (File.Exists(file) && new FileInfo(file).Length <= 2 * 1024 * 1024 && GameIcons.Read(File.ReadAllBytes(file)) is { } p)
            {
                var picture = BitmapSource.Create(p.Width, p.Height, 96, 96, PixelFormats.Bgra32, null, p.Pixels, p.Width * 4);
                picture.Freeze();
                return picture;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // a list without a picture
        return null;
    }
}
