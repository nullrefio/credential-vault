using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Utilities;
using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.Screening.Models;
using Nullref.CredentialVault.Integrations.Screening.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Services;

public interface IScreeningOrderService
{
    /// <summary>A clinician's screening orders, newest first. Staff or the clinician themselves.</summary>
    [QueryMethod]
    Task<ListItemsModel<ScreeningOrderModel>> Get(Guid clinicianId);

    [CommandMethod]
    Task<ScreeningOrderModel> Create(CreateScreeningOrderModel model);

    /// <summary>Cancels an order that has not completed.</summary>
    [CommandMethod("Cancel")]
    Task<ScreeningOrderModel> Cancel(Guid screeningOrderId);

    /// <summary>
    /// The screening sweep: asks the vendor where each open order stands and moves it along. An invitation goes out when an order is invited;
    /// a completed order writes the credential and a verification, and an adverse outcome raises an alert. Returns the number of orders that changed.
    /// Acts as the system, so it is not exposed through the API.
    /// </summary>
    Task<int> Advance();
}

[ScopedLifetime]
public class ScreeningOrderService : ServiceBase, IScreeningOrderService
{
    public const string DefaultBackgroundCheckPackage = "Standard";
    public const string DefaultDrugScreenPackage = "10-panel";

    private readonly IScreeningVendor _vendor;
    private readonly ScreeningSettings _settings;
    private readonly INotificationService _notifications;
    private readonly ICredentialStatusService _status;
    private readonly VerificationService _verification;
    private readonly AlertService _alerts;
    private readonly IHealthRecordAccess _access;
    private readonly ISignatureService _signatures;

    public ScreeningOrderService(IServiceConfiguration serviceConfiguration, IScreeningVendor vendor, ScreeningSettings settings,
        INotificationService notifications, ICredentialStatusService status, VerificationService verification, AlertService alerts,
        IHealthRecordAccess access, ISignatureService signatures) : base(serviceConfiguration)
    {
        _vendor = vendor.ThrowIfArgumentNull();
        _settings = settings.ThrowIfArgumentNull();
        _notifications = notifications.ThrowIfArgumentNull();
        _status = status.ThrowIfArgumentNull();
        _verification = verification.ThrowIfArgumentNull();
        _alerts = alerts.ThrowIfArgumentNull();
        _access = access.ThrowIfArgumentNull();
        _signatures = signatures.ThrowIfArgumentNull();
    }

