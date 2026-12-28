import { Link } from 'react-router-dom'

export default function NotFoundPage() {
  return (
    <div className="centered card">
      <h1>Page not found</h1>
      <p className="muted">There is nothing at this address.</p>
      <Link to="/">Go to the start page</Link>
    </div>
  )
}
