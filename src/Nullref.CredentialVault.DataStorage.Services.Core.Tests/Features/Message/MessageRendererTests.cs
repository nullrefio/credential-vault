using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Message;

public class MessageRendererTests
{
    [Fact]
    public void Render_FillsPlaceholders_AndBlanksUnknownOnes()
    {
        var text = MessageRenderer.Render("Hi {{name}}, {{ missing }} done.", new Dictionary<string, string> { ["name"] = "Dana" });

        Assert.Equal("Hi Dana,  done.", text);
    }

    [Fact]
    public void ForSms_AddsSenderAndStopLine_OnlyOnce()
    {
        var once = MessageRenderer.ForSms("your RN license expires soon.", "Credential Vault");
        var twice = MessageRenderer.ForSms(once, "Credential Vault");

        Assert.StartsWith("Credential Vault: ", once);
        Assert.EndsWith(MessageRenderer.SmsFooter, once);
        Assert.Equal(once, twice);
    }

    [Theory]
    [InlineData(12, 0, 12, 0)]   // 08:00 New York = 12:00 UTC: before 09:00, waits until 09:00 local (13:00 UTC)
    public void NextAllowed_BeforeWindow_WaitsForNineLocal(int hour, int minute, int _, int __)
    {
        var zone = DateTimeZoneProviders.Tzdb["America/New_York"];
        var now = new DateTime(2026, 6, 15, hour, minute, 0, DateTimeKind.Utc);

        var next = MessageRenderer.NextAllowed(now, zone, 9, 19);

        Assert.Equal(new DateTime(2026, 6, 15, 13, 0, 0, DateTimeKind.Utc), next);
    }

    [Fact]
    public void NextAllowed_InsideWindow_IsNow()
    {
        var zone = DateTimeZoneProviders.Tzdb["America/New_York"];
        var now = new DateTime(2026, 6, 15, 18, 0, 0, DateTimeKind.Utc); // 14:00 local

        Assert.Equal(now, MessageRenderer.NextAllowed(now, zone, 9, 19));
    }

    [Fact]
    public void NextAllowed_AfterWindow_WaitsUntilNextMorning()
    {
        var zone = DateTimeZoneProviders.Tzdb["America/New_York"];
        var now = new DateTime(2026, 6, 15, 23, 30, 0, DateTimeKind.Utc); // 19:30 local

        Assert.Equal(new DateTime(2026, 6, 16, 13, 0, 0, DateTimeKind.Utc), MessageRenderer.NextAllowed(now, zone, 9, 19));
    }

    [Theory]
    [InlineData("TX", "America/Chicago")]
    [InlineData("ca", "America/Los_Angeles")]
    [InlineData("AZ", "America/Phoenix")]
    [InlineData("ZZ", null)]
    [InlineData(null, null)]
    public void ZoneForState_MapsMainZone(string? state, string? expected)
        => Assert.Equal(expected, MessageRenderer.ZoneForState(state));

    [Fact]
    public void Zone_UnknownName_FallsBackThenUtc()
    {
        Assert.Equal("America/Denver", MessageRenderer.Zone("Nowhere/Land", "America/Denver").Id);
        Assert.Equal("UTC", MessageRenderer.Zone(null, "also bad").Id);
    }

    [Fact]
    public void EveryDefaultTemplate_UsesOnlyItsOwnPlaceholders()
    {
        foreach (var template in MessageTemplateDefaults.All)
        {
            var allowed = MessageTemplateDefaults.Allowed(template.Key)!;
            var used = MessageRenderer.PlaceholdersIn(template.Body).Concat(MessageRenderer.PlaceholdersIn(template.Subject));

            Assert.All(used, p => Assert.Contains(p, allowed, StringComparer.OrdinalIgnoreCase));
        }
    }
}
