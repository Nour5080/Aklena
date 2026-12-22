import { useCallback, useEffect, useState } from 'react'
import { useAuth } from '@/auth/AuthContext'
import { api } from './client'

type State<T> = { key: string; data?: T; error?: unknown }

/**
 * Loads data when the component appears, and again whenever `path` changes or another person logs in: screens stay
 * alive behind each other here, so the answer for one person must not be shown to the next.
 * `reload` asks for the same path again, for example after saving a change. `refresh` does it quietly: the old answer
 * stays on the screen until the new one is here, and also when there is none.
 */
export function useApi<T>(path: string) {
  const { userId } = useAuth()
  const key = `${userId ?? ''} ${path}`
  const [state, setState] = useState<State<T>>({ key })
  const [version, setVersion] = useState(0)

  useEffect(() => {
    // If the path changes before the answer arrives, the old request is cancelled.
    const controller = new AbortController()
    api<T>(path, { signal: controller.signal })
      .then((data) => {
        if (!controller.signal.aborted) setState({ key, data })
      })
      .catch((error) => {
        if (controller.signal.aborted) return
        setState((old) => (old.key === key && old.data !== undefined ? old : { key, error }))
      })
    return () => controller.abort()
  }, [key, path, version])

  const refresh = useCallback(() => setVersion((v) => v + 1), [])

  // An answer for a previous path or person does not count.
  const current = state.key === key ? state : { key }
  return {
    data: current.data,
    error: current.error,
    loading: current.data === undefined && current.error === undefined,
    refresh,
    /** Shows data that we know already, for example a list without the line that was just deleted. */
    put: (data: T) => setState({ key, data }),
    // Forgets the old answer first, so the page shows "loading" again instead of the old error.
    reload: () => {
      setState({ key })
      setVersion((v) => v + 1)
    },
  }
}
