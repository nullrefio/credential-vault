using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Message.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;
using Nullref.CredentialVault.Integrations.Licensing.Services;
using Nullref.CredentialVault.Integrations.NpiData.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests;

/// <summary>
/// Base class for every Services.Core test: a fresh in-memory <see cref="DataContext"/> per test with one brand, one admin
/// staff seat and one clinician, a controllable clock, a <see cref="NullNpiDataGateway"/> and a recording notification fake.
/// </summary>
/// <remarks>
/// <para>
/// <b>Clock.</b> Services read time through <c>IDateService</c>; a test moves <see cref="Now"/> and every service sees it.
/// </para>
/// <para>
/// <b>Signing in.</b> Services never take a caller id; they read <c>IUserContextService.UserId</c>, which
/// <c>UserContextMiddleware</c> fills from the bearer token. <see cref="SignInAs"/> is the test-side equivalent.
/// </para>
/// <para>
/// <b>Unverified:</b> nothing here has been compiled or run (no .NET SDK was available when it was written). InMemory is
/// case-sensitive, does not prove SQL translation and ignores jsonb; behaviour that depends on Npgsql is not covered.
/// </para>
/// </remarks>
public abstract class TestBase : IDisposable
{
    protected readonly ITestOutputHelper _outputHelper;
    protected readonly DataContext context;
    protected readonly IServiceConfiguration serviceConfiguration;
    protected readonly UserContextModel userContext = new();
    protected readonly DateService dateService;
    protected readonly FakeNotificationService notifications = new();
    protected readonly RecordingSenders senders = new();
    protected readonly MessagingSettings messaging = new() { PublicUrl = "https://cv.test", DefaultTimeZone = "America/New_York" };
    protected readonly NullNpiDataGateway npiData = new();

    /// <summary>The clock. Move it and every service under test follows.</summary>
    protected DateTime Now = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    protected readonly DbEntity.Brand Brand;
    protected readonly DbEntity.StaffUser Admin;
    protected readonly DbEntity.Clinician Clinician;

    private int _sequence;
    private bool _disposed;

