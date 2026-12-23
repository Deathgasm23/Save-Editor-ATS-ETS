using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace TruckSimSaveStudio.Desktop;

public partial class BulkList : UserControl
{
    private static readonly IValueConverter Marks = new BoolMark();
    private static readonly IValueConverter IsGood = new GoodMark();

    public BulkList()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => BuildColumns();
    }

    private void BuildColumns()
    {
        Grid.Columns.Clear();
        if (DataContext is not ListPage page)
            return;

        // A template column toggles with one click; DataGridCheckBoxColumn needs two.
        var box = new FrameworkElementFactory(typeof(CheckBox));
        box.SetBinding(CheckBox.IsCheckedProperty,
            new Binding(nameof(Row.IsChecked)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        box.SetValue(MinWidthProperty, 0.0);
        box.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        var text = new Style(typeof(TextBlock));
        text.Setters.Add(new Setter(VerticalAlignmentProperty, VerticalAlignment.Center));
        text.Setters.Add(new Setter(MarginProperty, new Thickness(6, 0, 10, 0)));
        Grid.Columns.Add(new DataGridTemplateColumn
        {
            CellTemplate = new DataTemplate { VisualTree = box },
            SortMemberPath = nameof(Row.IsChecked),
        });

        if (page.HasIcons)
        {
            var picture = new FrameworkElementFactory(typeof(Image));
            picture.SetBinding(Image.SourceProperty, new Binding("Data.Icon"));
            picture.SetValue(HeightProperty, 32.0);
            picture.SetValue(MarginProperty, new Thickness(4, 1, 8, 1));
            Grid.Columns.Add(new DataGridTemplateColumn
            {
                CellTemplate = new DataTemplate { VisualTree = picture },
                CanUserSort = false,
            });
        }

        foreach (var column in page.Columns)
            Grid.Columns.Add(new DataGridTextColumn
            {
                Header = column.Header,
                Binding = new Binding($"Data.{column.Path}") { StringFormat = column.Format, Mode = BindingMode.OneWay, Converter = Marks },
                SortMemberPath = $"Data.{column.Path}",
                ElementStyle = Colored(text, $"Data.{column.Path}"),
            });
    }

    // A value that starts with a tick is good news and is shown in green.
    private static Style Colored(Style basedOn, string path)
    {
        var style = new Style(typeof(TextBlock), basedOn);
        var good = new DataTrigger { Binding = new Binding(path) { Converter = IsGood }, Value = true };
        good.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("Success")));
        style.Triggers.Add(good);
        return style;
    }

    private void CheckHighlighted(object sender, RoutedEventArgs e) => Highlighted(true);

    private void UncheckHighlighted(object sender, RoutedEventArgs e) => Highlighted(false);

    private void Highlighted(bool value) =>
        ((ListPage)DataContext).CheckRows(Grid.SelectedItems.Cast<Row>(), value);
}

/// <summary>Shows yes/no columns as a tick; other values pass through.</summary>
internal sealed class BoolMark : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        value is bool flag ? (flag ? "✓ " + Loc.Get("Yes") : "—") : value;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible when every value is true or, for objects, present.</summary>
public sealed class AllTrue : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        values.All(v => v is bool flag ? flag : v is not null && v != DependencyProperty.UnsetValue)
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class GoodMark : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        value is true || value is string s && s.StartsWith('✓');

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}
