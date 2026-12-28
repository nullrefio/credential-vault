import { useQueryClient } from '@tanstack/react-query'
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { UNAUTHORIZED_EVENT, fetchMe, login as apiLogin, setBearerToken } from '../lib/api'
import type { CurrentUser } from '../lib/types'

/**
 * The session token lives in sessionStorage: it dies with the tab, which is the right lifetime for a page that shows
 * credential data. (localStorage would keep a bearer token on disk across restarts.) Storage can be blocked, in which
 * case the session simply lasts until reload.
 */
const STORAGE_KEY = 'credentialvault:token'

function readToken(): string | null {
  try {
    return window.sessionStorage.getItem(STORAGE_KEY)
  } catch {
    return null
  }
}

function writeToken(token: string | null) {
  try {
    if (token) window.sessionStorage.setItem(STORAGE_KEY, token)
    else window.sessionStorage.removeItem(STORAGE_KEY)
  } catch {
    // Not persisted; fine.
  }
}

type AuthState =
  | { status: 'loading' }
  | { status: 'anonymous' }
  | { status: 'ready'; me: CurrentUser }

interface AuthContextValue {
  state: AuthState
  /** Signs in and resolves to who signed in, so the caller can route staff and clinicians differently. */
  signIn: (email: string, password: string) => Promise<CurrentUser>
  signOut: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

/** The single auth source (standard section 26): one provider, one sign-out path, one 401 handler. */
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [state, setState] = useState<AuthState>(() => {
    const stored = readToken()
    setBearerToken(stored)
    return stored ? { status: 'loading' } : { status: 'anonymous' }
  })

  const signOut = useCallback(() => {
    writeToken(null)
    setBearerToken(null)
    queryClient.clear()
    setState({ status: 'anonymous' })
  }, [queryClient])

  // A stored token is only a claim until the API says who it belongs to.
  useEffect(() => {
    if (state.status !== 'loading') return
    let cancelled = false
    fetchMe()
      .then((me) => {
        if (!cancelled) setState({ status: 'ready', me })
      })
      .catch(() => {
        if (!cancelled) signOut()
      })
    return () => {
      cancelled = true
    }
  }, [state.status, signOut])

  // The API client fires this on an authenticated 401/423 (expired or revoked token).
  useEffect(() => {
    window.addEventListener(UNAUTHORIZED_EVENT, signOut)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, signOut)
  }, [signOut])

  const signIn = useCallback(async (email: string, password: string) => {
    const token = await apiLogin(email, password)
    writeToken(token.accessToken)
    setBearerToken(token.accessToken)
    try {
      const me = await fetchMe()
      setState({ status: 'ready', me })
      return me
    } catch (error) {
      writeToken(null)
      setBearerToken(null)
      throw error
    }
  }, [])

  const value = useMemo(() => ({ state, signIn, signOut }), [state, signIn, signOut])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext)
  if (!value) throw new Error('useAuth must be used inside <AuthProvider>')
  return value
}

/** The signed-in user. Only call under a route guard that has already established the session. */
export function useMe(): CurrentUser {
  const { state } = useAuth()
  if (state.status !== 'ready') throw new Error('useMe called without a signed-in user')
  return state.me
}
