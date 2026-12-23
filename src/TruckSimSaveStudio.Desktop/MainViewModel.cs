using System.Globalization;
using System.IO;
using System.Numerics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SaveEngine;

namespace TruckSimSaveStudio.Desktop;

public sealed record BackupItem(string Folder, string Label)
{
    public override string ToString() => Label;
}

public sealed partial class AdrClass(string label, Action changed) : ObservableObject
{
    public string Label { get; } = label;

    [ObservableProperty] private bool _isOn;

    partial void OnIsOnChanged(bool value) => changed();
}

public sealed partial class Skill(string label, Action changed) : ObservableObject
{
    public string Label { get; } = label;

    [ObservableProperty] private int _level;

    partial void OnLevelChanged(int value) => changed();
}

public sealed partial class MainViewModel : ObservableObject
{
    private static readonly string BackupRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TruckSimSaveStudio", "Backups");

    private SaveFile? _save;
    private PlayerData? _loaded;
    private readonly List<string> _changes = []; // bulk operations not yet saved

    public MainViewModel()
    {
        AdrClasses = [.. new[] { "1", "2", "3", "4", "6", "8" }.Select(c => new AdrClass(c, Changed))];
        Skills = [.. new[] { "LongDistance", "HighValue", "Fragile", "Urgent", "Eco" }
            .Select(k => new Skill(Loc.Get(k), Changed))];
        Pages = CreatePages();
        Status = Loc.Get("ChooseSave");
        LoadProfiles();
        ReopenLastSave();
    }

    public string[] Games => Core.Profiles.Games;
    public int[] Levels { get; } = [0, 1, 2, 3, 4, 5, 6];
    public long[] MoneyPresets { get; } = [100_000, 1_000_000, 10_000_000, 100_000_000];
    public AdrClass[] AdrClasses { get; }
    public Skill[] Skills { get; }
    public ListPage[] Pages { get; }

    [ObservableProperty] private string _selectedGame = Core.Profiles.Games[0];
    [ObservableProperty, NotifyPropertyChangedFor(nameof(LocalProfiles))] private IReadOnlyList<Profile> _profileList = [];
    [ObservableProperty] private Profile? _selectedProfile;
    [ObservableProperty] private IReadOnlyList<SaveSlot> _saveList = [];
    [ObservableProperty] private SaveSlot? _selectedSave;
    [ObservableProperty] private IReadOnlyList<BackupItem> _backupList = [];
    [ObservableProperty][NotifyCanExecuteChangedFor(nameof(RestoreCommand))] private BackupItem? _selectedBackup;
    [ObservableProperty] private string _money = "";
    [ObservableProperty] private string _experience = "";
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private bool _isBusy;

    public bool IsDirty => _loaded is not null && (Current() != _loaded || _changes.Count > 0);
    public bool IsCloud => SelectedProfile?.IsSteamCloud == true;
    public bool CanEdit => _loaded is not null && !IsBusy && !IsCloud;
    // Switching save with pending edits would lose them, so the lists are locked until Save or Discard.
    public bool CanSelect => !IsBusy && !IsDirty;

    partial void OnSelectedGameChanged(string value)
    {
        LoadProfiles();
        MapStatus = "";
    }

