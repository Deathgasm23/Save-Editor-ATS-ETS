using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruckSimSaveStudio.Core;

namespace TruckSimSaveStudio.Desktop;

// Making a job: where from, where to, what. It replaces one offer of the origin company.
public sealed partial class MainViewModel
{
    private IReadOnlyList<Depot> _depots = [];

    [ObservableProperty] private IReadOnlyList<Choice> _jobFromCities = [];
    [ObservableProperty] private IReadOnlyList<Choice> _jobToCities = [];
    [ObservableProperty] private IReadOnlyList<Choice> _jobFromCompanies = [];
    [ObservableProperty] private IReadOnlyList<Choice> _jobToCompanies = [];
    [ObservableProperty] private IReadOnlyList<Choice> _jobCargos = [];
    [ObservableProperty] private Choice? _jobFromCity;
    [ObservableProperty] private Choice? _jobToCity;
    [ObservableProperty] private Choice? _jobFrom;
    [ObservableProperty] private Choice? _jobTo;
    [ObservableProperty] private Choice? _jobCargo;
    [ObservableProperty] private int _jobUrgency;
    [ObservableProperty] private string _jobDistance = "";
    [ObservableProperty] private string _jobDistanceNote = "";
    [ObservableProperty] private IReadOnlyList<string> _jobOffers = [];

    public IReadOnlyList<string> JobUrgencies { get; } = [Loc.Get("UrgencyNormal"), Loc.Get("UrgencyImportant"), Loc.Get("UrgencyUrgent")];

    private void RefreshJobs()
    {
        var (from, to, cargo) = (JobFrom?.Id, JobTo?.Id, JobCargo?.Id);
        _depots = _save is null ? [] : Core.Jobs.Depots(_save.Document);
        JobFromCities = CityChoices(_depots.Where(d => d.Offers > 0));
        JobToCities = CityChoices(_depots);
        JobCargos = _save is null ? [] : Sorted(Core.Jobs.Cargos(_save.Document).Select(id => new Choice(id, Title(id[(id.IndexOf('.') + 1)..]))));
        JobCargo = JobCargos.FirstOrDefault(c => c.Id == cargo);
        JobFromCity = JobFromCities.FirstOrDefault(c => c.Id == City(from));
        JobToCity = JobToCities.FirstOrDefault(c => c.Id == City(to));
        JobFrom = JobFromCompanies.FirstOrDefault(c => c.Id == from);
        JobTo = JobToCompanies.FirstOrDefault(c => c.Id == to);
        ShowOffers();
    }

    private static string City(string? depot) => depot?[(depot.LastIndexOf('.') + 1)..] ?? "";

    private static IReadOnlyList<Choice> Sorted(IEnumerable<Choice> choices) =>
        [.. choices.OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)];

    private IReadOnlyList<Choice> CityChoices(IEnumerable<Depot> depots) =>
        Sorted(depots.Select(d => d.City).Distinct().Select(id => new Choice(id, CityName(id))));

    private IReadOnlyList<Choice> Companies(string? city, bool offering) =>
        Sorted(_depots.Where(d => d.City == city && (!offering || d.Offers > 0)).Select(d => new Choice(d.Id, Title(d.Company))));

    partial void OnJobFromCityChanged(Choice? value)
    {
        JobFromCompanies = Companies(value?.Id, offering: true);
        JobFrom = JobFromCompanies.FirstOrDefault();
    }

    partial void OnJobToCityChanged(Choice? value)
    {
        JobToCompanies = Companies(value?.Id, offering: false);
        JobTo = JobToCompanies.FirstOrDefault();
    }

    partial void OnJobFromChanged(Choice? value)
    {
        ShowOffers();
        SuggestDistance();
    }

    partial void OnJobToChanged(Choice? value) => SuggestDistance();

    private void ShowOffers() => JobOffers = _save is null || JobFrom is not { } from ? [] :
    [
        .. Core.Jobs.Offers(_save.Document, from.Id).Select(o =>
            $"{Title(o.Cargo[(o.Cargo.IndexOf('.') + 1)..])} → {CityName(City(o.Target))} ({Title(o.Target.Split('.')[0])}), {o.Distance:N0} km"),
    ];

    private void SuggestDistance()
    {
        (JobDistance, JobDistanceNote) = ("", "");
        if (_save is null || JobFrom is not { } from || JobTo is not { } to)
            return;
        if (Core.Jobs.KnownDistance(_save.Document, from.Id, to.Id) is { } known)
            (JobDistance, JobDistanceNote) = (known.ToString(CultureInfo.InvariantCulture), Loc.Get("DistanceKnown"));
        else if (HasMap && _map!.Points.TryGetValue(City(from.Id), out var a) && _map.Points.TryGetValue(City(to.Id), out var b))
        {
            // The game world is scaled down (1:19 in ETS2, 1:20 in ATS); roads are about a fifth longer than the straight line.
            var km = Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2)) * (GameId == "ats" ? 20 : 19) * 1.2 / 1000;
            (JobDistance, JobDistanceNote) = (Math.Max(1, (int)km).ToString(CultureInfo.InvariantCulture), Loc.Get("DistanceEstimated"));
        }
        else
            JobDistanceNote = Loc.Get("DistanceUnknown");
    }

    [RelayCommand]
    private void CreateJob() => Guard(() =>
    {
        if (!CanEdit)
            return;
        if (JobFrom is not { } from || JobTo is not { } to || JobCargo is not { } cargo || JobFromCity is not { } fromCity
            || JobToCity is not { } toCity || !int.TryParse(JobDistance, NumberStyles.None, CultureInfo.InvariantCulture, out var km)
            || km is <= 0 or > 20000)
        {
            Status = Loc.Get("JobChoose");
            return;
        }
        try
        {
            Core.Jobs.Create(_save!.Document, from.Id, to.Id, cargo.Id, JobUrgency, km);
        }
        catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or FormatException)
        {
            Status = Loc.Get("Error", e.Message);
            return;
        }
        var done = Loc.Get("JobDone", cargo.Label, $"{fromCity.Label} ({from.Label})", $"{toCity.Label} ({to.Label})");
        _changes.Add(done);
        FillPages();
        Changed();
        Status = done;
    });
}
