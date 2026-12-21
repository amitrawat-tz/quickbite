import { useCallback, useEffect, useRef, useState } from 'react'

export interface ApiState<T> {
  /** The latest answer. While a new request runs, the previous answer stays here so the page doesn't flicker. */
  data: T | undefined
  error: unknown
  loading: boolean
  reload: () => void
}

interface Settled<T> {
  requestKey: string
  data?: T
  error?: unknown
}

/**
 * Runs a read request, and runs it again when `key` changes (pass the filters as the key) or on reload().
 * An answer that arrives after a newer request has started is ignored.
 */
export function useApi<T>(load: () => Promise<T>, key: unknown): ApiState<T> {
  const [version, setVersion] = useState(0)
  const [settled, setSettled] = useState<Settled<T>>()
  const requestKey = `${JSON.stringify(key)}#${version}`

  // `load` is a new function on every render; the key, not the function, says when to fetch again.
  const latestLoad = useRef(load)
  useEffect(() => {
    latestLoad.current = load
  })

  useEffect(() => {
    let current = true
    latestLoad.current().then(
      data => current && setSettled({ requestKey, data }),
      (error: unknown) => current && setSettled(previous => ({ requestKey, data: previous?.data, error })),
    )
    return () => {
      current = false
    }
  }, [requestKey])

  const loading = settled?.requestKey !== requestKey
  const reload = useCallback(() => setVersion(v => v + 1), [])
  return { data: settled?.data, error: loading ? undefined : settled?.error, loading, reload }
}
