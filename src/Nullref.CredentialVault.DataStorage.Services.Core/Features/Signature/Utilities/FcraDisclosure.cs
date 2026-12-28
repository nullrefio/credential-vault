namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Utilities;

/// <summary>
/// The standalone disclosure and authorization a clinician signs before a background check is ordered. It is a document by itself with
/// nothing else on it, as the Fair Credit Reporting Act asks. The wording must be reviewed by the agency's counsel before real use.
/// Bump <see cref="Version"/> whenever the text changes: a new version is signed afresh.
/// </summary>
public static class FcraDisclosure
{
    public const string EntityType = "FcraDisclosure";
    public const int Version = 1;

    public const string Title = "Disclosure regarding background investigation";

    public const string Text =
        "The agency may obtain a consumer report and an investigative consumer report about you from a consumer reporting agency for employment purposes, "
        + "including to decide whether to place you on assignments. The report may include information about your criminal history, identity verification "
        + "and professional background. You have the right to request a copy of the report and to dispute anything in it with the consumer reporting agency. "
        + "If the agency intends to take action against you because of anything in the report, it will first send you a copy of the report and a summary of your rights, "
        + "and you will have a chance to respond before any decision is final.";

    public const string ConsentText =
        "I have read this disclosure. I authorize the agency and its screening vendor to obtain a background report about me for employment purposes. "
        + "I agree to sign electronically by typing my name.";
}
