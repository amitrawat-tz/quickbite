import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import type { Customer, Restaurant } from '../api/types'

// The API has no authentication, so "who am I" is just a choice kept in the browser.
export type Session =
  | { role: 'customer'; customer: Customer }
  | { role: 'manager'; restaurant: Pick<Restaurant, 'id' | 'name' | 'city'> }

interface SessionContextValue {
  session: Session | null
  signIn: (session: Session) => void
  signOut: () => void
}

const storageKey = 'quickbite.session'
const SessionContext = createContext<SessionContextValue | null>(null)

function load(): Session | null {
  try {
    const raw = localStorage.getItem(storageKey)
    return raw ? (JSON.parse(raw) as Session) : null
  } catch {
    return null
  }
}

export function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(load)

  const signIn = useCallback((next: Session) => {
    localStorage.setItem(storageKey, JSON.stringify(next))
    setSession(next)
  }, [])

  const signOut = useCallback(() => {
    localStorage.removeItem(storageKey)
    setSession(null)
  }, [])

  const value = useMemo(() => ({ session, signIn, signOut }), [session, signIn, signOut])
  return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>
}

// oxlint-disable-next-line react/only-export-components -- the hook belongs with its provider
export function useSession(): SessionContextValue {
  const context = useContext(SessionContext)
  if (!context) throw new Error('useSession must be used inside SessionProvider')
  return context
}
