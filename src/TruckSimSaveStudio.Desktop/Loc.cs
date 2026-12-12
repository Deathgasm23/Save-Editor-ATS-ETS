using System.Resources;
using System.Windows.Markup;

namespace TruckSimSaveStudio.Desktop;

public static class Loc
{
    private static readonly ResourceManager Resources = new("TruckSimSaveStudio.Desktop.Strings", typeof(Loc).Assembly);

    public static string Get(string key, params object[] args) =>
        string.Format(Resources.GetString(key) ?? key, args);
}

/// <summary>XAML: Text="{d:T Money}".</summary>
public sealed class T(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(key);
}
