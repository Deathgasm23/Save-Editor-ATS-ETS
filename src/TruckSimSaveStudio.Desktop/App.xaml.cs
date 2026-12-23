using System.Windows;
using System.Windows.Threading;

namespace TruckSimSaveStudio.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Settings.Current.ApplyLanguage();
        ApplyTheme(Settings.Current.Light);
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((window, _) => TitleBar.Paint((Window)window)));
        base.OnStartup(e);
    }

    /// <summary>Switches theme without a restart: the brushes are replaced and DynamicResource picks them up.</summary>
    public static void ApplyTheme(bool light)
    {
#pragma warning disable WPF0001 // the Fluent theme API is marked experimental
        Current.ThemeMode = light ? ThemeMode.Light : ThemeMode.Dark;
#pragma warning restore WPF0001
        var colors = new ResourceDictionary { Source = new Uri($"Themes/{(light ? "Light" : "Dark")}.xaml", UriKind.Relative) };
        foreach (var key in colors.Keys)
            Current.Resources[key] = colors[key];
        foreach (Window window in Current.Windows)
            TitleBar.Paint(window);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        MainViewModel.StopScanner();
        base.OnExit(e);
    }

    private void OnError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(Loc.Get("Error", e.Exception.Message), Loc.Get("Title"), MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
