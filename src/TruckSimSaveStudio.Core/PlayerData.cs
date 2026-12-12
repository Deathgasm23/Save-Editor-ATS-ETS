using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Core;

/// <summary>The player values of a game.sii that the editor can change.</summary>
public sealed record PlayerData(
    long Money, uint Experience, int Adr, int LongDistance, int HighValue, int Fragile, int Urgent, int Eco)
{
    public const long MaxMoney = 100_000_000_000;
    public const uint MaxExperience = 1_000_000_000;
    public const int MaxSkill = 6;
    public const int MaxAdr = 63; // one bit per ADR class

    public static PlayerData Read(SiiDocument document)
    {
        var bank = Unit(document, "bank");
        var economy = Unit(document, "economy");
        return new PlayerData(
            long.Parse(Field(bank, "money_account")),
            uint.Parse(Field(economy, "experience_points")),
            int.Parse(Field(economy, "adr")),
            int.Parse(Field(economy, "long_dist")),
            int.Parse(Field(economy, "heavy")),
            int.Parse(Field(economy, "fragile")),
            int.Parse(Field(economy, "urgent")),
            int.Parse(Field(economy, "mechanical")));
    }

    public void WriteTo(SiiDocument document)
    {
        // Negative money is a valid game state (debt), so only the size is limited.
        Check(Money, -MaxMoney, MaxMoney, nameof(Money));
        Check(Experience, 0, MaxExperience, nameof(Experience));
        Check(Adr, 0, MaxAdr, nameof(Adr));
        foreach (var skill in new[] { LongDistance, HighValue, Fragile, Urgent, Eco })
            Check(skill, 0, MaxSkill, "Skill");

        Unit(document, "bank").Set("money_account", Money.ToString());
        var economy = Unit(document, "economy");
        economy.Set("experience_points", Experience.ToString());
        economy.Set("adr", Adr.ToString());
        economy.Set("long_dist", LongDistance.ToString());
        economy.Set("heavy", HighValue.ToString());
        economy.Set("fragile", Fragile.ToString());
        economy.Set("urgent", Urgent.ToString());
        economy.Set("mechanical", Eco.ToString());
    }

    private static void Check(long value, long min, long max, string name)
    {
        if (value < min || value > max)
            throw new ArgumentOutOfRangeException(name, value, $"{name}: {min} .. {max}");
    }

    private static SiiUnit Unit(SiiDocument document, string type) =>
        document.Units.SingleOrDefault(u => u.Type == type)
        ?? throw new InvalidDataException($"The save has no '{type}' unit.");

    private static string Field(SiiUnit unit, string key) =>
        unit.Get(key) ?? throw new InvalidDataException($"'{unit.Type}' has no field '{key}'.");
}
