using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TruckSimSaveStudio.Desktop;

public sealed partial class Row(string id, object data, Action checkedChanged) : ObservableObject
{
    public string Id { get; } = id;
    public Card? Card { get; init; }
    public override string ToString() => Card?.Title ?? Id; // what a screen reader says
    public object Data { get; } = data;

    [ObservableProperty] private bool _isChecked;

    partial void OnIsCheckedChanged(bool value) => checkedChanged();
}

public sealed record Column(string Header, string Path, string? Format = null);

public sealed record Filter(string Label, Func<object, bool> Match);

public sealed record PageAction(string Label, IRelayCommand Command);

/// <summary>A filter of its own, shown as a labelled dropdown; all of them must match.</summary>
public sealed partial class Facet : ObservableObject
{
    private readonly Filter _all = new(Loc.Get("All"), _ => true);

    public Facet(string label, params Filter[] options)
    {
        Label = label;
        _options = [_all, .. options];
        _selected = _all;
    }

    public string Label { get; }
    public Action? Changed { get; set; }
    [ObservableProperty] private Filter[] _options;
    [ObservableProperty] private Filter _selected;

    public bool Matches(object data) => Selected?.Match(data) ?? true;

    public void Reset() => Selected = _all;

    /// <summary>For options that come from the data, such as countries.</summary>
    public void SetOptions(IEnumerable<Filter> options)
    {
        var label = Selected?.Label;
        Options = [_all, .. options];
        Selected = Options.FirstOrDefault(f => f.Label == label) ?? _all;
    }

    partial void OnSelectedChanged(Filter value) => Changed?.Invoke();
}

/// <summary>A value an action needs: typed, or picked when there are options.</summary>
public sealed partial class Field(string label, string value = "") : ObservableObject
{
    public string Label { get; } = label;

    [ObservableProperty] private IReadOnlyList<string> _options = [];
    [ObservableProperty] private string _value = value;

    public bool IsChoice { get; init; }
}

/// <summary>One module list: check boxes, search, filters and bulk actions. Checks survive reloads and filtering.</summary>
public sealed partial class ListPage : ObservableObject
{
    private List<Row> _rows = [];
    private bool _bulk;
    private readonly Filter _all = new(Loc.Get("All"), _ => true);

    public ListPage(string title, Column[] columns, Filter[] filters)
    {
        Title = title;
        Columns = columns;
        _filters = [_all, .. filters];
        _filter = _all;
        BaseFilters = filters;
    }

    public string Title { get; }
    public Column[] Columns { get; }
    public Filter[] BaseFilters { get; }
    public List<PageAction> Actions { get; } = [];
    public List<Field> Fields { get; } = [];
    public List<Facet> Facets { get; } = [];

    public void AddFacet(Facet facet)
    {
        facet.Changed = Refresh;
        Facets.Add(facet);
    }

    [RelayCommand]
    private void ResetFilters()
    {
        Search = "";
        Filter = _all;
        foreach (var facet in Facets)
            facet.Reset();
    }

    [ObservableProperty] private Filter[] _filters;
    [ObservableProperty] private Filter _filter;
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private ICollectionView? _view;
    [ObservableProperty] private string _counter = "";
    [ObservableProperty] private bool _hasChecked;
    [ObservableProperty] private bool _isEmpty = true;
    [ObservableProperty] private string _emptyText = Loc.Get("ChooseSave");
    [ObservableProperty] private IReadOnlyList<Stat> _stats = [];

    public List<string> CheckedIds => [.. _rows.Where(r => r.IsChecked).Select(r => r.Id)];

    /// <summary>Filters that depend on the data (a brand, a garage) come after the fixed ones.</summary>
    public void SetExtraFilters(IEnumerable<Filter> extra)
    {
        var selected = Filter?.Label;
        Filters = [_all, .. BaseFilters, .. extra];
        Filter = Filters.FirstOrDefault(f => f.Label == selected) ?? _all;
    }

    public void Show(IEnumerable<(string Id, object Data)> items)
    {
        var keep = CheckedIds.ToHashSet();
        _bulk = true;
        var focused = Focused?.Id;
        _rows = [.. items.Select(i => new Row(i.Id, i.Data, Count) { IsChecked = keep.Contains(i.Id), Card = CardOf?.Invoke(i.Data) })];
        _bulk = false;
        var view = new ListCollectionView(_rows) { Filter = o => Visible((Row)o) };
        View = view;
        Refresh();
        Count();
        Focused = _rows.FirstOrDefault(r => r.Id == focused);
    }

    partial void OnFilterChanged(Filter value) => Refresh();

    partial void OnSearchChanged(string value) => Refresh();

    private void Refresh()
    {
        View?.Refresh();
        IsEmpty = View is null || View.IsEmpty;
    }

    private bool Visible(Row row) =>
        (Filter?.Match(row.Data) ?? true)
        && Facets.All(f => f.Matches(row.Data))
        && (Search.Length == 0 || Columns.Any(c =>
            row.Data.GetType().GetProperty(c.Path)?.GetValue(row.Data)?.ToString()
                ?.Contains(Search, StringComparison.CurrentCultureIgnoreCase) == true));

    private void Count()
    {
        if (_bulk)
            return;
        var checkedRows = _rows.Count(r => r.IsChecked);
        Counter = Loc.Get("Counter", checkedRows, _rows.Count);
        HasChecked = checkedRows > 0;
    }

    private void Check(IEnumerable<Row> rows, Func<Row, bool> value)
    {
        _bulk = true;
        foreach (var row in rows.ToList())
            row.IsChecked = value(row);
        _bulk = false;
        Count();
    }

    [RelayCommand] private void SelectAll() => Check(_rows, _ => true);

    [RelayCommand] private void SelectFiltered() => Check(_rows, Visible);

    [RelayCommand] private void DeselectAll() => Check(_rows, _ => false);

    [RelayCommand] private void Invert() => Check(_rows, r => !r.IsChecked);

    public void CheckRows(IEnumerable<Row> rows, bool value) => Check(rows, _ => value);
}
