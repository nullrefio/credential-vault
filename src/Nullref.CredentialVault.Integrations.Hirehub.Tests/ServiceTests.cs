namespace Nullref.CredentialVault.Integrations.Hirehub.Tests;

/// <remarks>Unverified: not compiled or run (no .NET SDK was available when written). InMemory does not prove Npgsql behaviour.</remarks>
public class ServiceTests
{
    private static DataContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var context = new DataContext(new ContextStartup("test-user"), options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public void Settings_AreOffByDefault_AndNeedASwitchAndAToken()
    {
        Assert.False(new HirehubSettings().IsConfigured);
        Assert.False(new HirehubSettings { Enabled = true }.IsConfigured);
        Assert.False(new HirehubSettings { ApiToken = "hh_x" }.IsConfigured);
        Assert.True(new HirehubSettings { Enabled = true, ApiToken = "hh_x" }.IsConfigured);
        Assert.False(new HirehubSettings { Enabled = true, ApiToken = "hh_x", BaseUrl = "not a url" }.IsConfigured);
    }

    [Fact]
    public async Task Push_WhenNotConfigured_IsSkipped_AndNeverTouchesTheClient()
    {
        var client = new Mock<IHireHubIntegrationClient>(MockBehavior.Strict);
        var service = new HirehubClinicianService(NullLoggerFactory.Instance, NewContext(), new HirehubSettings(), client.Object);

        var result = await service.Push(new DbEntity.Clinician { FirstName = "A", LastName = "B", Email = "a@example.com" });

        Assert.Equal(HirehubPushOutcome.Skipped, result.Outcome);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Sync_WhenNotConfigured_Aborts()
    {
        var service = new HirehubClinicianService(NullLoggerFactory.Instance, NewContext(), new HirehubSettings(), Mock.Of<IHireHubIntegrationClient>());
        var result = await service.Sync();
        Assert.True(result.Aborted);
        Assert.Equal(0, result.Total);
    }

    [Fact]
    public async Task Summaries_UseTheLatestExclusionCheckPerList()
    {
        var context = NewContext();
        var clinician = new DbEntity.Clinician { BrandId = Guid.NewGuid(), FirstName = "A", LastName = "B", Email = "a@example.com" };
        context.Clinician.Add(clinician);
        context.Credential.Add(new DbEntity.Credential { ClinicianId = clinician.Id, Type = CredentialTypeConstants.StateLicense, Status = CredentialStatusConstants.Verified });
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ClinicianId = clinician.Id, ListName = "OIG LEIE", Outcome = ExclusionOutcomeConstants.Listed, CheckedTimestamp = DateTime.UtcNow.AddDays(-40) });
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ClinicianId = clinician.Id, ListName = "OIG LEIE", Outcome = ExclusionOutcomeConstants.Clear, CheckedTimestamp = DateTime.UtcNow.AddDays(-1) });
        await context.SaveChangesAsync();

        var summary = await new CredentialSummaryService(NullLoggerFactory.Instance, context).Get(clinician.Id);

        Assert.NotNull(summary);
        Assert.False(summary.ExclusionListed);
        Assert.Equal(CredentialStanding.Verified, summary.Standing);
    }

    [Fact]
    public async Task Summaries_SkipInactiveClinicians()
    {
        var context = NewContext();
        var clinician = new DbEntity.Clinician { FirstName = "A", LastName = "B", Email = "a@example.com", IsActive = false, BrandId = Guid.NewGuid() };
        context.Clinician.Add(clinician);
        await context.SaveChangesAsync();

        Assert.Null(await new CredentialSummaryService(NullLoggerFactory.Instance, context).Get(clinician.Id));
    }
}
