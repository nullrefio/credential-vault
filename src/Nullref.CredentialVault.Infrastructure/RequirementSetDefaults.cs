namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The agency's library of requirement sets (Part B). A facility copies one and adjusts it; the library rows themselves are
/// seeded once by a data migration and an Admin may edit them. The lists are typical hospital asks, not any one facility's.
/// </summary>
public static class RequirementSetDefaults
{
    public sealed record Item(
        CredentialTypeConstants Type,
        string? SubType = null,
        bool Optional = false,
        bool Compact = false,
        bool MustBeVerified = true,
        bool ThroughEnd = true,
        string? Notes = null);

    public sealed record Set(string Name, string Profession, string? Unit, IReadOnlyList<Item> Items);

    private static Item License(bool compact) => new(CredentialTypeConstants.StateLicense, Compact: compact);
    private static Item Life(string kind) => new(CredentialTypeConstants.LifeSupportCertificate, kind);
    private static Item Attest(string kind) => new(CredentialTypeConstants.CompetencyAttestation, kind, ThroughEnd: false);

    private static List<Item> Health() =>
    [
        new(CredentialTypeConstants.TbTest, "TB (IGRA)", Notes: "A blood test or a skin test within the past 12 months."),
        new(CredentialTypeConstants.Immunization, "MMR", ThroughEnd: false),
        new(CredentialTypeConstants.Immunization, "Varicella", ThroughEnd: false),
        new(CredentialTypeConstants.Immunization, "Hep B", ThroughEnd: false),
        new(CredentialTypeConstants.Immunization, "Tdap", ThroughEnd: false),
        new(CredentialTypeConstants.Immunization, "Influenza"),
        new(CredentialTypeConstants.Immunization, "COVID-19", Optional: true),
    ];

    private static List<Item> Onboarding(string skills) =>
    [
        new(CredentialTypeConstants.DrugScreen, ThroughEnd: false),
        new(CredentialTypeConstants.BackgroundCheck, ThroughEnd: false),
        new(CredentialTypeConstants.SkillsChecklist, skills, ThroughEnd: false),
        Attest("HIPAA"),
        Attest("OSHA bloodborne pathogens"),
        Attest("Facility orientation"),
    ];

    private static Set Make(string name, string profession, string? unit, IEnumerable<Item> head, string skills, bool health = true)
    {
        var items = new List<Item>(head);
        if (health) items.AddRange(Health());
        items.AddRange(Onboarding(skills));
        return new Set(name, profession, unit, items);
    }

    public static IReadOnlyList<Set> All { get; } =
    [
        Make("RN – Med/Surg", "Registered Nurse", "Med/Surg", [License(true), Life("BLS")], "Med/Surg RN"),
        Make("RN – ICU", "Registered Nurse", "ICU", [License(true), Life("BLS"), Life("ACLS")], "ICU RN"),
        Make("RN – ED", "Registered Nurse", "Emergency", [License(true), Life("BLS"), Life("ACLS"), Life("PALS")], "ED RN"),
        Make("RN – L&D", "Registered Nurse", "Labor & Delivery", [License(true), Life("BLS"), Life("NRP")], "L&D RN"),
        Make("LPN", "Licensed Practical Nurse", null, [License(true), Life("BLS")], "LPN"),
        Make("CNA", "Certified Nursing Assistant", null, [License(false), Life("BLS")], "CNA"),
        Make("Respiratory therapist", "Respiratory Therapist", null, [License(false), Life("BLS"), Life("ACLS")], "Respiratory therapist"),
        Make("Physical therapist", "Physical Therapist", null, [License(false), Life("BLS")], "Physical therapist"),
        Make("Physician – Hospitalist", "Physician", "Hospital medicine",
            [License(false), new Item(CredentialTypeConstants.BoardCertification), new Item(CredentialTypeConstants.DeaRegistration), Life("BLS"), Life("ACLS")],
            "Hospitalist"),
        Make("CRNA", "Nurse Anesthetist", "Anesthesia",
            [License(true), new Item(CredentialTypeConstants.BoardCertification), new Item(CredentialTypeConstants.DeaRegistration), Life("BLS"), Life("ACLS")],
            "CRNA"),
    ];
}
