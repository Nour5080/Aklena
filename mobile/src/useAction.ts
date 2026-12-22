import { useState } from 'react'
import { errorMessage } from '@/shared/errors'

/** Two quick taps come before the button is drawn as disabled, so the second call is dropped here. */
export function oneAtATime() {
  let running = false
  return async (request: () => Promise<void>): Promise<void> => {
    if (running) return
    running = true
    try {
      await request()
    } finally {
      running = false
    }
  }
}

/** For a button that sends something: whether it is on its way, and the Arabic text when it failed. */
export function useAction() {
  const [once] = useState(oneAtATime)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  /** `toText` replaces the text of errors that mean something special there. */
  const run = (request: () => Promise<void>, toText: (error: unknown) => string = (e) => errorMessage(e)) =>
    once(async () => {
      setBusy(true)
      setError(undefined)
      try {
        await request()
      } catch (e) {
        setError(toText(e))
      } finally {
        setBusy(false)
      }
    })

  return { busy, error, setError, run }
}
