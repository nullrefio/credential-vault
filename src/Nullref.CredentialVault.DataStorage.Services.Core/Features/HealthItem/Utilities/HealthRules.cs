namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;

/// <summary>How long an item type stays valid, as the <c>health_item_type</c> row says it.</summary>
public sealed record HealthValidity(HealthValidityKindConstants Kind, int? Amount, int? SeasonMonth, int? SeasonDay);

/// <summary>
/// The rules for health and screening items, pure so a test can pin each one. A health item is an immunization, TB test, drug screen,
/// background check, fit test or physical exam.
/// </summary>
public static class HealthRules
{
    private static readonly HashSet<CredentialTypeConstants> s_types =
    [
        CredentialTypeConstants.Immunization,
        CredentialTypeConstants.TbTest,
        CredentialTypeConstants.DrugScreen,
        CredentialTypeConstants.BackgroundCheck,
        CredentialTypeConstants.FitTest,
        CredentialTypeConstants.PhysicalExam,
    ];

    public static bool IsHealthType(CredentialTypeConstants type) => s_types.Contains(type);

    /// <summary>
    /// Whether the recorded result needs a person to look at it, which flags the item. Consider and Adverse always do. A positive TB test does
    /// unless a later clearance (a clear TB record such as a chest X-ray) exists; a positive drug screen does; a negative immunization means
    /// not immune. A declination is a valid outcome here; whether a facility accepts it is decided on the requirement line.
    /// </summary>
    public static bool NeedsReview(CredentialTypeConstants type, HealthResultConstants? result, bool hasClearance)
        => result switch
        {
            HealthResultConstants.Consider or HealthResultConstants.Adverse => true,
            HealthResultConstants.Positive => type switch
            {
                CredentialTypeConstants.TbTest => !hasClearance,
                CredentialTypeConstants.DrugScreen => true,
                _ => false,
            },
            HealthResultConstants.Negative => type == CredentialTypeConstants.Immunization,
            _ => false,
        };

    /// <summary>The day an item stops being valid, given the day it was done. Null when it does not expire or the rule is not set.</summary>
    public static DateTime? ExpiryFor(HealthValidity? rule, DateTime resultDate)
    {
        if (rule is null) return null;
        var day = resultDate.Date;

        switch (rule.Kind)
        {
            case HealthValidityKindConstants.Months when rule.Amount is > 0:
                return day.AddMonths(rule.Amount.Value);
            case HealthValidityKindConstants.Days when rule.Amount is > 0:
                return day.AddDays(rule.Amount.Value);
            case HealthValidityKindConstants.SeasonEnd when rule.SeasonMonth is >= 1 and <= 12 && rule.SeasonDay is >= 1:
                var day2 = Math.Min(rule.SeasonDay.Value, DateTime.DaysInMonth(day.Year, rule.SeasonMonth.Value));
                var end = new DateTime(day.Year, rule.SeasonMonth.Value, day2, 0, 0, 0, DateTimeKind.Utc);
                return day <= end ? end : new DateTime(day.Year + 1, rule.SeasonMonth.Value, Math.Min(rule.SeasonDay.Value, DateTime.DaysInMonth(day.Year + 1, rule.SeasonMonth.Value)), 0, 0, 0, DateTimeKind.Utc);
            default:
                return null;
        }
    }
}
