import AxeBuilder from '@axe-core/playwright'
import { expect, type Page } from '@playwright/test'
import type { Session } from './fixtures'

/** Waits until nothing on the page is in a loading state. */
export async function settled(page: Page) {
  await expect(page.locator('[aria-busy="true"]')).toHaveCount(0)
  await page.waitForLoadState('networkidle')
}

export interface Violation {
  id: string
  impact: string | null | undefined
  help: string
  nodes: string[]
}

/** Runs axe-core against the page as it is now and returns a readable list. */
export async function axeViolations(page: Page): Promise<Violation[]> {
  const result = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'best-practice'])
    .analyze()
  return result.violations.map((v) => ({
    id: v.id,
    impact: v.impact,
    help: v.help,
    nodes: v.nodes
      .slice(0, 3)
      .map(
        (n) =>
          `${n.target.join(' ')} :: ${(n.failureSummary ?? '').split('\n').slice(1, 2).join(' ').trim()}`,
      ),
  }))
}

export function describe(violations: Violation[]): string {
  return violations
    .map((v) => `[${v.impact}] ${v.id}: ${v.help}\n    ${v.nodes.join('\n    ')}`)
    .join('\n')
}

export async function setTheme(page: Page, theme: 'light' | 'dark') {
  await page.evaluate((t) => {
    document.documentElement.dataset.theme = t
  }, theme)
}

/** The widest thing on the page versus the window: anything past the edge makes a phone scroll sideways. */
export async function horizontalOverflow(
  page: Page,
): Promise<{ overflow: number; culprit: string }> {
  return page.evaluate(() => {
    const doc = document.documentElement
    const overflow = doc.scrollWidth - window.innerWidth
    let culprit = ''
    if (overflow > 0) {
      let widest = 0
      for (const el of Array.from(document.body.querySelectorAll<HTMLElement>('*'))) {
        const right = el.getBoundingClientRect().right
        if (right > widest && right > window.innerWidth) {
          widest = right
          culprit = `${el.tagName.toLowerCase()}${el.className ? '.' + String(el.className).split(' ').join('.') : ''}`
        }
      }
    }
    return { overflow, culprit }
  })
}

/**
 * Everything that should hold on every screen, checked softly so one run reports all of it: exactly one h1, a title that says
 * where you are, no console errors, no axe violations in light or dark, and no sideways scroll on a phone.
 */
export async function auditScreen(
  session: Session,
  label: string,
  options: { skipAxe?: boolean } = {},
) {
  const { page, problems } = session
  await settled(page)

  const h1s = await page.locator('h1').count()
  expect.soft(h1s, `${label}: exactly one h1`).toBe(1)

  const title = await page.title()
  expect.soft(title.length, `${label}: page has a title`).toBeGreaterThan(0)

  expect.soft(problems, `${label}: console errors and uncaught exceptions`).toEqual([])

  if (!options.skipAxe) {
    await setTheme(page, 'light')
    const light = await axeViolations(page)
    expect.soft(light, `${label}: accessibility (light)\n${describe(light)}`).toEqual([])
    await setTheme(page, 'dark')
    const dark = await axeViolations(page)
    // Only report what dark mode adds, so one root cause is not counted twice.
    const lightIds = new Set(light.map((v) => v.id))
    const extra = dark.filter((v) => !lightIds.has(v.id))
    expect.soft(extra, `${label}: accessibility (dark only)\n${describe(extra)}`).toEqual([])
    await setTheme(page, 'light')
  }

  const original = page.viewportSize()
  await page.setViewportSize({ width: 375, height: 800 })
  const { overflow, culprit } = await horizontalOverflow(page)
  expect
    .soft(
      overflow,
      `${label}: scrolls sideways on a 375px phone by ${overflow}px (widest: ${culprit})`,
    )
    .toBeLessThanOrEqual(0)
  if (original) await page.setViewportSize(original)
}
