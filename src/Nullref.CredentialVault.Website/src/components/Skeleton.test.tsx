import { cleanup, render, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { PageSkeleton } from './PageSkeletons'
import { Skeleton, SkeletonFieldset, SkeletonList, SkeletonRegion, SkeletonTable } from './Skeleton'

describe('skeletons', () => {
  // Vitest globals are off, so Testing Library does not unmount between tests on its own.
  afterEach(cleanup)

  it('announce one polite loading status and hide the shimmer from assistive technology', () => {
    const { container } = render(
      <SkeletonTable
        columns={[{ header: 'Name' }, { header: 'Status', cell: 'badge' }]}
        rows={3}
        label="Loading clinicians"
      />,
    )
    const status = screen.getByRole('status')
    expect(status.getAttribute('aria-busy')).toBe('true')
    expect(status.getAttribute('aria-live')).toBe('polite')
    expect(status.textContent).toContain('Loading clinicians')
    // Everything but the label is hidden from the accessibility tree.
    expect(container.querySelector('[aria-hidden="true"] table')).not.toBeNull()
  })

  it('keeps the real column headers and draws the requested number of rows', () => {
    const { container } = render(
      <SkeletonTable
        columns={[
          { header: 'Name' },
          { header: 'Expires', cell: 'date' },
          { header: '', cell: 'actions' },
        ]}
        rows={4}
      />,
    )
    expect(Array.from(container.querySelectorAll('th')).map((th) => th.textContent)).toEqual([
      'Name',
      'Expires',
      '',
    ])
    expect(container.querySelectorAll('tbody tr')).toHaveLength(4)
  })

  it('shimmers a header when none is given', () => {
    const { container } = render(<SkeletonTable columns={[{}, {}]} rows={1} />)
    expect(container.querySelectorAll('thead .sk')).toHaveLength(2)
  })

  it('collapse nested regions into one status, so shapes compose without repeated announcements', () => {
    render(
      <SkeletonRegion label="Loading the page">
        <SkeletonList rows={2} label="inner list" />
        <SkeletonFieldset legend="Credentials" rows={2} label="inner fieldset" />
      </SkeletonRegion>,
    )
    const statuses = screen.getAllByRole('status')
    expect(statuses).toHaveLength(1)
    expect(within(statuses[0]).getByText('Loading the page')).toBeTruthy()
    expect(screen.queryByText('inner list')).toBeNull()
  })

  it('sizes a block from a number (pixels) or any CSS length, and stops fixed sizes shrinking in a flex row', () => {
    const { container } = render(
      <>
        <Skeleton w={56} h={56} circle />
        <Skeleton w="50%" />
      </>,
    )
    const [avatar, line] = Array.from(container.querySelectorAll<HTMLElement>('.sk'))
    expect(avatar.style.width).toBe('56px')
    expect(avatar.style.flexShrink).toBe('0')
    expect(avatar.className).toContain('circle')
    expect(line.style.flexShrink).toBe('')
  })

  it('gives a page skeleton a single status', () => {
    render(<PageSkeleton label="Loading" />)
    expect(screen.getAllByRole('status')).toHaveLength(1)
  })
})
