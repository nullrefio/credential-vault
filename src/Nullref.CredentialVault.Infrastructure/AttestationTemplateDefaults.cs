namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The competency and policy statements an agency starts with. A clinician reads one and signs it; a facility's requirement line can ask for it by name.
/// The wording is general and must be reviewed against the agency's own policies before real use; an Admin edits it.
/// </summary>
public static class AttestationTemplateDefaults
{
    public sealed record Template(string Name, string Body, int? ValidityMonths);

    public static readonly IReadOnlyList<Template> All =
    [
        new("HIPAA privacy and security",
            "I understand that I must protect the privacy and security of patient health information. I will access it only when my assignment requires it, share it only with people who need it to provide care, "
            + "keep my passwords private and never share them, report a suspected breach to my agency and the facility at once, and not take patient information off site or post it anywhere, including social media. "
            + "I understand that a violation can lead to the end of my assignment and to legal penalties.", 12),
        new("OSHA bloodborne pathogens",
            "I have read and understand the agency's exposure control plan. I know how bloodborne pathogens such as hepatitis B, hepatitis C and HIV are transmitted, and I will treat all blood and body fluids as infectious. "
            + "I will use standard precautions and the protective equipment provided, dispose of sharps in the containers provided, and report any exposure incident immediately so that I can receive follow-up care. "
            + "I know I may be offered the hepatitis B vaccine.", 12),
        new("Fire and electrical safety",
            "I understand the facility's fire safety plan. I know to find the nearest exits, alarms and extinguishers on arrival, and to remember RACE (rescue, alarm, contain, extinguish) and PASS (pull, aim, squeeze, sweep). "
            + "I will not use damaged electrical equipment, will report any I find, and will keep exits and corridors clear.", 12),
        new("Facility orientation",
            "I have completed the orientation the facility gave me for my unit. I know where to find the policies and procedures, the emergency codes and what each means, "
            + "how to reach my charge nurse or supervisor, how to call for help, and where supplies and equipment are kept. I will ask when I am unsure.", null),
        new("Code of conduct",
            "I will act with honesty and respect toward patients, families, facility staff and my agency. I will practice within my license and scope, keep to my agreed schedule or give notice early, "
            + "avoid conflicts of interest, accept no gifts of value from patients, and report concerns about safety or ethics to my agency without fear of retaliation.", 12),
    ];
}
