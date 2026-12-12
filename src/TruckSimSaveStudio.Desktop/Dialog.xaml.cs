using System.Windows;

namespace TruckSimSaveStudio.Desktop;

/// <summary>One line of the review shown before saving; After is empty for an operation without a single value.</summary>
public sealed record Change(string What, string Before = "", string After = "");

/// <summary>The application's own question window. Escape and closing answer no.</summary>
public partial class Dialog : Window
{
    private Dialog() => InitializeComponent();

    public static bool Ask(string title, string message, string confirm, IReadOnlyList<Change>? changes = null)
    {
        var owner = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsVisible);
        var dialog = new Dialog { Owner = owner, Title = Loc.Get("Title") };
        dialog.Heading.Text = title;
        dialog.Message.Text = message;
        dialog.Message.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        dialog.Changes.ItemsSource = changes;
        dialog.Yes.Content = confirm;
        dialog.Loaded += (_, _) => dialog.No.Focus(); // Enter must not confirm by accident
        return dialog.ShowDialog() == true;
    }

    private void Accept(object sender, RoutedEventArgs e) => DialogResult = true;
}
