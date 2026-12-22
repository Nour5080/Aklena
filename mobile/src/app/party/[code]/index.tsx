import { useLocalSearchParams } from 'expo-router'
import { Text } from 'react-native'
import { JoinParty } from '@/components/JoinParty'
import { ErrorMessage, Loading } from '@/components/Message'
import { NoParty } from '@/components/NoParty'
import { Panel } from '@/components/Panel'
import { Screen } from '@/components/Screen'
import { isPartyCode } from '@/party/link'
import { usePartyState } from '@/party/usePartyState'
import { ApiError, errorMessage } from '@/shared/errors'
import { type } from '@/theme'

export default function PartyScreen() {
  const { code } = useLocalSearchParams<{ code: string }>()
  return <Screen cloth="gingham" back>{isPartyCode(code) ? <PartyByCode key={code} code={code} /> : <NoParty />}</Screen>
}

function PartyByCode({ code }: { code: string }) {
  const { loggedIn, token, party, error, removed, reload, rejoin } = usePartyState(code)
  const status = error instanceof ApiError ? error.status : -1

  if (!token || (loggedIn && status === 403)) return <JoinParty code={code} removed={removed} onJoined={rejoin} />
  if (party) {
    return (
      <Panel>
        <Text accessibilityRole="header" style={type.h1}>اللمّة</Text>
        {party.participants.map((p) => <Text key={p.id} style={type.body}>{p.isGuest ? `${p.name} (ضيف)` : p.name}</Text>)}
      </Panel>
    )
  }
  if (error === undefined) return <Loading />
  if (loggedIn && status === 404) return <NoParty />
  return <ErrorMessage onRetry={reload}>{errorMessage(error, { 401: 'مش قادرين نتأكد إنك في اللمّة. سجّل دخولك تاني.' })}</ErrorMessage>
}
