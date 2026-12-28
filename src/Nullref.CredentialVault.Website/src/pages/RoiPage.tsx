import { Link } from 'react-router-dom'
import { RoiCalculator } from '../components/RoiCalculator'

/** The public ROI calculator. Blank to start; the visitor types their own numbers. Nothing is sent anywhere. */
export default function RoiPage() {
  return (
    <div className="roi-page">
      <h1>See what faster clearance is worth</h1>
      <p>
        Every day a clinician waits to be cleared is a day their agency does not bill. Enter your own numbers to estimate what a faster, more
        automatic credential check could be worth to you. The numbers stay in your browser.
      </p>
      <RoiCalculator />
      <aside className="roi-context" aria-labelledby="roi-context-title">
        <h2 id="roi-context-title">Industry context</h2>
        <p className="muted small">
          Figures published by vendors of credentialing software. They describe the industry, not Credential Vault, and your numbers will differ.
        </p>
        <ul>
          <li>
            Credentialing &ldquo;can take 90 to 180 days or more&rdquo;, and organizations may lose &ldquo;thousands of dollars per provider per day in unrealized
            billing&rdquo; while it drags on (<a href="https://bluehive.com/blog/the-true-cost-of-a-lost-placement/" target="_blank" rel="noreferrer">BlueHive, &ldquo;The true cost of a lost placement&rdquo;</a>).
          </li>
          <li>
            For physician specialists, delays average 60 to 120 days, and a specialist might generate $5,000 to $10,000 in revenue per day
            (<a href="https://medwave.io/2024/11/hidden-costs-of-inefficient-credentialing/" target="_blank" rel="noreferrer">Medwave, &ldquo;Hidden costs of inefficient credentialing&rdquo;</a>).
          </li>
        </ul>
      </aside>
      <p>
        <Link to="/">Back to the home page</Link>
      </p>
    </div>
  )
}
