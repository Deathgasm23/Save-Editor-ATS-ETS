using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TruckSimSaveStudio.Desktop;

/// <summary>A bar on a card; Ratio is 0 to 1.</summary>
public sealed record Meter(string Label, double Ratio, string Text);

/// <summary>How one row looks as a card.</summary>
public sealed record Card(string Title, string Subtitle, IReadOnlyList<string> Tags, IReadOnlyList<Meter> Meters,
    System.Windows.Media.ImageSource? Image = null);

public sealed record Detail(string Label, string Value);

// Lists that have a card form also show the details of the card in focus.
public sealed partial class ListPage
{
    public Func<object, Card>? CardOf { get; init; }

    public bool HasIcons { get; init; }
    public bool HasCards => CardOf is not null;
    public bool CardsShown => HasCards && ShowCards;
    public bool TableShown => !CardsShown;

    [ObservableProperty] private bool _showCards; // the table is the default
    [ObservableProperty] private Row? _focused;

    public IReadOnlyList<Detail> Details => Focused is not { } row ? [] :
    [
        .. Columns.Select(c => new Detail(c.Header, row.Data.GetType().GetProperty(c.Path)?.GetValue(row.Data) switch
        {
            bool flag => flag ? "✓" : "—",
            { } value when c.Format is not null => string.Format(CultureInfo.CurrentCulture, c.Format, value),
            var value => value?.ToString() ?? "",
        })),
    ];

    partial void OnShowCardsChanged(bool value)
    {
        OnPropertyChanged(nameof(CardsShown));
        OnPropertyChanged(nameof(TableShown));
    }

    partial void OnFocusedChanged(Row? value) => OnPropertyChanged(nameof(Details));

    [RelayCommand] private void CloseDetails() => Focused = null;
}
