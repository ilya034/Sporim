import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { clearSession, getAccessToken, isDemoMode } from '../api/auth'
import { fetchMyProfile } from '../api/profile'
import type { UserProfile } from '../types'

interface SessionState {
  isDemo: boolean
  hasToken: boolean
  user: UserProfile | null
  loading: boolean
  refresh: () => void
  logout: () => void
}

const SessionContext = createContext<SessionState | null>(null)

export function SessionProvider({ children }: { children: ReactNode }) {
  const isDemo = isDemoMode()
  const [hasToken, setHasToken] = useState(() => !isDemo && Boolean(getAccessToken()))
  const [user, setUser] = useState<UserProfile | null>(null)
  const [loading, setLoading] = useState(() => !isDemo && Boolean(getAccessToken()))
  const [revision, setRevision] = useState(0)

  const refresh = useCallback(() => {
    setRevision(value => value + 1)
  }, [])

  const logout = useCallback(() => {
    clearSession()
  }, [])

  useEffect(() => {
    const sync = () => setRevision(value => value + 1)
    window.addEventListener('sporim:session-changed', sync)
    window.addEventListener('sporim:profile-changed', sync)
    return () => {
      window.removeEventListener('sporim:session-changed', sync)
      window.removeEventListener('sporim:profile-changed', sync)
    }
  }, [])

  useEffect(() => {
    if (isDemo) {
      setHasToken(false)
      setUser(null)
      setLoading(false)
      return
    }

    const token = getAccessToken()
    setHasToken(Boolean(token))
    if (!token) {
      setUser(null)
      setLoading(false)
      return
    }

    const controller = new AbortController()
    setLoading(true)
    fetchMyProfile(controller.signal)
      .then(profile => {
        if (!controller.signal.aborted) setUser(profile)
      })
      .catch(() => {
        if (!controller.signal.aborted) setUser(null)
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [isDemo, revision])

  return (
    <SessionContext.Provider value={{ isDemo, hasToken, user, loading, refresh, logout }}>
      {children}
    </SessionContext.Provider>
  )
}

export function useSession() {
  const state = useContext(SessionContext)
  if (!state) throw new Error('useSession requires SessionProvider')
  return state
}
