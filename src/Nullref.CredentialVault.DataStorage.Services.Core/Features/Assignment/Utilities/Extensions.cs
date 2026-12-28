using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;

public static class Extensions
{
    /// <summary>
    /// Reads <c>Clinician</c>, <c>Facility</c>, <c>RequirementSet</c> and <c>AssignmentGapList</c>, so a query that maps needs
    /// <see cref="WithAssignmentIncludes"/>. The rate fields are filled only when <paramref name="showRates"/>.
    /// </summary>
    public static AssignmentModel ToModel(this DbEntity.Assignment item, bool showRates)
        => new()
        {
            AssignmentId = item.Id,
            ClinicianId = item.ClinicianId,
            ClinicianFirstName = item.Clinician?.FirstName ?? string.Empty,
            ClinicianLastName = item.Clinician?.LastName ?? string.Empty,
            FacilityId = item.FacilityId,
            FacilityName = item.Facility?.Name ?? string.Empty,
            FacilityState = item.Facility?.State ?? string.Empty,
            RequirementSetId = item.RequirementSetId,
            RequirementSetName = item.RequirementSet?.Name ?? string.Empty,
            Unit = item.Unit,
            StartDate = item.StartDate.ToLocalDate(),
            EndDate = item.EndDate.ToLocalDate(),
            Status = item.Status,
            BillRateHourly = showRates ? item.BillRateHourly : null,
            HoursPerWeek = showRates ? item.HoursPerWeek : null,
            ClearedTimestamp = item.ClearedTimestamp?.ToLocalDateTime(),
            ReadinessStatus = item.ReadinessStatus,
            ReadinessTimestamp = item.ReadinessTimestamp.ToLocalDateTime(),
            GapCount = item.AssignmentGapList?.Count ?? 0,
        };

    public static IQueryable<DbEntity.Assignment> WithAssignmentIncludes(this IQueryable<DbEntity.Assignment> source)
        => source
            .Include(x => x.Clinician)
            .Include(x => x.Facility)
            .Include(x => x.RequirementSet)
            .Include(x => x.AssignmentGapList);

    public static AssignmentChecklistItemModel ToChecklistModel(this ItemResult result, DbEntity.RequirementItem item, DateTime? lapsesOn, string? facilityState = null)
        => new()
        {
            RequirementItemId = item.Id,
            CredentialType = item.CredentialType,
            SubType = item.SubType,
            Name = AssignmentRules.NameOf(item.CredentialType, item.SubType),
            IsOptional = item.IsOptional,
            MustBeVerified = item.MustBeVerified,
            MustBeValidThroughAssignmentEnd = item.MustBeValidThroughAssignmentEnd,
            Notes = item.Notes,
            Gap = result.Gap,
            MatchNote = Compact.Utilities.CompactRules.MatchNote(result.Match, facilityState),
            CredentialId = result.Match?.Id,
            CredentialNumber = result.Match?.Number,
            CredentialStatus = result.Match?.Status,
            CredentialExpiryDate = result.Match?.ExpiryDate?.ToLocalDate(),
            GapText = result.Gap is { } gap ? AssignmentRules.Describe(gap, AssignmentRules.NameOf(item.CredentialType, item.SubType), lapsesOn) : null,
        };
}
