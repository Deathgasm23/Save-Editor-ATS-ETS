using CommunityToolkit.Mvvm.ComponentModel;

namespace TruckSimSaveStudio.Desktop;

// The short notice over the page; the status bar keeps the same text afterwards.
public sealed partial class MainViewModel
{
    [ObservableProperty] private string _toast = "";
    private int _toastNumber;

    partial void OnStatusChanged(string value)
    {
        if (value != Loc.Get("Loading") && value != Loc.Get("ChooseSave"))
            _ = ShowToast(value);
    }

    private async Task ShowToast(string text)
    {
        var number = ++_toastNumber;
        Toast = text;
        await Task.Delay(5000);
        if (number == _toastNumber) // a newer notice keeps its own time
            Toast = "";
    }
}