    public async Task<ListItemsModel<ScreeningOrderModel>> Get(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);
        var canSee = await _access.CanSeeResults(clinicianId);
        return await _context.ScreeningOrder
            .AsNoTracking()
            .Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.OrderedTimestamp)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel(canSee))
            .ToListModel(_context);
    }

    public async Task<ScreeningOrderModel> Create(CreateScreeningOrderModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);
        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.ClinicianId)
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        if (await _context.ScreeningOrder.AnyAsync(x => x.ClinicianId == clinician.Id && x.Kind == model.Kind
                && (x.Status == ScreeningStatusConstants.Ordered || x.Status == ScreeningStatusConstants.Invited || x.Status == ScreeningStatusConstants.InProgress)))
            throw new EntityExistsException("An order of that kind is already open for this clinician.");

        // FCRA: the clinician's signed disclosure and authorization comes first. Signed in the app, it is recorded here; otherwise staff confirm a signed paper one.
        DbEntity.Signature? disclosure = null;
        if (model.Kind == ScreeningKindConstants.BackgroundCheck)
        {
            disclosure = await _signatures.Latest(clinician.Id, FcraDisclosure.EntityType);
            if (disclosure is null && !model.AuthorizationOnFile)
                throw ValidationFailure.For(nameof(CreateScreeningOrderModel.AuthorizationOnFile),
                    "A background check needs the clinician's signed disclosure and authorization first. Ask them to sign it, or confirm a signed paper copy is on file.");
        }

        var package = string.IsNullOrWhiteSpace(model.Package) ? DefaultPackage(model.Kind) : model.Package.Trim();
        var now = _dateService.CurrentDate;

        // The vendor is asked before anything is saved, so a refusal leaves no half-made order behind.
        var placed = await _vendor.Order(new ScreeningOrderRequest(model.Kind,
            new ScreeningContact(clinician.Id, clinician.FirstName, clinician.LastName, clinician.Email, clinician.Phone, clinician.IsDemo), package));
        if (!placed.Placed || string.IsNullOrWhiteSpace(placed.Reference))
            throw ValidationFailure.For(nameof(CreateScreeningOrderModel.Kind), placed.Error ?? "The screening vendor did not take the order.");

        var entity = new DbEntity.ScreeningOrder
        {
            ClinicianId = clinician.Id,
            Kind = model.Kind,
            Vendor = _vendor.Name(clinician.IsDemo),
            VendorReference = placed.Reference,
            Package = package,
            Status = ScreeningStatusConstants.Ordered,
            OrderedByUserId = caller.Id,
            OrderedTimestamp = now,
            AuthorizationConfirmedTimestamp = model.Kind == ScreeningKindConstants.BackgroundCheck ? disclosure?.SignedTimestamp ?? now : null,
            SignatureId = disclosure?.Id,
        };
        _context.ScreeningOrder.Add(entity);
        await _context.SaveChangesAsync();

        return entity.ToModel(await _access.CanSeeResults(clinician.Id));
    }

    public async Task<ScreeningOrderModel> Cancel(Guid screeningOrderId)
    {
        await GetCallerStaff(StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);
        var entity = await _context.ScreeningOrder.Include(x => x.Clinician).FirstOrDefaultAsync(x => x.Id == screeningOrderId)
            .ThrowIfNotFoundAsync(nameof(_context.ScreeningOrder));

        if (entity.Status is ScreeningStatusConstants.Complete or ScreeningStatusConstants.Cancelled)
            throw ValidationFailure.For(nameof(screeningOrderId), "That order has already finished.");

        await _vendor.Cancel(entity.VendorReference, entity.Clinician.IsDemo);
        entity.Status = ScreeningStatusConstants.Cancelled;
        await _context.SaveChangesAsync();
        return entity.ToModel(await _access.CanSeeResults(entity.ClinicianId));
    }

    public async Task<int> Advance()
    {
        var open = await _context.ScreeningOrder.Include(x => x.Clinician)
            .Where(x => x.Status == ScreeningStatusConstants.Ordered || x.Status == ScreeningStatusConstants.Invited || x.Status == ScreeningStatusConstants.InProgress)
            .ToListAsync();

        var changed = 0;
        foreach (var order in open)
        {
            try
            {
                var answer = await _vendor.GetStatus(new VendorStatusRequest(order.VendorReference, order.Kind, order.OrderedTimestamp,
                    _dateService.CurrentDate, order.Clinician.LastName, order.Clinician.IsDemo));
                if (answer is null || answer.Status is ScreeningStatusConstants.Unknown || answer.Status == order.Status)
                    continue;
                // A vendor that goes backwards is ignored; the order only moves forward.
                if (answer.Status < order.Status) continue;

                order.Status = answer.Status;
                await _context.SaveChangesAsync();
                changed++;

                if (answer.Status == ScreeningStatusConstants.Invited)
                    await _notifications.SendScreeningInvite(order.ClinicianId, order.Id, KindName(order.Kind), answer.Link ?? string.Empty);
                else if (answer.Status == ScreeningStatusConstants.Complete)
                    await Complete(order, answer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Screening order {OrderId} could not be advanced", order.Id);
                _context.ChangeTracker.Clear();
            }
        }

        return changed;
    }

    /// <summary>Records the outcome: the credential (outcome and dates only), a verification from the vendor, and an alert for anything a person must look at.</summary>
    private async Task Complete(DbEntity.ScreeningOrder order, VendorStatus answer)
    {
        var now = _dateService.CurrentDate;
        var needsReview = answer.Outcome is HealthResultConstants.Consider or HealthResultConstants.Adverse;
        var isDrug = order.Kind == ScreeningKindConstants.DrugScreen;

        var type = isDrug ? CredentialTypeConstants.DrugScreen : CredentialTypeConstants.BackgroundCheck;
        var subType = isDrug ? DefaultDrugScreenPackage : DefaultBackgroundCheckPackage;
        var recorded = (isDrug, answer.Outcome) switch
        {
            (true, HealthResultConstants.Clear) => HealthResultConstants.Negative,
            (true, HealthResultConstants.Consider or HealthResultConstants.Adverse) => HealthResultConstants.Positive,
            (_, var other) => other,
        };

        var rule = await HealthItemTypeService.Find(_context, type, subType);
        var credential = new DbEntity.Credential
        {
            ClinicianId = order.ClinicianId,
            Type = type,
            SubType = subType,
            IssuingBody = order.Vendor,
            Number = order.VendorReference,
            IssueDate = now.Date,
            ExpiryDate = rule is null ? null : HealthRules.ExpiryFor(new HealthValidity(rule.ValidityKind, rule.ValidityAmount, rule.SeasonEndMonth, rule.SeasonEndDay), now),
            Result = recorded,
            ResultDate = now.Date,
        };
        _context.Credential.Add(credential);
        _context.CredentialRevision.Add(new DbEntity.CredentialRevision
        {
            CredentialId = credential.Id,
            ClinicianId = credential.ClinicianId,
            Kind = RevisionKindConstants.Created,
            RevisedTimestamp = now,
            Type = credential.Type,
            SubType = credential.SubType,
            IssuingBody = credential.IssuingBody,
            Number = credential.Number,
            IssueDate = credential.IssueDate,
            ExpiryDate = credential.ExpiryDate,
            ChangedByName = order.Vendor,
        });

        order.Outcome = answer.Outcome;
        order.Note = answer.Note;
        order.CompletedTimestamp = now;
        order.CredentialId = credential.Id;
        await _context.SaveChangesAsync();

        await _verification.Persist(credential, new LicenseCheckResult
        {
            Handled = true,
            Source = VerificationSourceConstants.ScreeningVendor,
            Status = needsReview ? VerificationStatusConstants.Discrepancy : VerificationStatusConstants.Verified,
            Notes = needsReview ? $"{order.Vendor} reports {answer.Outcome}; a person needs to review it with the vendor." : $"{order.Vendor} reports {answer.Outcome}.",
        }, raiseAlert: false);

        if (needsReview)
            await _alerts.Raise(order.ClinicianId, credential.Id, AlertTypeConstants.ScreeningAdverse,
                $"{order.Clinician.FirstName} {order.Clinician.LastName}: the {KindName(order.Kind).ToLowerInvariant()} came back {answer.Outcome}. Review it with the vendor; nothing was rejected automatically.",
                $"screening:{order.Id}");
    }

    private string DefaultPackage(ScreeningKindConstants kind) => kind == ScreeningKindConstants.DrugScreen
        ? (string.IsNullOrWhiteSpace(_settings.DrugScreenPackage) ? DefaultDrugScreenPackage : _settings.DrugScreenPackage)
        : (string.IsNullOrWhiteSpace(_settings.BackgroundCheckPackage) ? DefaultBackgroundCheckPackage : _settings.BackgroundCheckPackage);

    private static string KindName(ScreeningKindConstants kind) => kind == ScreeningKindConstants.DrugScreen ? "Drug screen" : "Background check";
}
