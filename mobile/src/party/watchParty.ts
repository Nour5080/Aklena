import type { HubConnection } from '@microsoft/signalr'
import type { AppStateStatus } from 'react-native'
import { ApiError } from '@/shared/errors'

/** What we need of a SignalR connection. The tests give a fake one. */
export type Connection = Pick<HubConnection, 'start' | 'stop' | 'on' | 'onclose' | 'invoke'>

type Options = {
  code: string
  /** Asks the API for a token that opens the hub. It lives for one minute, so each connection gets its own. */
  hubToken: () => Promise<string>
  connect: (token: string) => Connection
  /** The party may be different now: load it again. */
  onChanged: () => void
  /** React Native's AppState: whether the app is in front. */
  appState: {
    currentState: string | null | undefined
    addEventListener: (type: 'change', listener: (state: AppStateStatus) => void) => { remove: () => void }
  }
}

const isRefused = (error: unknown) => error instanceof ApiError && [401, 403, 404].includes(error.status)

/**
 * Keeps a live connection to a party while the app is in front, and returns what stops it. Android cuts the
 * connections of an app in the background, so coming back loads the party and opens a new one.
 */
export function watchParty({ appState, onChanged, ...options }: Options): () => void {
  let close = appState.currentState === 'background' ? undefined : keepConnected({ ...options, onChanged })

  const listening = appState.addEventListener('change', (state) => {
    if (state === 'background') {
      close?.()
      close = undefined
    } else if (state === 'active' && !close) {
      onChanged()
      close = keepConnected({ ...options, onChanged })
    }
  })

  return () => {
    listening.remove()
    close?.()
  }
}

/**
 * SignalR can reconnect by itself, but it gives up after 40 seconds and never repeats a first try that failed.
 * Both are common on a phone, so we open a new connection instead, each time a little later.
 */
function keepConnected({ code, hubToken, connect, onChanged }: Omit<Options, 'appState'>): () => void {
  let over = false
  let failures = 0
  let timer: ReturnType<typeof setTimeout> | undefined
  let connection: Connection | undefined

  function tryAgain() {
    if (over) return
    timer = setTimeout(() => void open(), Math.min(30_000, 1000 * 2 ** failures))
    failures++
  }

  async function open() {
    let current: Connection
    try {
      const token = await hubToken()
      if (over) return
      connection = current = connect(token)
      current.on('PartyChanged', () => { if (!over) onChanged() })
      current.onclose(tryAgain)
      await current.start()
    } catch (error) {
      // Refused: we are out of the party or logged out, and loading it says which.
      if (!isRefused(error)) tryAgain()
      else if (!over) onChanged()
      return
    }
    try {
      await current.invoke('Watch', code) // once per connection (D-94)
      failures = 0
    } catch {
      current.stop().catch(() => {}) // onclose tries again
    }
    // Something may have changed between the last load and Watch.
    if (!over) onChanged()
  }

  void open()

  return () => {
    over = true
    clearTimeout(timer)
    connection?.stop().catch(() => {})
  }
}