    private void ReopenLastSave()
    {
        var last = Settings.Current.LastSave;
        foreach (var game in Games)
        {
            var profile = Core.Profiles.Find(Core.Profiles.DocumentsFolder(game))
                .FirstOrDefault(p => last.StartsWith(p.Path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            if (profile is null)
                continue;
            SelectedGame = game;
            SelectedProfile = ProfileList.FirstOrDefault(p => p.Path == profile.Path);
            SelectedSave = SaveList.FirstOrDefault(s => string.Equals(s.Path, last, StringComparison.OrdinalIgnoreCase));
            return;
        }
    }

    partial void OnSelectedProfileChanged(Profile? value)
    {
        SaveList = value is null ? [] : Core.Profiles.Saves(value);
        OnPropertyChanged(nameof(IsCloud));
        OnPropertyChanged(nameof(WindowTitle));
    }

    partial void OnSelectedSaveChanged(SaveSlot? value) => _ = Load(value);

    partial void OnMoneyChanged(string value) => Changed();

    partial void OnExperienceChanged(string value) => Changed();

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsWorking));
        Changed();
    }

    private void LoadProfiles() => ProfileList = Core.Profiles.Find(Core.Profiles.DocumentsFolder(SelectedGame));

    private async Task Load(SaveSlot? slot)
    {
        _save = null;
        _loaded = null;
        BackupList = [];
        QuickReport = "";
        _changes.Clear();
        GameWarning = "";
        FillPages();
        Changed();
        if (slot is null)
            return;
        await Run("Loaded", async () =>
        {
            var path = Path.Combine(slot.Path, "game.sii");
            var (save, data) = await Task.Run(() =>
            {
                var s = SaveFile.Load(path);
                return (s, PlayerData.Read(s.Document));
            });
            _save = save;
            Settings.Current.LastSave = slot.Path;
            Settings.Current.Save();
            Show(data);
            CheckGameVersion();
            FillPages();
            LoadBackups();
        });
        // Outside Run: a scan takes a minute or more and the save is usable without it.
        if (_save is not null)
            await LoadCachedMap();
    }

    private void Show(PlayerData data)
    {
        _loaded = null; // no dirty state while the fields are being filled
        Money = data.Money.ToString(CultureInfo.InvariantCulture);
        Experience = data.Experience.ToString(CultureInfo.InvariantCulture);
        for (var i = 0; i < AdrClasses.Length; i++)
            AdrClasses[i].IsOn = (data.Adr & (1 << i)) != 0;
        var levels = new[] { data.LongDistance, data.HighValue, data.Fragile, data.Urgent, data.Eco };
        for (var i = 0; i < Skills.Length; i++)
            Skills[i].Level = levels[i];
        _loaded = data;
        Changed();
    }

    /// <summary>The values on screen, or null while a number field is not a number.</summary>
    private PlayerData? Current() =>
        long.TryParse(Money, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var money)
        && uint.TryParse(Experience, NumberStyles.None, CultureInfo.InvariantCulture, out var xp)
            ? new PlayerData(money, xp,
                AdrClasses.Select((c, i) => c.IsOn ? 1 << i : 0).Sum(),
                Skills[0].Level, Skills[1].Level, Skills[2].Level, Skills[3].Level, Skills[4].Level)
            : null;

    private void Changed()
    {
        OnPropertyChanged(nameof(IsDirty));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanSelect));
        OnPropertyChanged(nameof(ChangeCount));
        OnPropertyChanged(nameof(WindowTitle));
        SaveCommand.NotifyCanExecuteChanged();
        RevertCommand.NotifyCanExecuteChanged();
        RestoreCommand.NotifyCanExecuteChanged();
        foreach (var action in Pages?.SelectMany(p => p.Actions) ?? [])
            action.Command.NotifyCanExecuteChanged();
    }

    private async Task Run(string doneKey, Func<Task> work)
    {
        IsBusy = true;
        Status = Loc.Get("Loading");
        try
        {
            await work();
            Status = Loc.Get(doneKey);
        }
        catch (Exception e)
        {
            Status = Loc.Get("Error", e.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void LoadBackups() =>
        BackupList = [.. SaveFile.Backups(BackupRoot, _save!.FilePath)
            .Select(b => new BackupItem(b.Folder, $"{b.Info.Timestamp:g} — {b.Info.ChangeSummary}"))];

    private static bool Confirm(string key, params object[] args) =>
        Dialog.Ask(Loc.Get("Title"), Loc.Get(key, args), Loc.Get("Continue"));

    // What Save is about to write: the typed values with what they replace, then the bulk operations.
    private List<Change> Review(PlayerData now)
    {
        var old = _loaded!;
        List<Change> changes = [];
        void Value(string name, long before, long after)
        {
            if (before != after)
                changes.Add(new(name, $"{before:N0}", $"{after:N0}"));
        }
        Value(Loc.Get("Money"), old.Money, now.Money);
        Value(Loc.Get("Experience"), old.Experience, now.Experience);
        Value(Loc.Get("Adr"), BitOperations.PopCount((uint)old.Adr), BitOperations.PopCount((uint)now.Adr));
        Value(Loc.Get("LongDistance"), old.LongDistance, now.LongDistance);
        Value(Loc.Get("HighValue"), old.HighValue, now.HighValue);
        Value(Loc.Get("Fragile"), old.Fragile, now.Fragile);
        Value(Loc.Get("Urgent"), old.Urgent, now.Urgent);
        Value(Loc.Get("Eco"), old.Eco, now.Eco);
        changes.AddRange(_changes.Select(c => new Change(c)));
        return changes;
    }

    private bool CanSave() => CanEdit && IsDirty;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        if (Current() is not { } data)
        {
            Status = Loc.Get("InvalidNumber");
            return;
        }
        var changes = Review(data);
        var summary = changes.Select(c => c.After.Length == 0 ? c.What : $"{c.What}: {c.Before} → {c.After}").ToList();
        if (!Dialog.Ask(Loc.Get("ReviewTitle"), Loc.Get("ReviewText"), Loc.Get("Save"), changes))
            return;
        var save = _save!;
        await Run("Saved", async () =>
        {
            await Task.Run(() =>
            {
                data.WriteTo(save.Document);
                save.Save(BackupRoot, string.Join("; ", summary));
            });
            _changes.Clear();
            _loaded = data;
            FillPages();
            Changed();
            LoadBackups();
        });
    }

    // Discarding means reading the file again: bulk operations already changed the copy in memory.
    [RelayCommand(CanExecute = nameof(IsDirty))]
    private Task Revert() => Load(SelectedSave);

    private bool CanRestore() => CanEdit && SelectedBackup is not null;

    [RelayCommand(CanExecute = nameof(CanRestore))]
    private async Task Restore()
    {
        var backup = SelectedBackup!;
        if (!Confirm("ConfirmRestore"))
            return;
        var slot = SelectedSave;
        await Run("Restored", () => Task.Run(() => SaveFile.Restore(backup.Folder, BackupRoot)));
        var status = Status;
        await Load(slot);
        Status = status;
    }

    [RelayCommand]
    private void Refresh()
    {
        if (!CanSelect)
            return;
        SelectedProfile = null;
        ProfileCards = FindProfiles();
        LoadProfiles();
    }

    [RelayCommand]
    private void SetMoney(long amount) => Money = amount.ToString(CultureInfo.InvariantCulture);

    [RelayCommand]
    private void MaxSkills()
    {
        foreach (var adr in AdrClasses)
            adr.IsOn = true;
        foreach (var skill in Skills)
            skill.Level = PlayerData.MaxSkill;
    }
}
