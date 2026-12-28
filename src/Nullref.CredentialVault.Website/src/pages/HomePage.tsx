import { Link } from 'react-router-dom'
import { Seal } from '../components/Seal'
import { SiteFooter } from '../components/SiteFooter'
import { CredentialStatusBadge, StatusBadge } from '../components/StatusBadge'
import { ALERT_TYPE, EXCLUSION_OUTCOME, type StatusDisplay } from '../lib/status'
import { DEMO_MODE } from '../lib/demo'
import { ThemeToggle } from '../components/ThemeToggle'
import { DemoVideo } from '../components/DemoVideo'
import './home.css'

/**
 * The public front door (`/`, signed-out visitors only; a signed-in user is sent to their own home by `App`). It is written for
 * people deciding whether this is worth building: what problem it removes, how it works, what it will and will not claim, and
 * where it stands today. Every name and figure in the illustrations is invented demo data, and the page says so.
 */

const DEMO_LINK = DEMO_MODE ? '/login?demo=admin' : '/login'

const PACKET_VIEWED: StatusDisplay = { label: 'Packet viewed', tone: 'info', glyph: '→' }

function SamplePacket() {
  return (
    <figure className="hv-packet" aria-label="Illustration of a credential packet as a hospital sees it">
      <div className="hv-packet-head">
        <Seal size={34} />
        <div>
          <strong>Credential packet</strong>
          <span>Shared with Riverside Medical Center</span>
        </div>
      </div>
      <div className="hv-packet-person">
        <span className="avatar" aria-hidden="true">
          DR
        </span>
        <div>
          <p className="hv-packet-name">Dana Reyes, RN</p>
          <span className="muted small">Registered nurse, medical-surgical</span>
        </div>
      </div>
      <p className="standing tone-good">
        <span aria-hidden="true">{'✓'}</span> Cleared to place <span className="hv-standing-note">&middot; 1 item expiring soon</span>
      </p>
      <ul className="hv-packet-rows">
        <li>
          <div>
            <b>Texas RN license</b>
            <span>Checked against board data this morning</span>
          </div>
          <CredentialStatusBadge status="Verified" />
        </li>
        <li>
          <div>
            <b>California RN license</b>
            <span>Expires in 28 days. Renewal requested.</span>
          </div>
          <CredentialStatusBadge status="Expiring" />
        </li>
        <li>
          <div>
            <b>Basic life support</b>
            <span>Certificate on file, checked by a credentialer</span>
          </div>
          <CredentialStatusBadge status="Verified" />
        </li>
        <li>
          <div>
            <b>Federal and state exclusion lists</b>
            <span>Screened today</span>
          </div>
          <StatusBadge display={EXCLUSION_OUTCOME.Clear} />
        </li>
      </ul>
      <p className="hv-packet-foot small muted">Live status &middot; no account needed &middot; every view is logged &middot; revocable at any time</p>
      <figcaption className="hv-caption">Illustration. Invented demo data.</figcaption>
    </figure>
  )
}

const FEED: { who: string; what: string; when: string; display: StatusDisplay }[] = [
  { who: 'Marcus Webb, RT', what: 'Matched on a federal exclusion list', when: 'Today, 06:10', display: ALERT_TYPE.ExclusionHit },
  { who: 'Priya Nair, PT', what: 'Physical therapy license in Texas', when: 'Today, 02:00', display: ALERT_TYPE.Expiring7Days },
  { who: 'Dana Reyes, RN', what: 'Registered nurse license in California', when: 'Yesterday, 02:00', display: ALERT_TYPE.Expiring30Days },
  { who: 'Elena Fischer, NP', what: 'Nurse practitioner license in Washington', when: 'Mon, 14:40', display: ALERT_TYPE.LicenseStatusChanged },
  { who: 'Dana Reyes, RN', what: 'Riverside Medical Center opened the packet', when: 'Mon, 09:12', display: PACKET_VIEWED },
]

