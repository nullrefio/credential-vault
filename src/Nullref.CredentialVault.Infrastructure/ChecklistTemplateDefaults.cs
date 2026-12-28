namespace Nullref.CredentialVault.Infrastructure;

/// <summary>
/// The skills checklists an agency starts with: Med/Surg, ICU, ED, L&amp;D, OR and Tele nurses, physical therapy and respiratory therapy. Each lists the skills a facility
/// asks a clinician to rate themselves on, 1 (no experience) to 4 (proficient). They are starting content only: an Admin edits a copy, which becomes the next version.
/// </summary>
public static class ChecklistTemplateDefaults
{
    public sealed record Section(string Title, IReadOnlyList<string> Items);

    public sealed record Template(string Name, string Profession, string? Specialty, IReadOnlyList<Section> Sections);

    private const string Nurse = "Registered Nurse";

    private static readonly Section NurseAssessment = new("Assessment and monitoring",
        ["Head-to-toe and focused assessments", "Vital signs and early warning scores", "Pain assessment and reassessment", "Neurological checks", "Telemetry and rhythm recognition", "Sepsis screening"]);

    private static readonly Section NurseMedications = new("Medication administration",
        ["Oral, subcutaneous and intramuscular medications", "IV push and IV piggyback medications", "Insulin and high-alert medications", "Blood and blood product administration", "Titrating continuous infusions", "Medication reconciliation"]);

    private static readonly Section NurseProcedures = new("Procedures and lines",
        ["Peripheral IV insertion", "Central line care and dressing changes", "Foley catheter insertion and care", "Wound and ostomy care", "Nasogastric tube insertion and feeding", "Specimen collection"]);

    private static readonly Section NurseCommunication = new("Documentation and communication",
        ["Electronic health record charting", "Handoff and shift report", "Patient and family education", "Rapid response and code participation", "Discharge planning"]);

    private static Template RegisteredNurse(string name, string specialty, Section specific)
        => new(name, Nurse, specialty, [NurseAssessment, NurseMedications, NurseProcedures, specific, NurseCommunication]);

    public static readonly IReadOnlyList<Template> All =
    [
        RegisteredNurse("Med/Surg RN", "Medical-Surgical", new("Medical-surgical care", ["Post-operative care and pain control", "Chest tube care", "Diabetes management", "Fall and pressure injury prevention", "Isolation precautions", "Tracheostomy care"])),
        RegisteredNurse("ICU RN", "Intensive care", new("Critical care", ["Mechanical ventilation and weaning", "Arterial line and hemodynamic monitoring", "Vasoactive drips and titration", "CRRT and dialysis", "Targeted temperature management", "Intra-aortic balloon pump and ECMO care", "Sedation and delirium protocols"])),
        RegisteredNurse("ED RN", "Emergency", new("Emergency care", ["Triage (ESI)", "Trauma resuscitation", "Stroke and STEMI pathways", "Procedural sedation assistance", "Pediatric emergencies", "Behavioral health emergencies", "Sexual assault and abuse protocols"])),
        RegisteredNurse("L&D RN", "Labor and delivery", new("Labor and delivery", ["Fetal heart rate monitoring and interpretation", "Induction and augmentation of labor", "Epidural care", "Postpartum hemorrhage management", "Neonatal resuscitation", "Cesarean section recovery", "Magnesium sulfate administration"])),
        RegisteredNurse("OR RN", "Perioperative", new("Perioperative care", ["Circulating", "Scrubbing", "Surgical counts and the time-out", "Positioning and pressure protection", "Sterile technique and instrument handling", "Robotic and laparoscopic procedures", "Specimen handling in the OR"])),
        RegisteredNurse("Tele RN", "Telemetry", new("Cardiac and telemetry care", ["12-lead ECG acquisition and reading", "Arrhythmia recognition and response", "Cardioversion assistance", "Heparin and amiodarone infusions", "Pacemaker and ICD care", "Cardiac catheterization recovery"])),
        new("Physical Therapist", "Physical Therapist", null,
        [
            new("Evaluation", ["Musculoskeletal evaluation", "Neurological evaluation", "Gait and balance assessment", "Standardized outcome measures", "Cardiopulmonary screening"]),
            new("Treatment", ["Therapeutic exercise programs", "Manual therapy", "Transfer and mobility training", "Wound care and modalities", "Amputee and prosthetic training", "Vestibular rehabilitation"]),
            new("Documentation and care coordination", ["Plan of care and goals", "Daily notes and progress reports", "Discharge recommendations and equipment", "Family and caregiver education"]),
        ]),
        new("Respiratory Therapist", "Respiratory Therapist", null,
        [
            new("Airway and ventilation", ["Invasive ventilator setup and management", "Non-invasive ventilation (BiPAP, CPAP)", "Ventilator weaning and extubation", "Airway suctioning and tracheostomy care", "High-flow oxygen therapy", "Intubation assistance"]),
            new("Diagnostics and therapy", ["Arterial blood gas sampling and interpretation", "Pulmonary function testing", "Aerosol and bronchodilator therapy", "Chest physiotherapy and airway clearance", "Capnography and oximetry"]),
            new("Critical situations", ["Code and rapid response participation", "Neonatal and pediatric respiratory care", "Patient transport on a ventilator", "Equipment cleaning and safety checks"]),
        ]),
    ];
}
