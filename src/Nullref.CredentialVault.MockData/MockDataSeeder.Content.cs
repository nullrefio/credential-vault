namespace Nullref.CredentialVault.MockData;

/// <summary>Static lists the seeder draws from. All names, boards and addresses are fictional.</summary>
public static partial class MockDataSeeder
{
    private static readonly string[] _brandNames =
    [
        "Northwind Locums",
        "Harbor Nursing",
        "Summit Allied Health",
        "Prairie Rural Health",
        "Cedar Telehealth",
    ];

    private static readonly string[] _firstNames =
    [
        "Avery", "Blake", "Cameron", "Dana", "Elliot", "Farah", "Gabriel", "Hana", "Isaac", "Jordan",
        "Kiran", "Leila", "Marcus", "Nadia", "Omar", "Priya", "Quinn", "Rafael", "Sofia", "Tariq",
        "Uma", "Victor", "Wren", "Ximena", "Yusuf", "Zara", "Amara", "Bruno", "Celia", "Dmitri",
        "Esme", "Felix", "Greta", "Hugo", "Imani", "Jonas", "Keiko", "Lorenzo", "Mira", "Nikolai",
        "Odette", "Pablo", "Rhea", "Soren", "Talia", "Ulrich", "Vera", "Wesley", "Yara", "Zane",
    ];

    private static readonly string[] _lastNames =
    [
        "Abbott", "Banerjee", "Castellano", "Donovan", "Eriksen", "Fontaine", "Garrido", "Hashemi", "Ingram", "Jovanovic",
        "Kowalski", "Lindqvist", "Mbeki", "Nakamura", "Okafor", "Petrov", "Quigley", "Ramanathan", "Sandoval", "Thorne",
        "Underhill", "Valdez", "Whitaker", "Xiong", "Yilmaz", "Zielinski", "Ashford", "Brennan", "Cordova", "Delacroix",
        "Ellison", "Fairbanks", "Goldberg", "Hargrove", "Iverson", "Jaffe", "Kessler", "Lombardi", "Montague", "Novak",
        "Oyelaran", "Pemberton", "Rasmussen", "Salazar", "Tennant", "Vasquez", "Winslow", "Yamamoto", "Zeller", "Calloway",
    ];

    /// <summary>Profession and the share of the roster it makes up (cumulative, ascending).</summary>
    private static readonly (string Name, double CumulativeShare)[] _professions =
    [
        ("Physician", 0.45),
        ("Nurse Practitioner", 0.65),
        ("Physician Assistant", 0.78),
        ("Registered Nurse", 0.92),
        ("CRNA", 1.00),
    ];

    /// <summary>States licenses are issued in: abbreviation and name.</summary>
    private static readonly (string Code, string Name)[] _states =
    [
        ("TX", "Texas"), ("CA", "California"), ("FL", "Florida"), ("NY", "New York"), ("IL", "Illinois"), ("PA", "Pennsylvania"),
        ("OH", "Ohio"), ("GA", "Georgia"), ("NC", "North Carolina"), ("MI", "Michigan"), ("AZ", "Arizona"), ("WA", "Washington"),
        ("CO", "Colorado"), ("MN", "Minnesota"), ("TN", "Tennessee"), ("MT", "Montana"),
    ];

    private static readonly string[] _boards =
    [
        "American Board of Internal Medicine", "American Board of Family Medicine", "American Board of Surgery",
        "American Board of Emergency Medicine", "American Board of Anesthesiology", "American Board of Pediatrics",
        "American Board of Psychiatry and Neurology", "American Board of Radiology",
    ];

    private static readonly string[] _lifeSupportBodies = ["American Heart Association", "American Red Cross", "Health & Safety Institute"];

    private static readonly string[] _refereeFirst = ["Alan", "Beatrice", "Conrad", "Dolores", "Edmund", "Fiona", "Gordon", "Helena", "Ivan", "Judith"];
    private static readonly string[] _refereeLast = ["Archer", "Bellamy", "Crowe", "Dunmore", "Eastwood", "Farrow", "Gresham", "Holloway", "Ironside", "Jessop"];
    private static readonly string[] _relationships = ["Direct supervisor", "Medical director", "Charge nurse", "Peer clinician", "Program director"];
    private static readonly string[] _durations = ["Under a year", "1 to 2 years", "3 to 5 years", "More than 5 years"];

    private static readonly string[] _positiveComments =
    [
        "Reliable, careful and well liked by the whole team. I would work with them again without hesitation.",
        "Strong clinical judgement and excellent documentation. Patients consistently spoke well of them.",
        "Always prepared, easy to schedule, and calm under pressure.",
    ];

    private static readonly string[] _recipients =
    [
        "Riverbend Regional Medical Center", "Lakeshore Community Hospital", "Mesa Verde Health System",
        "Coastal Pines Clinic", "Alder Creek Surgical Associates", "Foothill Urgent Care Group",
    ];
}
