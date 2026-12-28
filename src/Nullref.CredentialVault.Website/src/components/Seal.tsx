/**
 * The product's one distinctive mark: a notary-style seal (a ring, a finer inner ring, a check). It is the brand mark, the
 * sign-in panel's artwork and the letterhead of a shared packet. Decorative, so hidden from assistive technology.
 */
export function Seal({ size = 28, className }: { size?: number; className?: string }) {
  return (
    <svg className={className} width={size} height={size} viewBox="0 0 64 64" aria-hidden="true" focusable="false">
      <circle cx="32" cy="32" r="30" fill="var(--seal-fill, var(--color-primary))" />
      <circle cx="32" cy="32" r="24" fill="none" stroke="var(--seal-line, rgb(255 255 255 / 55%))" strokeWidth="1.5" />
      <circle cx="32" cy="32" r="27" fill="none" stroke="var(--seal-line, rgb(255 255 255 / 30%))" strokeWidth="0.75" strokeDasharray="1.5 3" />
      <path d="M20 33l8.5 8.5L44 24" fill="none" stroke="var(--seal-mark, #fff)" strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  )
}
