using Nullref.CredentialVault.DataStorage.Entity;
using Nullref.CredentialVault.DataStorage.Migrations.Manual;
using Nullref.CredentialVault.Infrastructure;

namespace Nullref.CredentialVault.DataStorage.Migrations.Tests;

public class DataMigrationTests : IDisposable
{
    private readonly DataContext _context;

    public DataMigrationTests()
    {
        var options = new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new DataContext(new ContextStartup("test"), options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    private sealed class CountingStep(string name) : IDataMigrationStep
    {
        public string Name { get; } = name;
        public int Runs { get; private set; }
        public Task Run(DataContext context)
        {
            Runs++;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Run_EachStepOnce_EvenWhenTheRunnerRunsAgain()
    {
        var step = new CountingStep("a");

        var first = await DataMigrationRunner.Run(_context, [step]);
        var second = await DataMigrationRunner.Run(_context, [step]);

        Assert.Equal(1, first);
        Assert.Equal(0, second);
        Assert.Equal(1, step.Runs);
        Assert.Equal("a", (await _context.DataMigration.SingleAsync()).Name);
    }

    [Fact]
    public async Task Run_StepThatThrows_IsNotRecorded_SoItRunsAgain()
    {
        var failing = new ThrowingStep();

        await Assert.ThrowsAsync<InvalidOperationException>(() => DataMigrationRunner.Run(_context, [failing]));

        Assert.Empty(_context.DataMigration);
    }

    private sealed class ThrowingStep : IDataMigrationStep
    {
        public string Name => "boom";
        public Task Run(DataContext context) => throw new InvalidOperationException("boom");
    }

    [Fact]
    public async Task SeedMessageTemplates_WritesEveryDefault_AndNeverOverwritesAnEdit()
    {
        await new SeedMessageTemplates().Run(_context);
        Assert.Equal(MessageTemplateDefaults.All.Count, await _context.MessageTemplate.CountAsync());

        var edited = await _context.MessageTemplate.FirstAsync(x => x.Key == MessageTemplateDefaults.RenewalReminder && x.Channel == MessageChannelConstants.Email);
        edited.Body = "Our own words";
        await _context.SaveChangesAsync();

        await new SeedMessageTemplates().Run(_context);

        Assert.Equal(MessageTemplateDefaults.All.Count, await _context.MessageTemplate.CountAsync());
        Assert.Equal("Our own words", (await _context.MessageTemplate.AsNoTracking().FirstAsync(x => x.Id == edited.Id)).Body);
    }

    [Fact]
    public async Task SeedMessageTemplates_SmsTemplatesHaveNoSubject()
    {
        await new SeedMessageTemplates().Run(_context);

        Assert.All(_context.MessageTemplate.Where(x => x.Channel == MessageChannelConstants.Sms), t => Assert.Null(t.Subject));
    }

    [Fact]
    public async Task SeedCompactJurisdictions_WritesTheMemberList_AndNeverOverwritesACorrection()
    {
        await new SeedCompactJurisdictions().Run(_context);
        Assert.Equal(43, await _context.CompactJurisdiction.CountAsync());
        Assert.Equal(40, await _context.CompactJurisdiction.CountAsync(x => x.ImplementationStatus == CompactImplementationConstants.Implemented));

        var edited = await _context.CompactJurisdiction.FirstAsync(x => x.StateCode == "MA");
        edited.ImplementationStatus = CompactImplementationConstants.Implemented;
        await _context.SaveChangesAsync();

        await new SeedCompactJurisdictions().Run(_context);

        Assert.Equal(43, await _context.CompactJurisdiction.CountAsync());
        Assert.Equal(CompactImplementationConstants.Implemented, (await _context.CompactJurisdiction.AsNoTracking().FirstAsync(x => x.StateCode == "MA")).ImplementationStatus);
    }

    [Fact]
    public async Task SeedHealthItemTypes_WritesTheDefaults_AndNeverOverwritesAnEdit()
    {
        await new SeedHealthItemTypes().Run(_context);
        Assert.Equal(HealthItemTypeDefaults.All.Count, await _context.HealthItemType.CountAsync());

        var tb = await _context.HealthItemType.FirstAsync(x => x.SubType == "TB (IGRA)");
        tb.ValidityAmount = 6;
        await _context.SaveChangesAsync();

        await new SeedHealthItemTypes().Run(_context);

        Assert.Equal(HealthItemTypeDefaults.All.Count, await _context.HealthItemType.CountAsync());
        Assert.Equal(6, (await _context.HealthItemType.AsNoTracking().FirstAsync(x => x.SubType == "TB (IGRA)")).ValidityAmount);
        Assert.True((await _context.HealthItemType.AsNoTracking().FirstAsync(x => x.SubType == "Influenza")).AllowsDeclination);
    }

    [Fact]
    public async Task SeedChecklistTemplates_WritesTheStartingContent_AndNeverOverwritesAnEdit()
    {
        await new SeedChecklistTemplates().Run(_context);
        Assert.Equal(ChecklistTemplateDefaults.All.Count, await _context.ChecklistTemplate.CountAsync());
        Assert.Equal(AttestationTemplateDefaults.All.Count, await _context.AttestationTemplate.CountAsync());

        var icu = await _context.ChecklistTemplate.FirstAsync(x => x.Name == "ICU RN");
        Assert.Contains(icu.Content!.Sections, s => s.Title == "Critical care");
        Assert.All(icu.Content!.Sections.SelectMany(s => s.Items), i => Assert.False(string.IsNullOrWhiteSpace(i.Key)));
        Assert.Equal(icu.Content!.Sections.SelectMany(s => s.Items).Count(), icu.Content!.Sections.SelectMany(s => s.Items).Select(i => i.Key).Distinct().Count());

        var hipaa = await _context.AttestationTemplate.FirstAsync(x => x.Name == "HIPAA privacy and security");
        hipaa.Body = "Edited by an admin.";
        await _context.SaveChangesAsync();
        await new SeedChecklistTemplates().Run(_context);

        Assert.Equal(ChecklistTemplateDefaults.All.Count, await _context.ChecklistTemplate.CountAsync());
        Assert.Equal("Edited by an admin.", (await _context.AttestationTemplate.AsNoTracking().FirstAsync(x => x.Name == "HIPAA privacy and security")).Body);
    }

    [Fact]
    public void TheShippedSteps_HaveUniqueNames()
    {
        var names = DataMigrationRunner.Steps.Select(x => x.Name).ToList();

        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Fact]
    public async Task SeedRequirementSets_WritesTheLibrary_AndKeepsAnAdminsEdits()
    {
        var step = new SeedRequirementSets();
        await step.Run(_context);

        var icu = await _context.RequirementSet.Include(x => x.RequirementItemList).SingleAsync(x => x.Name == "RN – ICU");
        Assert.Null(icu.FacilityId);
        Assert.Equal(RequirementSetDefaults.All.Count, await _context.RequirementSet.CountAsync());
        Assert.Contains(icu.RequirementItemList, x => x.CredentialType == CredentialTypeConstants.LifeSupportCertificate && x.SubType == "ACLS");
        Assert.Contains(icu.RequirementItemList, x => x.CredentialType == CredentialTypeConstants.StateLicense && x.AcceptsCompactLicense);

        icu.Name = "RN – ICU";
        _context.RequirementItem.RemoveRange(icu.RequirementItemList.Where(x => x.SubType == "ACLS"));
        await _context.SaveChangesAsync();

        await step.Run(_context);

        var again = await _context.RequirementSet.Include(x => x.RequirementItemList).SingleAsync(x => x.Name == "RN – ICU");
        Assert.DoesNotContain(again.RequirementItemList, x => x.SubType == "ACLS");
    }

    [Fact]
    public async Task BackfillDemoAndHistory_MarksSeededClinicians_StampsFirstCleared_AndWritesOneRevisionEach_AndIsSafeToRepeat()
    {
        var brand = new Brand { Name = "B" };
        _context.Brand.Add(brand);
        var seeded = new Clinician { BrandId = brand.Id, FirstName = "A", LastName = "One", Profession = "Registered Nurse", Email = "clinician1@test.com", PasswordHash = "x" };
        var real = new Clinician { BrandId = brand.Id, FirstName = "B", LastName = "Two", Profession = "Registered Nurse", Email = "b.two@example.org", PasswordHash = "x" };
        _context.Clinician.AddRange(seeded, real);
        var cleared = new Credential { ClinicianId = seeded.Id, Type = CredentialTypeConstants.StateLicense, Status = CredentialStatusConstants.Verified, IssuingState = "TX", Number = "1" };
        var stillOpen = new Credential { ClinicianId = real.Id, Type = CredentialTypeConstants.StateLicense, Status = CredentialStatusConstants.Unverified, IssuingState = "TX", Number = "2" };
        _context.Credential.AddRange(cleared, stillOpen);
        var first = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);
        _context.Verification.AddRange(
            new Verification { CredentialId = cleared.Id, Source = VerificationSourceConstants.Manual, Status = VerificationStatusConstants.Verified, CheckedTimestamp = first.AddDays(30) },
            new Verification { CredentialId = cleared.Id, Source = VerificationSourceConstants.Manual, Status = VerificationStatusConstants.Verified, CheckedTimestamp = first });
        await _context.SaveChangesAsync();

        var step = new BackfillDemoAndHistory();
        await step.Run(_context);
        await step.Run(_context);

        var rows = await _context.Clinician.AsNoTracking().ToListAsync();
        Assert.True(rows.Single(x => x.Id == seeded.Id).IsDemo);
        Assert.False(rows.Single(x => x.Id == real.Id).IsDemo);
        Assert.Equal(first, rows.Single(x => x.Id == seeded.Id).FirstClearedTimestamp);
        Assert.Null(rows.Single(x => x.Id == real.Id).FirstClearedTimestamp);
        Assert.Equal(2, await _context.CredentialRevision.CountAsync());
        Assert.All(_context.CredentialRevision, x => Assert.Equal(RevisionKindConstants.Created, x.Kind));
    }
}
