using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

// One convoy pack at a time: made from the loaded save or opened from a file. The file is the library.
public sealed partial class MainViewModel
{
    [ObservableProperty] private ConvoyPack? _pack;
    [ObservableProperty] private string _packName = "";

    public bool HasPack => Pack is not null;

    public string PackSummary => Pack is null ? Loc.Get("ConvoyEmpty") : string.Join(Environment.NewLine,
        Pack.Name,
        Pack.Game == "ats" ? Core.Profiles.Games[1] : Core.Profiles.Games[0],
        Pack.Route is { } route ? Loc.Get("GpsSummary", route.Points.Count, route.Avoid.Count) : Loc.Get("ConvoyNoRoute"),
        Pack.Position is { } position ? $"{Loc.Get("ConvoyStart")}: {Describe(position)}" : Loc.Get("ConvoyNoStart"));

    partial void OnPackChanged(ConvoyPack? value)
    {
        OnPropertyChanged(nameof(HasPack));
        OnPropertyChanged(nameof(PackSummary));
    }

    private void Open(ConvoyPack pack)
    {
        Pack = pack;
        Status = Loc.Get("ConvoyReady", pack.Name);
    }

    [RelayCommand]
    private void CreatePack() => Guard(() =>
    {
        if (_save is null)
            return;
        var name = string.IsNullOrWhiteSpace(PackName) ? Loc.Get("Convoy") : PackName.Trim();
        Open(ConvoyPacks.From(_save.Document, name[..Math.Min(name.Length, 80)], GameId));
    });

    [RelayCommand]
    private void OpenPack() => Guard(() =>
    {
        var dialog = new OpenFileDialog { Filter = "Convoy pack (*.json)|*.json" };
        if (dialog.ShowDialog() != true)
            return;
        if (new FileInfo(dialog.FileName).Length > 1024 * 1024)
            throw new InvalidDataException("The pack file is too large.");
        Open(ConvoyPacks.Parse(File.ReadAllText(dialog.FileName)));
    });

    [RelayCommand]
    private void PastePack() => Guard(() => Open(ConvoyPacks.Parse(Clipboard.GetText())));

    [RelayCommand]
    private void ExportPack() => Guard(() =>
    {
        if (Pack is not { } pack)
            return;
        var name = string.Concat(pack.Name.Split(Path.GetInvalidFileNameChars()));
        var dialog = new SaveFileDialog { Filter = "Convoy pack (*.json)|*.json", FileName = name + ".json" };
        if (dialog.ShowDialog() == true)
            File.WriteAllText(dialog.FileName, ConvoyPacks.ToJson(pack));
    });

    [RelayCommand]
    private void CopyPack() => Guard(() =>
    {
        if (Pack is not { } pack)
            return;
        Clipboard.SetText(ConvoyPacks.ToJson(pack));
        Status = Loc.Get("ConvoyCopied");
    });

    [RelayCommand]
    private void ApplyPack() => Guard(() =>
    {
        if (!CanEdit || Pack is not { } pack)
            return;
        if (pack.Game != GameId)
        {
            Status = Loc.Get("ConvoyWrongGame");
            return;
        }
        ConvoyPacks.Apply(_save!.Document, pack);
        _changes.Add($"{Loc.Get("Convoy")}: {pack.Name}");
        RefreshGps();
        RefreshPosition();
        Changed();
        Status = Loc.Get("ConvoyApplied", pack.Name);
    });
}
