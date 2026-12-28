namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The health and screening item types an agency starts with and how long each stays valid, as typical facility onboarding lists ask for them
/// (immunizations, TB, drug screen, background check, fit test, physical). These are starting values only: the agency's own facilities decide, so an
/// Admin edits the table. Seeded once and never overwritten.
/// </summary>
public static class HealthItemTypeDefaults
{
    public sealed record Row(CredentialTypeConstants Type, string SubType, HealthValidityKindConstants Kind, int? Amount, int? SeasonMonth, int? SeasonDay, bool AllowsDeclination);

    private static Row Lifetime(CredentialTypeConstants type, string name, bool declinable = false)
        => new(type, name, HealthValidityKindConstants.None, null, null, null, declinable);

    private static Row Months(CredentialTypeConstants type, string name, int months)
        => new(type, name, HealthValidityKindConstants.Months, months, null, null, false);

    public static readonly IReadOnlyList<Row> All =
    [
        Lifetime(CredentialTypeConstants.Immunization, "MMR"),
        Lifetime(CredentialTypeConstants.Immunization, "Hep B"),
        Lifetime(CredentialTypeConstants.Immunization, "Varicella"),
        Months(CredentialTypeConstants.Immunization, "Tdap", 120),
        new(CredentialTypeConstants.Immunization, "Influenza", HealthValidityKindConstants.SeasonEnd, null, 3, 31, true),
        Lifetime(CredentialTypeConstants.Immunization, "COVID-19", declinable: true),
        Months(CredentialTypeConstants.TbTest, "TB (IGRA)", 12),
        Months(CredentialTypeConstants.TbTest, "TB (skin test)", 12),
        new(CredentialTypeConstants.DrugScreen, "10-panel", HealthValidityKindConstants.Days, 30, null, null, false),
        Months(CredentialTypeConstants.BackgroundCheck, "Standard", 12),
        Months(CredentialTypeConstants.FitTest, "N95 fit test", 12),
        Months(CredentialTypeConstants.PhysicalExam, "Annual physical", 12),
    ];

    public static IReadOnlySet<CredentialTypeConstants> Types { get; } = All.Select(x => x.Type).ToHashSet();
}
