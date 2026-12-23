namespace TruckSimSaveStudio.Desktop;

public sealed partial class MainViewModel
{
    private static Meter Level(string key, int level) => new(Loc.Get(key), level / 6.0, $"{level}/6");

    private static Meter Share(string key, double ratio) => new(Loc.Get(key), ratio, $"{ratio:P0}");

    private static string[] Tags(params (bool Show, string Key)[] tags) => [.. tags.Where(t => t.Show).Select(t => Loc.Get(t.Key))];

    private static Card DriverCard(DriverRow d) => new(
        $"{Loc.Get("Driver")} {d.Driver}",
        d.Garage.Length == 0 ? Loc.Get("WithoutGarage") : $"{Loc.Get("Garage")}: {d.Garage} · XP {d.Experience:N0}",
        Tags((!d.Truck, "WithoutTruck"), (d.Maxed, "Maxed")),
        [
            Level("Adr", d.Adr), Level("LongDistance", d.LongDistance), Level("HighValue", d.HighValue),
            Level("Fragile", d.Fragile), Level("Urgent", d.Urgent), Level("Eco", d.Eco),
        ], d.Icon);

    private static Card VehicleCard(VehicleRow v, bool fuel) => new(
        $"{v.Manufacturer} {v.Model}".Trim(),
        string.Join(" · ", new[] { v.Plate, v.Garage, v.Driver }.Where(s => s.Length > 0)),
        Tags((v.Current, "Current"), (v.Damage > 0 || v.Wear > 0, "DamagedTag")),
        [
            // Condition counts down, so a full bar is always the good state.
            Share("Condition", 1 - v.Damage),
            .. fuel ? [Share("Fuel", v.Fuel)] : Array.Empty<Meter>(),
        ]);

    private static Card GarageCard(GarageRow g) => new(
        g.City,
        g.Owned ? Loc.Get("GarageUse", g.Trucks, g.Drivers, g.Trailers) : Loc.Get("GarageNotOwned"),
        Tags((g.Headquarters, "Headquarters"), (g.Maxed, "FullyUpgraded")),
        g.Owned && g.Slots > 0 ? [new(Loc.Get("Capacity"), (double)g.Trucks / g.Slots, $"{g.Trucks}/{g.Slots}")] : []);
}
