import { HttpTransportType, HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useFocusEffect } from 'expo-router'
import { useCallback } from 'react'
import { AppState } from 'react-native'
import { api } from '@/api/client'
import { apiUrl } from '@/api/config'
import { watchParty } from './watchParty'

/** Here, unlike in a browser, SignalR sends the token in a header, so it is never part of an address. */
const connect = (token: string) =>
  new HubConnectionBuilder()
    .withUrl(`${apiUrl}/hubs/party`, {
      accessTokenFactory: () => token, withCredentials: false, transport: HttpTransportType.WebSockets,
    })
    .configureLogging(LogLevel.None) // a lost connection is normal here, and we try again
    .build()

/**
 * Live updates while this screen is in front: the server says "PartyChanged" and `onChanged` loads the party.
 * Without `guestToken` it is the logged-in user who watches. `onChanged` must stay the same function.
 */
export function usePartyHub(code: string, guestToken: string | undefined, enabled: boolean, onChanged: () => void) {
  useFocusEffect(useCallback(() => {
    if (!enabled) return
    return watchParty({
      code, connect, onChanged, appState: AppState,
      hubToken: async () =>
        (await api<{ token: string }>('/api/parties/hub-token', { method: 'POST', token: guestToken })).token,
    })
  }, [code, guestToken, enabled, onChanged]))
}
