using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

// Saved places of the truck and the one in the loaded save.
public sealed partial class MainViewModel
{
    private static readonly string PositionsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TruckSimSaveStudio", "positions.json");

    [ObservableProperty] private IReadOnlyList<TruckPosition> _savedPositions = LoadLibrary(PositionsFile, Positions.ParseLibrary);
    [ObservableProperty] private TruckPosition? _selectedPosition;
    [ObservableProperty] private string _positionName = "";
    [ObservableProperty] private string _positionSummary = "";

    public bool HasPosition => SelectedPosition is not null;
    public string SelectedPlace => SelectedPosition is null ? "" : Describe(SelectedPosition);

    private static string Describe(TruckPosition position)
    {
        var (x, z) = Positions.Coordinates(position);
        return $"X {x:0}   Z {z:0}";
    }

    partial void OnSelectedPositionChanged(TruckPosition? value)
    {
        OnPropertyChanged(nameof(HasPosition));
        OnPropertyChanged(nameof(SelectedPlace));
    }

    private void RefreshPosition()
    {
        PositionSummary = Loc.Get("ChooseSave");
        if (_save is null)
            return;
        try
        {
            PositionSummary = Positions.Read(_save.Document, "", GameId) is { } here
                ? Describe(here)
                : Loc.Get("PositionNone");
        }
        catch (InvalidDataException e)
        {
            PositionSummary = Loc.Get("Error", e.Message);
        }
    }

    private void KeepPositions(IReadOnlyList<TruckPosition> positions, TruckPosition? selected, string message)
    {
        WriteLibrary(PositionsFile, Positions.ToJson(positions));
        SavedPositions = positions;
        SelectedPosition = selected;
        Status = message;
    }

    private void AddPosition(TruckPosition position) =>
        KeepPositions([.. SavedPositions, position], position, Loc.Get("GpsAdded", position.Name));

    [RelayCommand]
    private void CapturePosition() => Guard(() =>
    {
        if (_save is null)
            return;
        var name = string.IsNullOrWhiteSpace(PositionName)
            ? $"{Loc.Get("PositionDefault")} {SavedPositions.Count + 1}"
            : PositionName.Trim();
        if (Positions.Read(_save.Document, name[..Math.Min(name.Length, 80)], GameId) is not { } here)
        {
            Status = Loc.Get("PositionNone");
            return;
        }
        AddPosition(here);
        PositionName = "";
    });

    [RelayCommand]
    private void ApplyPosition() => Guard(() =>
    {
        if (!CanEdit || SelectedPosition is not { } position)
            return;
        if (position.Game != GameId)
        {
            Status = Loc.Get("PositionWrongGame");
            return;
        }
        Positions.Apply(_save!.Document, position);
        _changes.Add($"{Loc.Get("Position")}: {position.Name}");
        RefreshPosition();
        Changed();
        Status = Loc.Get("PositionApplied", position.Name);
    });

    [RelayCommand]
    private void DeletePosition() => Guard(() =>
    {
        if (SelectedPosition is { } position && Confirm("ConfirmDeletePosition", position.Name))
            KeepPositions([.. SavedPositions.Where(p => !ReferenceEquals(p, position))], null,
                Loc.Get("GpsDeleted", position.Name));
    });

    [RelayCommand]
    private void PastePosition() => Guard(() => AddPosition(Positions.Parse(Clipboard.GetText())));

    [RelayCommand]
    private void CopyPosition() => Guard(() =>
    {
        if (SelectedPosition is not { } position)
            return;
        Clipboard.SetText(Positions.ToJson(position));
        Status = Loc.Get("PositionCopied");
    });
}