/** A weekly sparkline drawn from invented figures, so the owner's view has something to look at. Decorative: the tiles carry the numbers. */
function InsightsIllustration() {
  const points = Array.from({ length: 26 }, (_, i) => 61 + (82 - 61) * (i / 25) + Math.sin(i * 1.7) * 1.6)
  const path = points.map((v, i) => `${i === 0 ? 'M' : 'L'}${(i * 8.4).toFixed(1)} ${(60 - (v - 55) * 1.9).toFixed(1)}`).join(' ')
  return (
    <figure className="hv-insights" aria-label="Illustration of the owner's view">
      <div className="tiles">
        <div className="tile">
          <div className="value tone-text-good">82%</div>
          <div className="label">of placements ready to work</div>
        </div>
        <div className="tile">
          <div className="value tone-text-warn">$120,400</div>
          <div className="label">of billing at risk this month</div>
        </div>
        <div className="tile">
          <div className="value">6.2 days</div>
          <div className="label">median time to clear</div>
        </div>
      </div>
      <svg viewBox="0 0 210 66" role="img" aria-label="Ready to work, weekly over six months, rising" className="hv-spark">
        <path d={path} fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round" strokeLinecap="round" />
      </svg>
      <figcaption className="hv-caption">Illustration. Invented demo data.</figcaption>
    </figure>
  )
}

const FEATURES: { id: string; title: string; lede: string; points: string[] }[] = [
  {
    id: 'facilities',
    title: 'Ready for every facility',
    lede: 'Each facility says what it needs. Each placement shows what is still missing.',
    points: [
      'Requirement sets per facility, unit and profession: licenses, certifications, health records, screenings and signed forms.',
      'An assignment shows Ready, At risk or Not ready, names every gap and says which credential would close it.',
      'Multistate nurse licenses are recognized where the facility accepts them.',
      'When everything is on file, submit the packet straight to the facility\u2019s vendor management system and follow its answer.',
    ],
  },
  {
    id: 'health',
    title: 'Health records and screenings',
    lede: 'Immunizations, TB tests and physicals sit beside licenses, with the rules for when each one lapses.',
    points: [
      'Background checks and drug screens are ordered from the clinician\u2019s page, after the clinician has signed the disclosure.',
      'Only the outcome and the dates are kept. A result that needs a person\u2019s judgment raises an alert; nothing is rejected automatically.',
      'Health records are visible only to the roles that need them, and every view is logged.',
    ],
  },
  {
    id: 'checklists',
    title: 'Skills checklists and e-signature',
    lede: 'Clinicians complete their skills checklist and policy attestations online and sign them.',
    points: [
      'Checklists by profession and specialty; the clinician rates each skill and signs, and a credentialer reviews it.',
      'Signed checklists go on file as credentials and appear in the packet.',
      'Policy attestations come due again when the wording changes.',
    ],
  },
  {
    id: 'reminders',
    title: 'Reminders that go out on their own',
    lede: 'Renewal reminders and requests for missing items go out by email and text.',
    points: [
      'Text messages go only to clinicians who opted in, with their consent recorded.',
      'Every message has a status: queued, sent, delivered, or bounced, and the history stays on the clinician\u2019s page.',
      'Templates are editable by an admin.',
    ],
  },
  {
    id: 'stack',
    title: 'Works with your stack',
    lede: 'Credential Vault fits next to the systems you already run.',
    points: [
      'HireHub: each clinician\u2019s standing is kept current on their candidate.',
      'Job boards: partner access to a clinician\u2019s standing and a \u201CVerified by Credential Vault\u201D badge.',
      'Nursys: nurse licenses confirmed in every state and watched for discipline.',
      'Your vendor management system: submit a ready packet and see the facility\u2019s answer.',
    ],
  },
  {
    id: 'audit',
    title: 'Audit ready',
    lede: 'Built for Joint Commission and facility audits: what you can show, when they ask.',
    points: [
      'Compliance reports by facility and date, as PDF or CSV.',
      'A clinician\u2019s file as it stood on any date, with who changed what.',
      'A packet PDF with a verification certificate for every item.',
    ],
  },
]

