namespace Nullref.CredentialVault.Integrations.Hirehub.Utilities;

/// <summary>
/// Credential Vault to HireHub. HireHub's person is a name, an email and a phone number and nothing else: its Integration
/// API never takes tags or notes. The credential standing therefore travels as <b>supplemental answers on an application</b>
/// (<see cref="ToHirehubSupplementalAnswers"/>), which the system that creates applications (the job board) attaches.
/// </summary>
public static class ClinicianExtensions
{
    public const int MaxName = 100;
    public const int MaxEmail = 300;
    public const int MaxPhone = 40;
    public const int MaxSupplementalAnswers = 50;

    public static BatchIntegrationCandidateItemModel ToHirehubModel(this DbEntity.Clinician clinician) => new()
    {
        ExternalId = HirehubExternalId.For(clinician.Id),
        FirstName = HirehubText.Clip(clinician.FirstName, MaxName) ?? string.Empty,
        LastName = HirehubText.Clip(clinician.LastName, MaxName) ?? string.Empty,
        Email = HirehubText.Clip(clinician.Email, MaxEmail) ?? string.Empty,
        Phone = HirehubText.Clip(clinician.Phone, MaxPhone),
        SourceUpdatedAt = HirehubText.ToUtc(clinician.ModifiedTimestamp),
    };

    public static string ToHirehubText(this CredentialStanding standing) => standing switch
    {
        CredentialStanding.Verified => "Verified",
        CredentialStanding.Expiring => "Verified, one or more expiring soon",
        CredentialStanding.Blocked => "Blocked: needs attention",
        _ => "Incomplete",
    };

    /// <summary>
    /// The question and answer pairs for an application's <c>supplementalAnswers</c>. Only the standing and counts leave:
    /// no license numbers, document names or exclusion-list detail.
    /// </summary>
    public static List<IntegrationSupplementalAnswerModel> ToHirehubSupplementalAnswers(this CredentialSummary summary)
    {
        var answers = new List<IntegrationSupplementalAnswerModel>
        {
            new() { Question = "Credential Vault standing", Answer = summary.Standing.ToHirehubText() },
            new() { Question = "Credentials verified", Answer = $"{summary.Verified + summary.Expiring} of {summary.Total}" },
            new() { Question = "Credential Vault as of", Answer = summary.AsOfUtc.ToString("yyyy-MM-dd") + " (UTC)" },
        };
        if (summary.ExclusionListed)
        {
            answers.Add(new() { Question = "Exclusion list", Answer = "Listed. Do not place until resolved." });
        }

        return answers.Take(MaxSupplementalAnswers).ToList();
    }
}
