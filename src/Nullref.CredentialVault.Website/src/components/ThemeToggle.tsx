import { useTheme } from '../lib/theme'
import { IconMoon, IconSun } from './icons'

/** Icon-only light/dark switch: shows the sun in dark mode (go light) and the moon in light mode (go dark). */
export function ThemeToggle({ className = '' }: { className?: string }) {
  const { theme, toggle } = useTheme()
  const dark = theme === 'dark'
  const label = dark ? 'Switch to light theme' : 'Switch to dark theme'
  return (
    <button type="button" className={`theme-toggle ${className}`.trim()} onClick={toggle} aria-label={label} title={label}>
      {dark ? <IconSun /> : <IconMoon />}
    </button>
  )
}
