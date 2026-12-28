using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.Licensing.Nursys;

namespace Nullref.CredentialVault.Integrations.Licensing.Services;

/// <summary>Works out whether a license is a nurse license and which Nursys family it is in.</summary>
public static class NursysRules
{
    private static readonly string[] s_subTypes = ["RN", "LPN", "LVN", "APRN", "NP", "CNS", "CRNA", "CNM"];

    public static bool IsNurseLicense(string? profession, string? subType)
        => Kind(profession, subType) is not null;

    public static NursysLicenseKind? Kind(string? profession, string? subType)
    {
        var sub = subType?.Trim().ToUpperInvariant();
        if (sub is not null && s_subTypes.Contains(sub))
            return sub switch { "LPN" or "LVN" => NursysLicenseKind.Lpn, "RN" => NursysLicenseKind.Rn, _ => NursysLicenseKind.Aprn };

        var text = profession?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(text))
            return null;
        if (text.Contains("practical") || text.Contains("vocational") || text is "lpn" or "lvn")
            return NursysLicenseKind.Lpn;
        if (text.Contains("practitioner") || text.Contains("aprn") || text.Contains("anesthetist") || text.Contains("midwife"))
            return NursysLicenseKind.Aprn;
        if (text.Contains("nurse") || text is "rn")
            return NursysLicenseKind.Rn;
        return null;
    }
}

/// <summary>
/// Checks a nurse license (RN, LPN/LVN, APRN) in any state through Nursys QuickConfirm. It tries a request only for a nurse
/// license, when a person did not make the check, and when the gateway can answer for this clinician: the simulated Nursys
/// answers only for demo clinicians (plan 0.1), so for anyone else this verifier steps aside and the license goes to a person.
/// A license Nursys does not know is "not in our data" and goes to a person, never to Failed.
/// </summary>
[ScopedLifetime]
public class NursysLicenseVerifier : ILicenseVerifier
{
    private readonly INursysGateway _gateway;

    public NursysLicenseVerifier(INursysGateway gateway)
    {
        _gateway = gateway.ThrowIfArgumentNull();
    }

    public VerificationSourceConstants Source => VerificationSourceConstants.Nursys;

    public int Order => 20;

    public Task<bool> CanVerify(LicenseCheckRequest request)
        => Task.FromResult(request.Manual is null
                           && !string.IsNullOrWhiteSpace(request.Number)
                           && !string.IsNullOrWhiteSpace(request.StateCode)
                           && !string.IsNullOrWhiteSpace(request.LastName)
                           && NursysRules.IsNurseLicense(request.Profession, request.SubType)
                           && _gateway.Available(request.IsDemo));

    public async Task<LicenseCheckResult> Verify(LicenseCheckRequest request)
    {
        if (NursysRules.Kind(request.Profession, request.SubType) is not { } kind)
            return LicenseCheckResult.NotHandled(Source);

        var found = await _gateway.QuickConfirm(new NursysLookup(request.Number, request.StateCode, request.LastName, kind, request.RecordedExpiryDate, request.IsDemo));
        if (found.Outcome != NursysOutcome.Found)
            return LicenseCheckResult.NotHandled(Source);

        var description = $"Nursys QuickConfirm: {found.LicenseType ?? "nurse"} license in {request.StateCode.ToUpperInvariant()}, "
            + $"status {found.Status}" + (found.ExpiryDate is { } e ? $", expires {e:yyyy-MM-dd}" : string.Empty)
            + (found.IsMultistate ? $", multistate (compact) license from {found.HomeState ?? request.StateCode.ToUpperInvariant()}." : ", single-state license.");

        if (found.HasDiscipline)
            return Result(VerificationStatusConstants.Discrepancy, $"{description} Nursys reports discipline: {found.DisciplineSummary ?? "no summary given"}.", found);

        if (found.Status is NursysLicenseStatus.Inactive or NursysLicenseStatus.Expired)
            return Result(VerificationStatusConstants.Failed, $"{description} Nursys does not show it as active.", found);

        if (found.Status != NursysLicenseStatus.Active)
            return LicenseCheckResult.NotHandled(Source);

        // The source and the record disagree about when it ends: a finding for a person, not a pass.
        if (request.RecordedExpiryDate is { } recorded && found.ExpiryDate is { } actual && recorded.Date != actual.Date)
            return Result(VerificationStatusConstants.Discrepancy, $"{description} The record on file says it expires {recorded:yyyy-MM-dd}.", found);

        return Result(VerificationStatusConstants.Verified, description, found);
    }

    private LicenseCheckResult Result(VerificationStatusConstants status, string notes, NursysLicenseResult found)
        => new()
        {
            Handled = true,
            Source = Source,
            Status = status,
            Notes = notes,
            RawResponseHash = found.RawResponseHash,
            ObservedExpiryDate = found.ExpiryDate,
            IsMultistate = found.IsMultistate,
            HomeState = found.IsMultistate ? found.HomeState : null,
        };
}
