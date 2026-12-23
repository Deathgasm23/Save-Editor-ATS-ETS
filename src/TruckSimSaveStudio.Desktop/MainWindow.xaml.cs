using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace TruckSimSaveStudio.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var model = new MainViewModel();
        DataContext = model;

        var entries = new ListCollectionView(model.Navigation);
        entries.GroupDescriptions!.Add(new PropertyGroupDescription(nameof(NavItem.Group)));
        Nav.ItemsSource = entries;

        ThemeBox.SelectedIndex = Settings.Current.Light ? 1 : 0;
        ThemeBox.SelectionChanged += ChangeTheme;
        LanguageBox.SelectedIndex = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ro" ? 1 : 0;
        LanguageBox.SelectionChanged += ChangeLanguage;
        Closing += ConfirmClose;
        // At start and then every half hour, so a release published while the window is open is noticed too.
        var updates = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) };
        updates.Tick += async (_, _) => await model.CheckForUpdate(asked: false);
        Loaded += async (_, _) =>
        {
            updates.Start();
            await model.CheckForUpdate(asked: false);
        };
        Closed += (_, _) => updates.Stop();
        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Page))
                FadeIn();
        };
    }

    // Through the list in Settings, so both stay in step and the choice is saved.
    private void ToggleTheme(object sender, RoutedEventArgs e) => ThemeBox.SelectedIndex = 1 - ThemeBox.SelectedIndex;

    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void ToggleMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    // Off when Windows is set to show no animations.
    private void FadeIn()
    {
        if (SystemParameters.ClientAreaAnimation)
            PageArea.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
    }

    private void ChangeTheme(object sender, SelectionChangedEventArgs e)
    {
        Settings.Current.Light = ThemeBox.SelectedIndex == 1;
        App.ApplyTheme(Settings.Current.Light);
        Settings.Current.Save();
    }

    // Texts are read once, so a language change opens the window again.
    private void ChangeLanguage(object sender, SelectionChangedEventArgs e)
    {
        var model = (MainViewModel)DataContext;
        if (model.IsDirty || model.IsBusy || model.IsScanning)
        {
            LanguageBox.SelectionChanged -= ChangeLanguage;
            LanguageBox.SelectedIndex = 1 - LanguageBox.SelectedIndex;
            LanguageBox.SelectionChanged += ChangeLanguage;
            return;
        }
        Settings.Current.Language = (string)((ComboBoxItem)LanguageBox.SelectedItem).Tag;
        Settings.Current.ApplyLanguage();
        Settings.Current.Save();
        var window = new MainWindow();
        ((MainViewModel)window.DataContext).Page = model.Page;
        Application.Current.MainWindow = window;
        window.Show();
        Close();
    }

    private void ConfirmClose(object? sender, CancelEventArgs e)
    {
        if (((MainViewModel)DataContext).IsDirty)
            e.Cancel = !Dialog.Ask(Loc.Get("Title"), Loc.Get("ConfirmClose"), Loc.Get("CloseAnyway"));
    }

    private void MapZoomIn_Click(object sender, RoutedEventArgs e) => ZoomMap(1.3, null);

    private void MapZoomOut_Click(object sender, RoutedEventArgs e) => ZoomMap(1 / 1.3, null);

    private void MapView_Wheel(object sender, MouseWheelEventArgs e)
    {
        ZoomMap(e.Delta > 0 ? 1.2 : 1 / 1.2, e.GetPosition(MapView));
        e.Handled = true; // over the map the wheel zooms, it does not scroll the page
    }

    /// <summary>Zooms keeping the point under the mouse, or the middle of the view, where it is.</summary>
    private void ZoomMap(double factor, Point? at)
    {
        if (DataContext is not MainViewModel model)
            return;
        var point = at ?? new Point(MapView.ViewportWidth / 2, MapView.ViewportHeight / 2);
        var old = model.MapZoom;
        model.MapZoom = Math.Clamp(old * factor, 1, 6);
        var (x, y) = ((MapView.HorizontalOffset + point.X) / old, (MapView.VerticalOffset + point.Y) / old);
        MapView.UpdateLayout();
        MapView.ScrollToHorizontalOffset(x * model.MapZoom - point.X);
        MapView.ScrollToVerticalOffset(y * model.MapZoom - point.Y);
    }
}

/// <summary>Shows a page when its number is the selected one.</summary>
public sealed class PageIs : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int page && page.ToString(CultureInfo.InvariantCulture) == (string?)parameter
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>The opposite of BooleanToVisibilityConverter.</summary>
public sealed class HiddenWhenTrue : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible only for a text that is not empty.</summary>
public sealed class HasText : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string { Length: > 0 } ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible only while there is nothing to show.</summary>
public sealed class HiddenWhenPresent : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
