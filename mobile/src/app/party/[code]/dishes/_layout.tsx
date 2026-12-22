import { Stack, useLocalSearchParams, useRouter } from 'expo-router'
import { useEffect } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { api } from '@/api/client'
import { Button } from '@/components/Button'
import { ErrorMessage, Loading } from '@/components/Message'
import { Screen } from '@/components/Screen'
import { isPartyCode, roomLink } from '@/party/link'
import { PartyPickContext, picksIn } from '@/party/partyPick'
import { cartErrors, removeMineErrors } from '@/party/texts'
import { usePartyState } from '@/party/usePartyState'
import { ApiError, errorMessage } from '@/shared/errors'
import type { Party } from '@/shared/types'
import { colors, type } from '@/theme'
import { useAction } from '@/useAction'

/** The dishes from inside a party (D-81): the same screens as outside, with add buttons and a bar back to the party. */
export default function PartyDishesLayout() {
  const { code } = useLocalSearchParams<{ code: string }>()
  return isPartyCode(code) ? <PartyDishes key={code} code={code} /> : <Leave code={code} removed={false} />
}

function PartyDishes({ code }: { code: string }) {
  const { known, guestToken, party, error, removed, reload } = usePartyState(code)
  const status = error instanceof ApiError ? error.status : -1
  const isOut = !known || removed || status === 401 || status === 403 || status === 404

  // The room shows the join form, or what was decided.
  if (isOut || (party && party.status !== 'Open')) return <Leave code={code} removed={removed} />
  if (party) return <Browsing party={party} guestToken={guestToken} reload={reload} />
  return (
    <Screen back>
      {error === undefined ? <Loading /> : <ErrorMessage onRetry={reload}>{errorMessage(error)}</ErrorMessage>}
    </Screen>
  )
}

function Leave({ code, removed }: { code: string; removed: boolean }) {
  const router = useRouter()
  useEffect(() => router.dismissTo(roomLink(code, removed)), [router, code, removed])
  return <Screen><Loading /></Screen>
}

function Browsing({ party, guestToken, reload }: { party: Party; guestToken: string | undefined; reload: () => void }) {
  const router = useRouter()
  const insets = useSafeAreaInsets()
  const { busy, error, run } = useAction()
  const picks = picksIn(party.cart)
  const hostName = party.participants.find((p) => p.isHost)?.name

  /** Whatever the answer, the party is loaded again so the screen matches the server. */
  function toggle(dishId: string) {
    const removing = picks.mine.has(dishId)
    void run(async () => {
      try {
        await api(`/api/parties/${party.code}/cart/${dishId}`, { method: removing ? 'DELETE' : 'PUT', token: guestToken })
      } finally {
        reload()
      }
    }, (e) => errorMessage(e, removing ? removeMineErrors : cartErrors))
  }

  return (
    <PartyPickContext value={{ ...picks, code: party.code, busy, toggle }}>
      <View style={styles.fill}><Stack screenOptions={{ headerShown: false }} /></View>
      {/* Below the list, near the thumb; on the web it is at the top. */}
      <View style={[styles.bar, { paddingBottom: insets.bottom + 8 }]}>
        {error && <ErrorMessage>{error}</ErrorMessage>}
        <View style={styles.row}>
          <View style={styles.text}>
            <Text style={[type.strong, styles.white]}>{party.isHost ? 'بتختار للمّة' : `بتختار للمّة ${hostName ?? ''}`}</Text>
            <Text style={[type.hint, styles.white]}>الأطباق: {party.cart.length}</Text>
          </View>
          <Button label="ارجع للمّة" onPress={() => router.dismissTo(roomLink(party.code))} />
        </View>
      </View>
    </PartyPickContext>
  )
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  bar: { gap: 8, paddingHorizontal: 20, paddingTop: 8, backgroundColor: colors.rim },
  row: { flexDirection: 'row', alignItems: 'center', gap: 12 },
  text: { flex: 1 },
  white: { color: '#ffffff' },
})