const STEPS = [
  {
    title: 'Collect',
    body: 'One record per clinician. Enter an NPI and the name, profession and listed licenses fill in. Clinicians upload their own renewals and see what is missing.',
  },
  {
    title: 'Verify',
    body: 'Licenses are checked at the source wherever a public feed exists. Everywhere else a credentialer checks the board site and attaches the evidence. Nothing is marked Verified without a check behind it.',
  },
  {
    title: 'Watch',
    body: 'Alerts go out 90, 60, 30 and 7 days before anything expires. A standing watch on federal and state exclusion lists and license changes re-checks only the clinicians affected.',
  },
  {
    title: 'Share',
    body: 'Send a hospital one private link to the credentials it needs. It shows the current truth, expires in 30 days, logs every view, and can be revoked in a click.',
  },
]

const TRUST = [
  { title: 'It never guesses', body: 'A license it cannot find goes to a person, never to "failed". A name-only match on an exclusion list is never confirmed automatically.' },
  { title: 'Evidence on every check', body: 'Each verification records who checked, when, against which source, and keeps the screenshot or PDF that proves it.' },
  { title: 'Hospitals see only what was shared', body: 'A packet carries the credentials chosen for it and nothing else: no internal notes, no extra license numbers.' },
  { title: 'Sensitive data stays out', body: 'Social Security numbers and dates of birth are never stored. Staff work under roles, from read-only viewer to admin, and clinicians see only their own record.' },
]

