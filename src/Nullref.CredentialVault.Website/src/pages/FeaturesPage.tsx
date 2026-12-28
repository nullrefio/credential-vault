import { Link } from 'react-router-dom'
import { DEMO_MODE } from '../lib/demo'

/** One short line per capability, grouped the way a person doing the work would look for them. Everything here is built and works in the demo. */
const GROUPS: { id: string; title: string; items: { name: string; text: string }[] }[] = [
  {
    id: 'records',
    title: 'Records and verification',
    items: [
      { name: 'One record per clinician', text: 'Licenses, certifications, immunizations, tests and documents in one place, each with issuer, number and dates.' },
      { name: 'Verification with evidence', text: 'A credentialer records the result of each check and attaches the proof. Nothing is marked verified without it.' },
      { name: 'Automatic lookups where a source exists', text: 'Public registry lookups run on their own where a source is available; everywhere else a person checks.' },
      { name: 'Nurse license monitoring', text: 'Nurse licenses confirmed in every state and watched for discipline, with multistate (compact) licenses recognized.' },
      { name: 'Exclusion checks', text: 'Exclusion lists checked on a schedule, with name-only matches left for a person to confirm.' },
      { name: 'Reading uploaded documents', text: 'Upload a card or certificate and the fields are filled in for the clinician to check. A reading is never treated as verified.' },
      { name: 'References', text: 'Reference requests by email, answered on a private page, then marked verified by staff.' },
    ],
  },
  {
    id: 'watching',
    title: 'Watching and alerts',
    items: [
      { name: 'Expiry alerts', text: 'Alerts at 90, 60, 30 and 7 days before anything expires, and when a check turns up a problem.' },
      { name: 'Work queues', text: 'A verification queue and an alert list that show what needs a person today.' },
      { name: 'Reminders by email and text', text: 'Renewal reminders and requests for missing items, with consent recorded and a delivery status on every message.' },
      { name: 'Message templates', text: 'Admins edit the wording of every message the system sends.' },
    ],
  },
  {
    id: 'placements',
    title: 'Facilities and placements',
    items: [
      { name: 'Facility requirements', text: 'Requirement sets per facility, unit and profession, with a library to start from.' },
      { name: 'Assignments and readiness', text: 'Each placement shows Ready, At risk or Not ready, names every gap and says which credential would close it.' },
      { name: 'Request missing items', text: 'One click asks the clinician for what is missing, by email and text.' },
      { name: 'Vendor management system submission', text: 'Submit a ready packet to the facility’s system and follow its answer, including requests for more information.' },
      { name: 'Compliance reports', text: 'Readiness and expiry reports by facility and date, as PDF or CSV.' },
    ],
  },
  {
    id: 'health',
    title: 'Health, screening and forms',
    items: [
      { name: 'Health records', text: 'Immunizations, TB tests, physicals and fit tests with the rules for when each one lapses. Visible only to the roles that need them, and every view is logged.' },
      { name: 'Background checks and drug screens', text: 'Ordered from the clinician’s page after the clinician signs the disclosure. Only the outcome and dates are kept.' },
      { name: 'Skills checklists', text: 'Checklists by profession and specialty that the clinician completes and signs and a credentialer reviews.' },
      { name: 'Policy attestations', text: 'Statements the clinician signs, due again when the wording changes.' },
      { name: 'E-signature', text: 'A typed name, a time stamp and an optional drawn mark, kept as an append-only record.' },
    ],
  },
  {
    id: 'sharing',
    title: 'Sharing and audit',
    items: [
      { name: 'Packet links', text: 'Pick the verified items, name the recipient, and share a link that expires and can be revoked at any time.' },
      { name: 'Live packet page', text: 'The facility opens the link with no account and sees current status for only what was shared.' },
      { name: 'Access log', text: 'Every view of a packet is logged.' },
      { name: 'Packet PDF', text: 'A packet PDF with a verification certificate for every item and the signed skills summary.' },
      { name: 'Audit file', text: 'A clinician’s file as it stood on any date, with who changed what, built for Joint Commission and facility audits.' },
    ],
  },
  {
    id: 'owners',
    title: 'For owners and executives',
    items: [
      { name: 'Insights', text: 'Who is ready to work, how fast people clear, and which placements are at risk, narrowed by brand and period.' },
      { name: 'Read-only executive seat', text: 'Owners see the figures and the rows behind them without being able to change anything.' },
      { name: 'ROI estimate', text: 'A calculator that turns your own numbers into an estimate of what faster clearance is worth.' },
    ],
  },
  {
    id: 'connections',
    title: 'Works with your stack',
    items: [
      { name: 'HireHub', text: 'Each clinician’s standing is kept current on their candidate.' },
      { name: 'Job boards', text: 'Partner access to a clinician’s standing and a “Verified by Credential Vault” badge.' },
      { name: 'Partner keys', text: 'Issue and revoke keys for partners, shown once and logged on every use.' },
      { name: 'Integrations screen', text: 'See what has been pushed, to whom and when, and push on demand.' },
    ],
  },
  {
    id: 'people',
    title: 'Clinicians and staff',
    items: [
      { name: 'A clinician’s own page', text: 'What is missing or expiring, upload of renewed documents, signing, and message preferences.' },
      { name: 'Staff seats and roles', text: 'Admin, Credentialer, Recruiter, Viewer and Executive seats, each seeing and doing only what the role allows.' },
      { name: 'Multiple brands', text: 'Each agency brand keeps its own clinicians and figures.' },
      { name: 'Accessible by design', text: 'Every status is a word and a symbol, never color alone, and every page is checked for accessibility in light and dark.' },
    ],
  },
]

export default function FeaturesPage() {
  return (
    <div className="features-page">
      <h1>Everything Credential Vault does</h1>
      <p>One line on each capability. The home page tells the story; this is the list.</p>
      <nav aria-label="Feature groups">
        <ul className="features-jump">
          {GROUPS.map((g) => (
            <li key={g.id}>
              <a href={`#${g.id}`}>{g.title}</a>
            </li>
          ))}
        </ul>
      </nav>
      {GROUPS.map((g) => (
        <section key={g.id} id={g.id} aria-labelledby={`${g.id}-title`} className="features-group">
          <h2 id={`${g.id}-title`}>{g.title}</h2>
          <dl className="features-list">
            {g.items.map((item) => (
              <div key={item.name}>
                <dt>{item.name}</dt>
                <dd>{item.text}</dd>
              </div>
            ))}
          </dl>
        </section>
      ))}
      <p>
        <Link to={DEMO_MODE ? '/login?demo=admin' : '/login'} className="btn primary">
          See it with the demo data
        </Link>{' '}
        <Link to="/">Back to the home page</Link>
      </p>
    </div>
  )
}
