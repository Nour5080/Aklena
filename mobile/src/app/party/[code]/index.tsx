import { useLocalSearchParams } from 'expo-router'
import { Decided } from '@/components/Decided'
import { JoinParty } from '@/components/JoinParty'
import { ErrorMessage, Loading } from '@/components/Message'
import { NoParty } from '@/components/NoParty'
import { Ended, PartyRoom } from '@/components/PartyRoom'
import { Screen } from '@/components/Screen'
import { isPartyCode } from '@/party/link'
import { usePartyState } from '@/party/usePartyState'
import { ApiError, errorMessage } from '@/shared/errors'

export default function PartyScreen() {
  // `removed`: the host took them out while they were looking at the dishes.
  const { code, removed } = useLocalSearchParams<{ code: string; removed?: string }>()
  return isPartyCode(code) ? <PartyByCode key={code} code={code} removedBefore={removed === '1'} /> : <Screen cloth="gingham" back><NoParty /></Screen>
}

function PartyByCode({ code, removedBefore }: { code: string; removedBefore: boolean }) {
  const state = usePartyState(code)
  const status = state.party?.status
  return (
    // The key: a decision comes by itself, and it starts at the top however far down the room was.
    <Screen key={status} cloth={status === 'Decided' ? 'cobalt' : 'gingham'} back>
      <Content code={code} state={state} removedBefore={removedBefore} />
    </Screen>
  )
}

function Content({ code, state, removedBefore }: { code: string; state: ReturnType<typeof usePartyState>; removedBefore: boolean }) {
  const { loggedIn, known, guestToken, party, error, removed, reload, rejoin } = state
  const status = error instanceof ApiError ? error.status : -1

  if (!known || (loggedIn && status === 403)) return <JoinParty code={code} removed={removed || removedBefore} onJoined={rejoin} />
  if (party?.status === 'Decided') return <Decided party={party} />
  if (party?.status === 'Ended') return <Ended isHost={party.isHost} />
  if (party) return <PartyRoom party={party} guestToken={guestToken} reload={reload} />
  if (error === undefined) return <Loading />
  if (loggedIn && status === 404) return <NoParty />
  return <ErrorMessage onRetry={reload}>{errorMessage(error)}</ErrorMessage>
}
