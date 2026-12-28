namespace Nullref.CredentialVault.Integrations.Screening.Models;

/// <summary>Who is being screened. Only what the vendor needs to invite them.</summary>
public sealed record ScreeningContact(Guid ClinicianId, string FirstName, string LastName, string? Email, string? Phone, bool IsDemo);

public sealed record ScreeningOrderRequest(ScreeningKindConstants Kind, ScreeningContact Contact, string Package);

/// <summary>What the vendor said to an order. <see cref="Placed"/> is false when it was not placed; <see cref="Error"/> then says why, in words staff can act on.</summary>
public sealed record VendorOrder(bool Placed, string? Reference, string? Error)
{
    public static VendorOrder Ok(string reference) => new(true, reference, null);

    public static VendorOrder No(string error) => new(false, null, error);
}

/// <summary>Asks where an order stands. <see cref="AsOf"/> is the caller's clock, so a simulated vendor can move an order along by time and a test can pin it.</summary>
public sealed record VendorStatusRequest(string Reference, ScreeningKindConstants Kind, DateTime OrderedAt, DateTime AsOf, string LastName, bool IsDemo);

/// <summary>
/// Where an order stands at the vendor. <see cref="Outcome"/> is set only when complete: Clear, or Consider when the vendor asks the employer to look at the findings.
/// Outcome only; the report itself stays with the vendor (E6).
/// </summary>
public sealed record VendorStatus(ScreeningStatusConstants Status, HealthResultConstants Outcome, string? Link = null, string? Note = null);
