using TruckSimSaveStudio.Core;
using TruckSimSaveStudio.SiiParser;

namespace TruckSimSaveStudio.Tests;

public sealed class MarketTests
{
    private static SiiDocument Save() => SiiDocument.Parse("""
        SiiNunit
        {
        economy : e {
         game_time: 1000
         drivers_offer: 1
         drivers_offer[0]: driver.2
        }
        player : p {
         drivers: 1
         drivers[0]: driver.1
         driver_flags: 1
         driver_flags[0]: 0
        }
        garage : garage.berlin {
         drivers: 2
         drivers[0]: driver.1
         drivers[1]: null
        }
        driver_player : driver.1 {
         profit_log: null
        }
        driver_ai : driver.2 {
         adr: 0
         hometown: ""
         current_city: ""
         state: 1
         on_duty_timer: 0
        }
        company : company.volatile.aaa.berlin {
         job_offer: 1
         job_offer[0]: o.1
        }
        company : company.volatile.bbb.paris {
         job_offer: 1
         job_offer[0]: o.2
        }
        job_offer_data : o.1 {
         target: ""
         expiration_time: 0
         urgency: 0
         shortest_distance_km: 0
         cargo: null
         units_count: 0
        }
        job_offer_data : o.2 {
         target: "aaa.berlin"
         expiration_time: 1200
         urgency: 0
         shortest_distance_km: 1050
         cargo: cargo.milk
         units_count: 7
        }
        }
        """.ReplaceLineEndings("\n"));

    [Fact]
    public void HireThenFireLeavesTheListsAsTheyWere()
    {
        var document = Save();
        var before = document.ToString();

        Assert.True(Drivers.Hire(document, "driver.2", "garage.berlin"));
        Assert.Equal(["driver.2"], Drivers.Hired(document).Select(d => d.Id));
        Assert.Equal("0", document.Find("p")!.Get("driver_flags[1]"));
        Assert.Empty(Drivers.Available(document));

        Assert.True(Drivers.Fire(document, "driver.2"));
        Assert.Equal(before, document.ToString());
    }

    [Fact]
    public void ANewJobRewritesTheOfferWithACargoThatExists()
    {
        var document = Save();

        Jobs.Create(document, "company.volatile.aaa.berlin", "company.volatile.bbb.paris", "cargo.milk", 1, 900);

        var job = Assert.Single(Jobs.Offers(document, "company.volatile.aaa.berlin"));
        Assert.Equal(new JobOffer("bbb.paris", "cargo.milk", 900, 1000 + 4320), job);
        Assert.Equal("7", document.Find("o.1")!.Get("units_count"));
        Assert.Throws<InvalidOperationException>(() =>
            Jobs.Create(document, "company.volatile.aaa.berlin", "company.volatile.bbb.paris", "cargo.gold", 0, 900));
    }
}

public sealed class GameIconsTests
{
    [Fact]
    public void OnlyWholePicturesAreReadAndNamesStayInTheFolder()
    {
        Assert.Equal(1, GameIcons.Read([1, 0, 0, 0, 1, 0, 0, 0, 1, 2, 3, 4])!.Value.Width);
        Assert.Null(GameIcons.Read([2, 0, 0, 0, 1, 0, 0, 0, 1, 2, 3, 4]));
        Assert.DoesNotContain('/', GameIcons.Key("/def/../../x\\y.sii"));
    }
}