    protected TestBase(ITestOutputHelper outputHelper)
    {
        _outputHelper = outputHelper;
        dateService = new DateService(() => Now);

        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .ConfigureWarnings(warnings =>
                warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        context = new DataContext(new ContextStartup("test-user"), options);
        context.Database.EnsureCreated();

        serviceConfiguration = new ServiceConfiguration(context, NullLoggerFactory.Instance, userContext, new NoCacheProvider(), dateService);

        Brand = new DbEntity.Brand { Name = "Test Brand" };
        context.Brand.Add(Brand);
        context.SaveChanges();

        Admin = AddStaff(StaffRoleConstants.Admin);
        Clinician = AddClinician();

        SeedCompact();
        SeedHealthItemTypes();
        SeedChecklists();

        // Tracked fixture rows would let a test read a stale in-memory graph instead of what the query returns.
        context.ChangeTracker.Clear();
        SignInAs(Admin.Id);
    }

    /// <summary>The starting checklists and attestations; EnsureCreated does not run the data-migration seed.</summary>
    private void SeedChecklists()
    {
        foreach (var row in Nullref.CredentialVault.Infrastructure.ChecklistTemplateDefaults.All)
            context.ChecklistTemplate.Add(DbEntity.ChecklistTemplate.From(row));
        foreach (var row in Nullref.CredentialVault.Infrastructure.AttestationTemplateDefaults.All)
            context.AttestationTemplate.Add(new DbEntity.AttestationTemplate { Name = row.Name, Body = row.Body, ValidityMonths = row.ValidityMonths });
        context.SaveChanges();
    }

    private void SeedHealthItemTypes()
    {
        var order = 0;
        foreach (var row in Nullref.CredentialVault.Infrastructure.HealthItemTypeDefaults.All)
            context.HealthItemType.Add(new DbEntity.HealthItemType
            {
                CredentialType = row.Type, SubType = row.SubType, ValidityKind = row.Kind, ValidityAmount = row.Amount,
                SeasonEndMonth = row.SeasonMonth, SeasonEndDay = row.SeasonDay, AllowsDeclination = row.AllowsDeclination, SortOrder = ++order,
            });
        context.SaveChanges();
    }

    /// <summary>The compact member list; EnsureCreated does not run the data-migration seed.</summary>
    private void SeedCompact()
    {
        foreach (var row in Nullref.CredentialVault.Infrastructure.CompactJurisdictionDefaults.All)
            context.CompactJurisdiction.Add(new DbEntity.CompactJurisdiction
            {
                StateCode = row.StateCode,
                Compact = "NLC",
                IsMember = true,
                ImplementationStatus = row.Implemented ? CompactImplementationConstants.Implemented : CompactImplementationConstants.NotYetImplemented,
                EffectiveDate = row.Effective,
                VerifiedOn = Nullref.CredentialVault.Infrastructure.CompactJurisdictionDefaults.VerifiedOn,
            });
        context.SaveChanges();
    }

    protected void SignInAs(Guid userId) => userContext.UserId = userId;
    protected void SignOut() => userContext.UserId = Guid.Empty;

    // ------------------------------------------------------------------------------- services under test

    protected AssignmentReadinessService Readiness => new(serviceConfiguration, Alerts);
    protected Core.Features.HealthItem.Services.HealthRecordAccess HealthAccess => new(serviceConfiguration);
    protected CredentialStatusService Status => new(serviceConfiguration, Readiness);
    protected AlertService Alerts => new(serviceConfiguration, notifications);
    protected MessageOutbox Outbox => new(serviceConfiguration, senders, senders, messaging);
    protected static Nullref.CredentialVault.Integrations.Licensing.Nursys.INursysGateway NursysGateway(bool simulate = true)
        => new Nullref.CredentialVault.Integrations.Licensing.Nursys.NursysGateway(new SimulationSettings { Nursys = simulate }, new NursysSettings(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);

    protected Core.Features.Signature.Services.SignatureService Signatures => new(serviceConfiguration, new InMemoryDocumentStore());
    protected static Nullref.CredentialVault.Integrations.Screening.Services.IScreeningVendor ScreeningVendor(bool simulate = true)
        => new Nullref.CredentialVault.Integrations.Screening.Services.ScreeningVendor(new SimulationSettings { Screening = simulate }, new ScreeningSettings(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);
    protected Core.Features.Screening.Services.ScreeningOrderService Screening(bool simulate = true)
        => new(serviceConfiguration, ScreeningVendor(simulate), new ScreeningSettings(), Notifications, Status, Verification(), Alerts, HealthAccess, Signatures);

    protected static Nullref.CredentialVault.Integrations.Hirehub.Services.IHirehubStandingClient StandingClient(bool simulate = true)
        => new Nullref.CredentialVault.Integrations.Hirehub.Services.HirehubStandingDispatcher(new SimulationSettings { Hirehub = simulate }, new HirehubSettings(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);

    protected Core.Features.Integration.Services.IntegrationService Integrations(bool simulate = true, bool pushEnabled = true)
        => new(serviceConfiguration, StandingClient(simulate), new Nullref.CredentialVault.Integrations.Hirehub.Services.CredentialSummaryService(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, context),
            new IntegrationsSettings { HirehubPushEnabled = pushEnabled }, new SimulationSettings { Hirehub = simulate, Vms = simulate });

    protected static Nullref.CredentialVault.Integrations.Vms.Services.IVmsConnector VmsConnector(bool simulate = true)
        => new Nullref.CredentialVault.Integrations.Vms.Services.VmsConnector(new SimulationSettings { Vms = simulate }, Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);

    protected Core.Features.Vms.Services.VmsService Vms(bool simulate = true)
        => new(serviceConfiguration, VmsConnector(simulate), new Core.Features.Assignment.Services.AssignmentService(serviceConfiguration, Readiness, notifications,
            new Core.Features.Packet.Services.PacketService(serviceConfiguration, new InMemoryDocumentStore(), Exports, new Nullref.CredentialVault.Infrastructure.Reports.QuestPdfRenderer(), reportSettings)));

    protected readonly ReportSettings reportSettings = new() { AgencyName = "Test Agency" };
    protected Core.Features.Checklist.Services.ChecklistService Checklists
        => new(serviceConfiguration, Notifications, Signatures, Verification(), Exports);

    protected static Nullref.CredentialVault.Integrations.DocumentReading.Services.IDocumentExtractor Extractor(bool simulate = true)
        => new Nullref.CredentialVault.Integrations.DocumentReading.Services.DocumentExtractor(new SimulationSettings { DocumentReading = simulate }, new DocumentReadingSettings(), Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);

    protected Core.Features.Extraction.Services.ExtractionService Extraction(bool simulate = true)
        => new(serviceConfiguration, Extractor(simulate), new Core.Features.Credential.Services.CredentialService(serviceConfiguration, Status, Readiness, HealthAccess), HealthAccess);

    protected Core.Features.CredentialDocument.Services.CredentialDocumentService Documents(Nullref.CredentialVault.Infrastructure.IDocumentStore store, bool simulate = true)
        => new(serviceConfiguration, store, HealthAccess, Extraction(simulate));

    protected Core.Features.Attestation.Services.AttestationService Attestations
        => new(serviceConfiguration, Notifications, Signatures, Verification());

    protected Core.Features.Export.Services.ReportExportService Exports => new(serviceConfiguration, new Nullref.CredentialVault.Infrastructure.Reports.QuestPdfRenderer(), reportSettings);
    protected MessageService Messages => new(serviceConfiguration, Outbox, messaging);
    protected NotificationService Notifications => new(serviceConfiguration, Outbox, messaging);
    protected ExclusionCheckService Exclusions => new(serviceConfiguration, npiData, Status, Alerts);

    protected VerificationService Verification(params ILicenseVerifier[] automated)
        => new(serviceConfiguration, Status, new LicenseVerifierSelector(automated.Append(new ManualLicenseVerifier())), Alerts);

    // ------------------------------------------------------------------------------- fixture growth

    protected DbEntity.StaffUser AddStaff(StaffRoleConstants role, bool isActive = true)
    {
        var n = ++_sequence;
        var user = new DbEntity.StaffUser
        {
            Email = $"staff-{n}@test.com",
            DisplayName = $"Staff {n}",
            PasswordHash = PasswordHasher.Hash("test-password-1"),
            Role = role,
            IsActive = isActive,
        };
        context.StaffUser.Add(user);
        context.SaveChanges();
        return user;
    }

    protected DbEntity.Clinician AddClinician(string? npi = null, string? email = null)
    {
        var n = ++_sequence;
        var clinician = new DbEntity.Clinician
        {
            Npi = npi,
            FirstName = "Test",
            LastName = $"Clinician{n}",
            Profession = "Physician",
            Email = email ?? $"clinician-{n}@test.com",
            BrandId = Brand.Id,
            PasswordHash = PasswordHasher.Hash("test-password-1"),
            IsActive = true,
        };
        context.Clinician.Add(clinician);
        context.SaveChanges();
        return clinician;
    }

    protected DbEntity.Credential AddCredential(
        Guid clinicianId,
        CredentialTypeConstants type = CredentialTypeConstants.StateLicense,
        string? state = "TX",
        string? number = null,
        DateTime? expiry = null,
        CredentialStatusConstants status = CredentialStatusConstants.Unverified,
        string? subType = null)
    {
        var n = ++_sequence;
        var credential = new DbEntity.Credential
        {
            ClinicianId = clinicianId,
            Type = type,
            SubType = subType,
            IssuingBody = "Test Board",
            IssuingState = state,
            Number = number ?? $"L{n:D5}",
            ExpiryDate = expiry,
            Status = status,
            StatusTimestamp = Now,
        };
        context.Credential.Add(credential);
        context.SaveChanges();
        return credential;
    }

    protected DbEntity.Facility AddFacility(string state = "TX", string? name = null)
    {
        var n = ++_sequence;
        var facility = new DbEntity.Facility { Name = name ?? $"Facility {n}", City = "Austin", State = state, VmsKind = VmsKindConstants.None };
        context.Facility.Add(facility);
        context.SaveChanges();
        return facility;
    }

    protected DbEntity.RequirementSet AddRequirementSet(Guid? facilityId, params DbEntity.RequirementItem[] items)
    {
        var n = ++_sequence;
        var set = new DbEntity.RequirementSet { FacilityId = facilityId, Name = $"Set {n}", Profession = "Registered Nurse" };
        var order = 0;
        foreach (var item in items)
        {
            item.RequirementSetId = set.Id;
            item.SortOrder = order++;
            set.RequirementItemList.Add(item);
        }
        context.RequirementSet.Add(set);
        context.SaveChanges();
        return set;
    }

    protected static DbEntity.RequirementItem Req(
        CredentialTypeConstants type,
        string? subType = null,
        bool verified = true,
        bool throughEnd = true,
        bool compact = false,
        bool optional = false,
        bool declination = false)
        => new()
        {
            CredentialType = type,
            SubType = subType,
            MustBeVerified = verified,
            MustBeValidThroughAssignmentEnd = throughEnd,
            AcceptsCompactLicense = compact,
            IsOptional = optional,
            AcceptsDeclination = declination,
        };

    protected DbEntity.Verification AddVerification(
        Guid credentialId,
        VerificationStatusConstants status,
        VerificationSourceConstants source = VerificationSourceConstants.Manual,
        DateTime? checkedAt = null)
    {
        var verification = new DbEntity.Verification
        {
            CredentialId = credentialId,
            Status = status,
            Source = source,
            CheckedTimestamp = checkedAt ?? Now,
        };
        context.Verification.Add(verification);
        context.SaveChanges();
        return verification;
    }

    protected DbEntity.CredentialDocument AddDocument(Guid clinicianId, Guid? credentialId = null)
    {
        var n = ++_sequence;
        var document = new DbEntity.CredentialDocument
        {
            ClinicianId = clinicianId,
            CredentialId = credentialId,
            StorageKey = $"test/{n}.pdf",
            FileName = $"evidence-{n}.pdf",
            ContentType = "application/pdf",
            SizeBytes = 4,
            Sha256 = new string('a', 64),
            UploadedByUserId = Admin.Id,
        };
        context.CredentialDocument.Add(document);
        context.SaveChanges();
        return document;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            context.Database.EnsureDeleted();
            context.Dispose();
        }
        _disposed = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
