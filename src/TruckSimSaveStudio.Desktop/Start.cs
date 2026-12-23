using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

public sealed record ProfileCard(string Game, Profile Profile, int Saves, DateTime? LastSaved)
{
    public string Name => Profile.Name;
    public string Folder => System.IO.Path.GetFileName(Profile.Path); // to find it in Documents
    public bool Cloud => Profile.IsSteamCloud;
    public string Details => LastSaved is { } when ? Loc.Get("ProfileDetails", Saves, when.ToString("g", CultureInfo.CurrentUICulture)) : Loc.Get("ProfileEmpty");
    public override string ToString() => $"{Name}, {Game}, {Folder}"; // what a screen reader says
}

// The first screen: pick a profile with one click.
public sealed partial class MainViewModel
{
    [ObservableProperty] private IReadOnlyList<ProfileCard> _profileCards = FindProfiles();

    private static IReadOnlyList<ProfileCard> FindProfiles() =>
    [
        .. (from game in Core.Profiles.Games
            from profile in Core.Profiles.Find(Core.Profiles.DocumentsFolder(game))
            let saves = Core.Profiles.Saves(profile)
            select new ProfileCard(game, profile, saves.Count, saves.Count > 0 ? saves[0].Modified : null))
           .OrderByDescending(c => c.LastSaved),
    ];

    [RelayCommand]
    private void OpenProfile(ProfileCard card)
    {
        if (!CanSelect)
            return;
        SelectedGame = card.Game;
        SelectedProfile = ProfileList.FirstOrDefault(p => p.Path == card.Profile.Path);
        SelectedSave = SaveList.FirstOrDefault(); // the newest one
    }

    [RelayCommand]
    private void GoTo(string page) => Page = int.Parse(page);
}
