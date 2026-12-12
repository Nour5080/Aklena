import { useEffect, useState } from 'react'
import { api } from './client'

type State<T> = { path: string; data?: T; error?: unknown }

/**
 * Loads data when the component appears, and again whenever `path` changes.
 * `reload` asks for the same path again, for example after saving a change.
 */
export function useApi<T>(path: string) {
  const [state, setState] = useState<State<T>>({ path })
  const [version, setVersion] = useState(0)

  useEffect(() => {
    // If the path changes before the answer arrives, the old request is cancelled.
    const controller = new AbortController()
    api<T>(path, { signal: controller.signal })
      .then((data) => setState({ path, data }))
      .catch((error) => {
        if (!controller.signal.aborted) setState({ path, error })
      })
    return () => controller.abort()
  }, [path, version])

  // An answer for a previous path does not count.
  const current = state.path === path ? state : { path }
  return {
    data: current.data,
    error: current.error,
    loading: current.data === undefined && current.error === undefined,
    // Forgets the old answer first, so the page shows "loading" again instead of the old error.
    reload: () => {
      setState({ path })
      setVersion((v) => v + 1)
    },
  }
}
