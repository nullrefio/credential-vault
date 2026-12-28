using Microsoft.EntityFrameworkCore;

namespace Nullref.CredentialVault.DataStorage.Migrations.Manual;

/// <summary>
/// Gives rows that existed before the expansion what the new screens read (plan step K1). Safe to repeat; it only fills what is empty.
/// <list type="bullet">
/// <item>Clinicians whose email is a MockData address (<c>clinicianN@test.com</c>) become <c>is_demo</c>, so the simulated verifiers and vendors answer for them.</item>
/// <item><c>first_cleared_timestamp</c>: for a clinician whose credentials are all Verified or Expiring now, the latest of each credential's first Verified time.</item>
/// <item>One <c>credential_revision</c> (Created) per credential that has none, so the audit file and its "as of" view are not empty.</item>
/// </list>
/// </summary>
public sealed class BackfillDemoAndHistory : IDataMigrationStep
{
    public string Name => "20261027-backfill-demo-and-history";

    public async Task Run(DataContext context)
    {
        var demo = await context.Clinician
            .Where(x => !x.IsDemo && EF.Functions.Like(x.Email, "clinician%@test.com"))
            .ToListAsync();
        foreach (var clinician in demo) clinician.IsDemo = true;
        await context.SaveChangesAsync();

        // First Verified time per credential.
        var firstVerified = (await context.Verification.AsNoTracking()
                .Where(x => x.Status == VerificationStatusConstants.Verified)
                .GroupBy(x => x.CredentialId)
                .Select(g => new { CredentialId = g.Key, First = g.Min(v => v.CheckedTimestamp) })
                .ToListAsync())
            .ToDictionary(x => x.CredentialId, x => x.First);

        var live = await context.Credential.AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .Select(x => new { x.Id, x.ClinicianId, x.Status })
            .ToListAsync();

        var uncleared = (await context.Clinician
                .Where(x => x.FirstClearedTimestamp == null && x.DeletedAt == null)
                .ToListAsync());
        var byClinician = live.GroupBy(x => x.ClinicianId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var clinician in uncleared)
        {
            if (!byClinician.TryGetValue(clinician.Id, out var credentials) || credentials.Count == 0) continue;
            if (!credentials.All(x => x.Status is CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring)) continue;
            if (!credentials.All(x => firstVerified.ContainsKey(x.Id))) continue;

            clinician.FirstClearedTimestamp = credentials.Max(x => firstVerified[x.Id]);
        }

        await context.SaveChangesAsync();

        var withRevision = (await context.CredentialRevision.AsNoTracking().Select(x => x.CredentialId).Distinct().ToListAsync()).ToHashSet();
        var missing = await context.Credential.AsNoTracking()
            .Where(x => x.DeletedAt == null && !withRevision.Contains(x.Id))
            .ToListAsync();
        foreach (var credential in missing)
        {
            context.CredentialRevision.Add(new DataStorage.Entity.CredentialRevision
            {
                CredentialId = credential.Id,
                ClinicianId = credential.ClinicianId,
                Kind = RevisionKindConstants.Created,
                RevisedTimestamp = credential.CreatedTimestamp,
                Type = credential.Type,
                SubType = credential.SubType,
                IssuingBody = credential.IssuingBody,
                IssuingState = credential.IssuingState,
                Number = credential.Number,
                IssueDate = credential.IssueDate,
                ExpiryDate = credential.ExpiryDate,
            });
        }

        await context.SaveChangesAsync();
    }
}
