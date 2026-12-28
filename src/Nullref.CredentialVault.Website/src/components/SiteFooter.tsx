import { Link } from 'react-router-dom'
import { Seal } from './Seal'

/**
 * The public front door's footer (home page only; the app's own screens keep the short `Footer` in `Shells`). It says who the
 * product is for, what it does, and how to reach the open API, and it keeps the proof-of-concept notice every page carries.
 * Only claims what the product does today; planned work stays on the "Where it stands" section above.
 */
const AUDIENCES = [
  { who: 'Staffing and locum agencies', what: 'Keep every clinician cleared to place, and send proof in one link.' },
  { who: 'Credentialing and compliance teams', what: 'One queue for checks, evidence and alerts, with a record of who did what.' },
  { who: 'Hospitals and health systems', what: 'Open a live, private packet. No account, no PDFs to chase.' },
  { who: 'Clinicians', what: 'See what is expiring or missing and upload renewals once.' },
]

const FEATURES = [
  'License checks at the source where a feed exists',
  'Exclusion screening: OIG, SAM.gov, state Medicaid',
  'Expiry alerts at 90, 60, 30 and 7 days',
  'Shareable packets that expire and can be revoked',
  'Evidence kept for every check',
  'Reference requests and verification',
  'Staff seats with roles, from viewer to admin',
]

export function SiteFooter() {
  return (
    <footer className="hv-footer">
      <div className="hv-wrap">
        <div className="hv-footer-grid">
          <div className="hv-footer-about">
            <Link to="/" className="brand" aria-label="Credential Vault home">
              <Seal size={28} />
              Credential Vault
            </Link>
            <p>
              Clinician credentialing that stays current: licenses and certifications checked against their sources, watched for expiry and
              exclusions, and shared with hospitals as one live link.
            </p>
            <p>
              <Link to="/login" className="hv-footer-cta">
                Open the live demo
              </Link>
              {' · '}
              <Link to="/features">All features</Link>
            </p>
          </div>

          <div>
            <h2>Who it is for</h2>
            <ul className="hv-footer-audience">
              {AUDIENCES.map((item) => (
                <li key={item.who}>
                  <b>{item.who}</b>
                  <span>{item.what}</span>
                </li>
              ))}
            </ul>
          </div>

          <div>
            <h2>What it does</h2>
            <ul>
              {FEATURES.map((feature) => (
                <li key={feature}>{feature}</li>
              ))}
            </ul>
          </div>

          <div>
            <h2>For developers</h2>
            <ul>
              <li>
                <a href="/api/swagger">Open API reference</a>
              </li>
              <li>REST and JSON, bearer-token sign-in</li>
              <li>Partner endpoint: a clinician&rsquo;s standing by NPI, with an API key</li>
              <li>Rate limited, with every packet view logged</li>
            </ul>
            <h2 className="hv-footer-gap">Explore</h2>
            <ul>
              <li>
                <a href="#how">How it works</a>
              </li>
              <li>
                <a href="#trust">Why trust it</a>
              </li>
              <li>
                <a href="#video">Watch the walkthrough</a>
              </li>
              <li>
                <a href="#status">Where it stands</a>
              </li>
            </ul>
          </div>

          <div>
            <h2>From Nullref.io</h2>
            <ul>
              <li>
                <a href="https://npidata.cc" target="_blank" rel="noopener noreferrer">
                  NPI Data
                </a>{' '}
                <span className="hv-footer-note">free provider look-up and open API</span>
              </li>
              <li>
                <a href="https://hirehub.cc" target="_blank" rel="noopener noreferrer">
                  HireHub
                </a>{' '}
                <span className="hv-footer-note">applicant tracking</span>
              </li>
            </ul>
          </div>
        </div>

        <div className="hv-footer-fine">
          <p>
            &copy; {new Date().getFullYear()}{' '}
            <a href="https://nullref.io" target="_blank" rel="noopener noreferrer">
              Nullref.io
            </a>
            . Not affiliated with any licensing board, the OIG or SAM.gov.
          </p>
        </div>
      </div>
    </footer>
  )
}