export default function HomePage() {
  return (
    <div className="hv">
      <a className="skip-link" href="#main">
        Skip to content
      </a>
      <header className="hv-top">
        <Link to="/" className="brand">
          <Seal size={28} />
          Credential Vault
        </Link>
        <nav aria-label="Page sections" className="hv-nav">
          <a href="#owners">For owners</a>
          <a href="#problem">The problem</a>
          <a href="#how">How it works</a>
          <Link to="/features">All features</Link>
          <a href="#trust">Why trust it</a>
          <a href="#status">Where it stands</a>
        </nav>
        <span className="spacer" />
        <ThemeToggle className="hv-theme" />
        <Link to="/login" className="btn primary small">
          Sign in
        </Link>
      </header>

      <main id="main">
        <section className="hv-hero" aria-labelledby="hero-title">
          <Seal size={520} className="hv-watermark" />
          <div className="hv-wrap hv-hero-grid">
            <div className="hv-hero-copy">
              <p className="hv-eyebrow">Clinician credentialing, kept current</p>
              <h1 id="hero-title">Know every clinician is cleared to work. Every day, not just at onboarding.</h1>
              <p className="hv-lede">
                Credential Vault checks licenses and certifications against their sources, watches them for expiry and exclusions, and
                gives each hospital one live link instead of a folder of PDFs.
              </p>
              <p className="hv-lede">From offer to first shift, with every license, record and signature in one place.</p>
              <div className="row hv-cta-row">
                <Link to={DEMO_LINK} className="btn primary">
                  Open the live demo
                </Link>
                <a href="#how" className="btn hv-ghost">
                  See how it works
                </a>
                <Link to="/roi" className="btn hv-ghost">
                  See what faster clearance is worth
                </Link>
              </div>
            </div>
            <SamplePacket />
          </div>
        </section>

        <section className="hv-wrap" aria-label="The demo dataset">
          <div className="tiles hv-ledger">
            <div className="tile">
              <div className="value">200</div>
              <div className="label">clinicians across five brands</div>
            </div>
            <div className="tile">
              <div className="value tone-text-warn">36</div>
              <div className="label">credentials expiring within 30 days</div>
            </div>
            <div className="tile">
              <div className="value tone-text-bad">3</div>
              <div className="label">clinicians on an exclusion list</div>
            </div>
            <div className="tile">
              <div className="value">5</div>
              <div className="label">sent to a person for a manual check</div>
            </div>
          </div>
          <p className="hv-note small muted">What the demo dataset contains, and what the dashboard picks out of it for the team on day one.</p>
        </section>

        <section id="owners" className="hv-wrap hv-block hv-split" aria-labelledby="owners-title">
          <div>
            <h2 id="owners-title" className="hv-h2">
              For owners and executives
            </h2>
            <p>One page that answers the questions you ask on Monday morning.</p>
            <ul className="hv-points">
              <li>
                <b>Ready to work:</b> how many placements are cleared, and which ones will not be by their start date.
              </li>
              <li>
                <b>Revenue at risk:</b> the billing sitting behind placements that are not ready, listed by clinician and facility.
              </li>
              <li>
                <b>Time to clear:</b> how long a new clinician takes to get cleared, and whether it is getting better.
              </li>
            </ul>
            <p>
              <Link to="/roi">Put your own numbers into the calculator</Link>
            </p>
          </div>
          <InsightsIllustration />
        </section>

        <section id="problem" className="hv-wrap hv-block" aria-labelledby="problem-title">
          <h2 id="problem-title" className="hv-h2">
            Credentialing fails quietly
          </h2>
          <p className="hv-intro">
            A placement is only as good as the paperwork behind it, and paperwork goes stale without telling anyone.
          </p>
          <div className="hv-grid3">
            <article className="card">
              <h3>Licenses expire without a sound</h3>
              <p>A clinician is cleared in March and the license lapses in June. Nobody looks again until a hospital asks.</p>
            </article>
            <article className="card">
              <h3>Clearance goes stale</h3>
              <p>A clinician can land on an exclusion list after being cleared. A one-time check at onboarding never sees it.</p>
            </article>
            <article className="card">
              <h3>Proof is a folder of PDFs</h3>
              <p>When a hospital asks whether someone is good to go, a person re-checks by hand and emails attachments that are out of date on arrival.</p>
            </article>
          </div>
        </section>

        <section id="how" className="hv-band" aria-labelledby="how-title">
          <div className="hv-wrap hv-block">
            <h2 id="how-title" className="hv-h2">
              From scattered documents to one live record
            </h2>
            <p className="hv-intro">Four steps, and the system does the repeating.</p>
            <ol className="hv-steps">
              {STEPS.map((step, i) => (
                <li key={step.title}>
                  <span className="hv-num" aria-hidden="true">
                    {i + 1}
                  </span>
                  <h3>{step.title}</h3>
                  <p>{step.body}</p>
                </li>
              ))}
            </ol>
          </div>
        </section>

        <section id="features" className="hv-wrap hv-block" aria-labelledby="features-title">
          <h2 id="features-title" className="hv-h2">
            Everything between the offer and the first shift
          </h2>
          <p className="hv-intro">
            Beyond licenses: the records, forms and messages a placement needs. <Link to="/features">See every feature, one line each</Link>.
          </p>
          <div className="hv-grid3 hv-grid3-fixed">
            {FEATURES.map((f) => (
              <article key={f.id} id={f.id} className="card">
                <h3>{f.title}</h3>
                <p>{f.lede}</p>
                <ul className="hv-points">
                  {f.points.map((point) => (
                    <li key={point}>{point}</li>
                  ))}
                </ul>
              </article>
            ))}
          </div>
        </section>

        <section className="hv-wrap hv-block hv-split" aria-labelledby="feed-title">
          <div>
            <h2 id="feed-title" className="hv-h2">
              Problems find you, not the other way round
            </h2>
            <p>
              Each issue raises one alert, once, in a list the whole team can see. The day starts from what needs attention instead of a search for it.
            </p>
            <ul className="hv-points">
              <li>Expiry sweeps run daily; exclusion and license changes are picked up from a change feed.</li>
              <li>An exclusion hit or a changed license triggers a re-check of that clinician only.</li>
              <li>Clinicians see what is expiring or missing on their own page, with a place to upload the renewal.</li>
            </ul>
          </div>
          <figure className="hv-feed" aria-label="Illustration of the alert list">
            <ul className="plain-list">
              {FEED.map((item) => (
                <li key={item.who + item.when}>
                  <div className="row between">
                    <StatusBadge display={item.display} />
                    <span className="muted small nowrap">{item.when}</span>
                  </div>
                  <div className="hv-feed-who">
                    <b>{item.who}</b>
                    <span className="muted small">{item.what}</span>
                  </div>
                </li>
              ))}
            </ul>
            <figcaption className="hv-caption">Illustration. Invented demo data.</figcaption>
          </figure>
        </section>

        <section id="trust" className="hv-band" aria-labelledby="trust-title">
          <div className="hv-wrap hv-block">
            <h2 id="trust-title" className="hv-h2">
              Built so a hospital can rely on it
            </h2>
            <p className="hv-intro">A credentialing tool is only useful if it is honest about what it knows.</p>
            <div className="hv-grid2">
              {TRUST.map((item) => (
                <article key={item.title} className="hv-trust">
                  <h3>{item.title}</h3>
                  <p>{item.body}</p>
                </article>
              ))}
            </div>
          </div>
        </section>

        <section id="status" className="hv-wrap hv-block" aria-labelledby="status-title">
          <h2 id="status-title" className="hv-h2">
            Where it stands today
          </h2>
          <p className="hv-intro">What is automated now, what a person still does, and what comes next.</p>
          <div className="hv-grid3">
            <article className="card hv-stage">
              <span className="badge tone-good">
                <span className="glyph" aria-hidden="true">
                  {'✓'}
                </span>
                Automated in the proof of concept
              </span>
              <ul>
                <li>Exclusion screening against federal (OIG, SAM.gov) and state Medicaid lists</li>
                <li>State-board license lookups where a source is connected, starting with Texas and California</li>
                <li>Nurse licenses in every state, confirmed through Nursys and watched for discipline</li>
                <li>Multistate (compact) licenses recognized where a facility accepts them</li>
                <li>Expiry alerts and change monitoring</li>
                <li>Shareable, revocable, fully logged packets</li>
                <li>Assignments, facility requirements and an owner\u2019s view of readiness and revenue at risk</li>
                <li>Reminders by email and text, signed checklists and attestations, audit reports</li>
              </ul>
            </article>
            <article className="card hv-stage">
              <span className="badge tone-info">
                <span className="glyph" aria-hidden="true">
                  {'…'}
                </span>
                Done by a person, with evidence
              </span>
              <ul>
                <li>Licenses in states with no connected source</li>
                <li>Clinicians without an NPI, for exclusion checks</li>
                <li>Reference verification</li>
                <li>Anything a document reader could not read with confidence: it fills in what it can and a person confirms it</li>
              </ul>
              <p className="small muted">Each manual step is a known gap, tied to the automated source that would replace it.</p>
            </article>
            <article className="card hv-stage">
              <span className="badge tone-neutral">
                <span className="glyph" aria-hidden="true">
                  {'○'}
                </span>
                Planned
              </span>
              <ul>
                <li>Paid primary sources such as NPDB, FSMB and ABMS</li>
                <li>The standing badge on HireHub and the job board profile pages, which those products add on their side</li>
              </ul>
            </article>
          </div>
        </section>

        <section id="video" className="hv-band" aria-labelledby="video-title">
          <div className="hv-wrap hv-block">
            <h2 id="video-title" className="hv-h2">
              Watch a credentialing day, start to finish
            </h2>
            <p className="hv-intro">A narrated walkthrough of every screen: verifying a license, working the alerts and sharing a packet.</p>
            <DemoVideo />
          </div>
        </section>

        <section className="hv-cta" aria-labelledby="cta-title">
          <div className="hv-wrap">
            <h2 id="cta-title">See it with the demo data</h2>
            <p>One click signs you in as an admin, with a short guide that walks you through verifying a license, working the alerts and sharing a packet. Or choose a role, such as a clinician.</p>
            <div className="row hv-cta-row">
              <Link to={DEMO_LINK} className="btn primary">
                Open the live demo
              </Link>
              {DEMO_MODE ? (
                <Link to="/login" className="btn hv-ghost">
                  Choose a role
                </Link>
              ) : null}
            </div>
          </div>
        </section>
      </main>

      <SiteFooter />
    </div>
  )
}
