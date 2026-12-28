using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;
using Nullref.CredentialVault.Integrations.Licensing.Nursys;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;

/// <summary>
/// The Nurse Licensure Compact rule: a multistate license issued by a compact state is honoured in every other compact state. Both
/// states must be implemented members; a state that has only enacted the compact does not yet issue or honour compact licenses.
/// </summary>
public static class CompactRules
{
    /// <summary>Whether a credential from another state still meets a state-license line at a facility in <paramref name="facilityState"/>.</summary>
    public static Func<CredentialFacts, bool> Matcher(IReadOnlySet<string> implementedStates, string? facilityState)
        => credential => credential.IsMultistate
                         && !string.IsNullOrWhiteSpace(credential.State)
                         && !string.IsNullOrWhiteSpace(facilityState)
                         && implementedStates.Contains(credential.State.Trim().ToUpperInvariant())
                         && implementedStates.Contains(facilityState.Trim().ToUpperInvariant());

    /// <summary>"Multistate (compact) license from TX" for a checklist line a compact license meets in another state; otherwise null.</summary>
    public static string? MatchNote(CredentialFacts? match, string? facilityState)
        => match is { IsMultistate: true, State: { } home }
           && !string.IsNullOrWhiteSpace(facilityState)
           && !string.Equals(home.Trim(), facilityState.Trim(), StringComparison.OrdinalIgnoreCase)
            ? $"Multistate (compact) license from {home.Trim().ToUpperInvariant()}"
            : null;

    /// <summary>Whether a multistate flag may be set on this license: a nurse license (RN or LPN/LVN) issued by an implemented compact state.</summary>
    public static bool MayBeMultistate(CredentialTypeConstants type, string? state, NursysLicenseKind? family, IReadOnlySet<string> implementedStates)
        => type == CredentialTypeConstants.StateLicense
           && family is NursysLicenseKind.Rn or NursysLicenseKind.Lpn
           && !string.IsNullOrWhiteSpace(state)
           && implementedStates.Contains(state.Trim().ToUpperInvariant());

    /// <summary>The states whose compact license is honoured today, from the table.</summary>
    public static async Task<IReadOnlySet<string>> ImplementedStates(IQueryable<DbEntity.CompactJurisdiction> table)
        => (await table.AsNoTracking()
                .Where(x => x.Compact == "NLC" && x.IsMember && x.ImplementationStatus == CompactImplementationConstants.Implemented)
                .Select(x => x.StateCode)
                .ToListAsync())
            .Select(x => x.ToUpperInvariant())
            .ToHashSet();
}
