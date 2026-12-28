namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The Nurse Licensure Compact (NLC) member list as published at nursecompact.com (<c>files/NLC_Map.pdf</c>), read on 2026-10-27 and recorded in
/// <c>docs/sources.md</c>. Seeded once into <c>compact_jurisdiction</c>; after that the table is the truth and an Admin corrects it. A state not
/// listed is not a member.
/// </summary>
public static class CompactJurisdictionDefaults
{
    public sealed record Row(string StateCode, bool Implemented, DateTime? Effective);

    public static readonly DateTime VerifiedOn = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

    private static Row Live(string state, int year, int month, int day) => new(state, true, new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc));

    private static Row Original(string state) => Live(state, 2018, 1, 19);

    public static readonly IReadOnlyList<Row> All =
    [
        Live("AL", 2020, 1, 1), Original("AZ"), Original("AR"), Original("CO"), Live("CT", 2025, 10, 1), Original("DE"), Original("FL"), Original("GA"),
        new("GU", false, null), Original("ID"), Live("IN", 2020, 7, 1), Original("IA"), Live("KS", 2019, 7, 1), Original("KY"), Live("LA", 2019, 7, 1),
        Original("ME"), Original("MD"), new("MA", false, null), Original("MS"), Original("MO"), Original("MT"), Original("NE"), Original("NH"),
        Live("NJ", 2021, 11, 15), Original("NM"), Original("NC"), Original("ND"), Live("OH", 2023, 1, 1), Original("OK"), Live("PA", 2025, 7, 7),
        Live("RI", 2024, 1, 8), Original("SC"), Original("SD"), Original("TN"), Original("TX"), Original("UT"), Live("VT", 2022, 2, 1), Original("VA"),
        new("VI", false, null), Live("WA", 2024, 1, 31), Original("WV"), Original("WI"), Original("WY"),
    ];

    /// <summary>The states whose compact license is honoured today.</summary>
    public static IReadOnlySet<string> ImplementedStates { get; } = All.Where(x => x.Implemented).Select(x => x.StateCode).ToHashSet();
}
