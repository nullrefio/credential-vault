namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Utilities;

/// <summary>A credential's details on a past day.</summary>
public sealed record CredentialOnDay(
    CredentialTypeConstants Type,
    string? SubType,
    string? IssuingBody,
    string? IssuingState,
    string? Number,
    DateTime? IssueDate,
    DateTime? ExpiryDate,
    bool FromHistory);

/// <summary>
/// Works out what a credential said on a past day from its append-only revisions. Pure, so every branch is pinned by a test.
/// </summary>
public static class ClinicianFileRules
{
    /// <returns>
    /// The details on that day, or null when the credential was not on file then (added later, or removed by then). A credential with
    /// no revisions at all predates revision tracking: it counts from its creation and shows today's details, flagged as such.
    /// </returns>
    public static CredentialOnDay? Resolve(DbEntity.Credential credential, IReadOnlyList<DbEntity.CredentialRevision> revisions, DateTime endOfDayUtc)
    {
        if (revisions.Count == 0)
        {
            var created = credential.CreatedTimestamp <= endOfDayUtc;
            var removed = credential.DeletedAt is { } deleted && deleted <= endOfDayUtc;
            return created && !removed
                ? new CredentialOnDay(credential.Type, credential.SubType, credential.IssuingBody, credential.IssuingState, credential.Number,
                    credential.IssueDate, credential.ExpiryDate, FromHistory: false)
                : null;
        }

        var last = revisions
            .Where(x => x.RevisedTimestamp <= endOfDayUtc)
            .OrderBy(x => x.RevisedTimestamp)
            .ThenBy(x => x.CreatedTimestamp)
            .LastOrDefault();

        if (last is null || last.Kind == RevisionKindConstants.Deleted)
            return null;

        return new CredentialOnDay(last.Type, last.SubType, last.IssuingBody, last.IssuingState, last.Number, last.IssueDate, last.ExpiryDate, FromHistory: true);
    }

    /// <summary>The last moment of a day, so "as of 1 June" includes everything that happened on 1 June.</summary>
    public static DateTime EndOfDay(DateTime day) => day.Date.AddDays(1).AddTicks(-1);
}
