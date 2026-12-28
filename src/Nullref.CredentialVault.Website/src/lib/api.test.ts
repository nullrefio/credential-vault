import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, UNAUTHORIZED_EVENT, fetchClinicians, setBearerToken, toQueryString } from './api'

function respond(status: number, body: unknown) {
  return vi.fn().mockResolvedValue(
    new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }),
  )
}

afterEach(() => {
  vi.unstubAllGlobals()
  setBearerToken(null)
})

describe('toQueryString', () => {
  it('uses PascalCase keys and repeats list keys', () => {
    expect(toQueryString({ pageNumber: 2, brandFilter: ['a', 'b'] })).toBe('?PageNumber=2&BrandFilter=a&BrandFilter=b')
  })
  it('skips empty values', () => {
    expect(toQueryString({ search: '', order: undefined, pageSize: null })).toBe('')
  })
})

describe('request errors', () => {
  it('does not sign out on 403: the seat may simply lack the permission', async () => {
    vi.stubGlobal('fetch', respond(403, { title: 'Forbidden' }))
    setBearerToken('t')
    const listener = vi.fn()
    window.addEventListener(UNAUTHORIZED_EVENT, listener)
    await expect(fetchClinicians({})).rejects.toBeInstanceOf(ApiError)
    expect(listener).not.toHaveBeenCalled()
    window.removeEventListener(UNAUTHORIZED_EVENT, listener)
  })
  it('signs out on 401 for an authenticated request', async () => {
    vi.stubGlobal('fetch', respond(401, {}))
    setBearerToken('t')
    const listener = vi.fn()
    window.addEventListener(UNAUTHORIZED_EVENT, listener)
    await expect(fetchClinicians({})).rejects.toMatchObject({ status: 401 })
    expect(listener).toHaveBeenCalledTimes(1)
    window.removeEventListener(UNAUTHORIZED_EVENT, listener)
  })
  it('sends the bearer token', async () => {
    const fetchMock = respond(200, { items: [], pageNumber: 1, pageSize: 25, totalItems: 0, totalPages: 0 })
    vi.stubGlobal('fetch', fetchMock)
    setBearerToken('abc')
    await fetchClinicians({})
    const init = fetchMock.mock.calls[0][1] as RequestInit
    expect(new Headers(init.headers).get('Authorization')).toBe('Bearer abc')
  })
})
