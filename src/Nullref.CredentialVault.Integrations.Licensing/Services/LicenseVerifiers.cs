using Nullref.CredentialVault.Integrations.Licensing.Models;

namespace Nullref.CredentialVault.Integrations.Licensing.Services;

/// <summary>
/// One way of checking a license. Every source sits behind this interface (D3), so a new state or source is a new
/// implementation and no change anywhere else. A verifier never throws: failure to reach a source is
/// <see cref="LicenseCheckResult.Handled"/> = false.
/// </summary>
public interface ILicenseVerifier
{
    VerificationSourceConstants Source { get; }

    /// <summary>
    /// Where this verifier stands among the automated ones; lower is tried first. State-board data (10) comes before Nursys (20), so
    /// a state NpiData already covers is answered there and Nursys is asked for the rest.
    /// </summary>
    int Order => 100;

    /// <summary>Whether this verifier can try the request at all (for example, NpiData needs an NPI and a covered state).</summary>
    Task<bool> CanVerify(LicenseCheckRequest request);

    Task<LicenseCheckResult> Verify(LicenseCheckRequest request);
}

/// <summary>
/// A person looked the license up on the issuer's site and recorded the result with evidence. It "verifies" only what
/// the request carries in <see cref="LicenseCheckRequest.Manual"/>; with none, it handles nothing.
/// </summary>
[ScopedLifetime]
public class ManualLicenseVerifier : ILicenseVerifier
{
    public VerificationSourceConstants Source => VerificationSourceConstants.Manual;

    public Task<bool> CanVerify(LicenseCheckRequest request) => Task.FromResult(request.Manual is not null);

    public Task<LicenseCheckResult> Verify(LicenseCheckRequest request)
    {
        if (request.Manual is not { } manual)
            return Task.FromResult(LicenseCheckResult.NotHandled(Source));

        return Task.FromResult(new LicenseCheckResult
        {
            Handled = true,
            Source = Source,
            Status = manual.Status,
            Notes = manual.Notes,
            ObservedExpiryDate = manual.ObservedExpiryDate,
            CheckedByUserId = manual.CheckedByUserId,
            EvidenceDocumentId = manual.EvidenceDocumentId,
        });
    }
}

/// <summary>
/// Chooses a verifier for a request: the first automated verifier that can try it, in registration order, else the
/// manual verifier. Automated verifiers are every <see cref="ILicenseVerifier"/> other than the manual one.
/// </summary>
public interface ILicenseVerifierSelector
{
    Task<ILicenseVerifier?> Select(LicenseCheckRequest request);
}

[ScopedLifetime]
public class LicenseVerifierSelector : ILicenseVerifierSelector
{
    private readonly IReadOnlyList<ILicenseVerifier> _verifiers;

    public LicenseVerifierSelector(IEnumerable<ILicenseVerifier> verifiers)
    {
        _verifiers = verifiers.ThrowIfArgumentNull().ToList();
    }

    public async Task<ILicenseVerifier?> Select(LicenseCheckRequest request)
    {
        foreach (var verifier in _verifiers.Where(x => x.Source != VerificationSourceConstants.Manual).OrderBy(x => x.Order))
        {
            if (await verifier.CanVerify(request)) return verifier;
        }

        foreach (var verifier in _verifiers.Where(x => x.Source == VerificationSourceConstants.Manual))
        {
            if (await verifier.CanVerify(request)) return verifier;
        }

        return null;
    }
}
