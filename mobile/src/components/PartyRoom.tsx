import { setStringAsync } from 'expo-clipboard'
import { useRouter, type Href } from 'expo-router'
import { useEffect, useState } from 'react'
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native'
import { api } from '@/api/client'
import { dishLink, listLink } from '@/dishes/listLink'
import { partyLink } from '@/party/link'
import { byVotes } from '@/party/onTray'
import { cartErrors, hostErrors, nameOf, removeMineErrors } from '@/party/texts'
import { errorMessage } from '@/shared/errors'
import type { Party, PartyCartItem, PartyParticipant } from '@/shared/types'
import { colors, touch, type } from '@/theme'
import { useAction } from '@/useAction'
import { useOpen } from '@/useOpen'
import { Button } from './Button'
import { ConfirmDialog } from './ConfirmDialog'
import { EmptyState } from './EmptyState'
import { ErrorMessage } from './Message'
import { Panel } from './Panel'
import { PartyTray } from './PartyTray'
import { Plate } from './Plate'

/** What the host is asked about. The dish is the one that was on the screen then, whatever others pick meanwhile. */
type Ask = { decide: PartyCartItem } | { remove: PartyParticipant } | 'end'

type Props = { party: Party; /** Undefined for a logged-in user. */ guestToken: string | undefined; reload: () => void }

/** An open party: the tray, the dishes with who wants them, and the people. */
export function PartyRoom({ party, guestToken, reload }: Props) {
  const openScreen = useOpen()
  const { busy, error, run } = useAction()
  const [selectedId, setSelectedId] = useState<string>()
  const [ask, setAsk] = useState<Ask>()
  const names = new Map(party.participants.map((p) => [p.id, nameOf(p)]))
  const hostName = party.participants.find((p) => p.isHost)?.name

  // The chosen plate may be gone after a live update, so fall back to the first.
  const dishes = byVotes(party.cart)
  const selected = dishes.find((d) => d.dishId === selectedId) ?? dishes[0]

  /** Whatever the answer, the party is loaded again so the screen matches the server. */
  const send = (method: 'POST' | 'PUT' | 'DELETE', path: string, errors: Record<number, string>, body?: unknown) =>
    void run(async () => {
      try {
        await api(`/api/parties/${party.code}/${path}`, { method, body, token: guestToken })
      } finally {
        reload()
      }
    }, (e) => errorMessage(e, errors))

  return (
    <>
      <PartyTray
        dishes={dishes} selected={selected} participants={party.participants} myId={party.myParticipantId}
        onSelect={setSelectedId}
      />

      <Panel>
        <View style={styles.head}>
          <Text accessibilityRole="header" style={[type.h1, styles.title]}>{party.isHost ? 'لمّة' : `لمّة ${hostName ?? ''}`}</Text>
          <CopyLink code={party.code} />
        </View>
        {error && <ErrorMessage>{error}</ErrorMessage>}

        {!selected ? (
          <Text style={type.hint}>لسه محدش اختار حاجة. ضيف أول طبق.</Text>
        ) : (
          <>
            <ScrollView nestedScrollEnabled style={styles.dishes} contentContainerStyle={styles.shadowRoom}>
              {dishes.map((item) => (
                <Pressable
                  key={item.dishId} accessibilityRole="button" accessibilityState={{ selected: item === selected }}
                  accessibilityLabel={`${item.nameAr}، ${item.count} عايزينه`} onPress={() => setSelectedId(item.dishId)}
                  style={({ pressed }) => [styles.dish, (pressed || item === selected) && styles.dishOn]}
                >
                  <View style={styles.photo}><Plate url={item.imageUrl} name={item.nameAr} size="card" /></View>
                  <Text style={[type.h3, styles.dishName]}>{item.nameAr}</Text>
                  <Text style={[type.strong, styles.count]}>{item.count}</Text>
                </Pressable>
              ))}
            </ScrollView>
            <View style={styles.section}>
              <Text accessibilityRole="header" style={type.h2}>{selected.nameAr}</Text>
              <Text style={type.hint}>
                {selected.count} من {party.participants.length} عايزين الطبق ده:{' '}
                {selected.addedBy.map((id) => (id === party.myParticipantId ? 'إنت' : names.get(id) ?? '؟')).join('، ')}
              </Text>
              <Pressable accessibilityRole="link" onPress={() => openScreen(dishLink(selected.dishId, party.code))} style={styles.recipe}>
                <Text style={[type.strong, styles.link]}>المكونات والطريقة</Text>
              </Pressable>
              {selected.addedByMe
                ? <Button label="شيل اختياري" disabled={busy} onPress={() => send('DELETE', `cart/${selected.dishId}`, removeMineErrors)} />
                : <Button kind={party.isHost ? 'plain' : 'primary'} label="وأنا كمان" disabled={busy} onPress={() => send('PUT', `cart/${selected.dishId}`, cartErrors)} />}
              {party.isHost && <Button kind="hot" label="هناكل ده" disabled={busy} onPress={() => setAsk({ decide: selected })} />}
            </View>
          </>
        )}

        <Button
          kind={selected ? 'quiet' : 'primary'} icon="plus" label="اتصفّح الأطباق وضيف"
          onPress={() => openScreen(listLink({}, party.code))}
        />

        <View style={styles.section}>
          <Text accessibilityRole="header" style={type.h2}>مين في اللمّة</Text>
          <ScrollView nestedScrollEnabled style={styles.people}>
            {party.participants.map((p) => (
              <View key={p.id} style={styles.person}>
                <View style={styles.who}>
                  <Text style={[type.strong, styles.shrink]}>{p.name}</Text>
                  <Text style={type.hint}>
                    {[p.id === party.myParticipantId && 'إنت', p.isHost && 'صاحب اللمّة', p.isGuest && 'ضيف'].filter(Boolean).join('، ')}
                  </Text>
                </View>
                {party.isHost && !p.isHost && (
                  <Pressable
                    accessibilityRole="button" accessibilityLabel={`شيل ${p.name}`} disabled={busy} onPress={() => setAsk({ remove: p })}
                    style={({ pressed }) => [styles.remove, pressed && styles.dishOn]}
                  >
                    <Text style={[type.strong, { color: colors.rim }]}>شيل</Text>
                  </Pressable>
                )}
              </View>
            ))}
          </ScrollView>
        </View>

        {party.isHost
          ? <Button kind="danger" label="خلّص اللمّة" disabled={busy} onPress={() => setAsk('end')} />
          : <Text style={type.hint}>صاحب اللمّة هو اللي بيقرر. لما يختار، هيظهر هنا.</Text>}
      </Panel>

      {ask === 'end' && (
        <ConfirmDialog
          title="تخلّص اللمّة؟" text="اللمّة هتقفل عند الكل من غير ما تختاروا طبق." safeLabel="كمّل اللمّة" actLabel="خلّص اللمّة"
          onClose={() => setAsk(undefined)} onAct={() => send('POST', 'end', hostErrors)}
        />
      )}
      {typeof ask === 'object' && 'decide' in ask && (
        <ConfirmDialog
          title="متأكد؟" text={`هيتسجّل إنكم أكلتوا ${ask.decide.nameAr}. مفيش تراجع.`}
          safeLabel="لسه بنفكر" actLabel={`أيوه، هناكل ${ask.decide.nameAr}`}
          onClose={() => setAsk(undefined)} onAct={() => send('POST', 'decide', hostErrors, { dishId: ask.decide.dishId })}
        />
      )}
      {typeof ask === 'object' && 'remove' in ask && (
        <ConfirmDialog
          title={`تشيل ${ask.remove.name}؟`}
          text={'الاسم ده هيخرج من اللمّة، واختياراته هتتشال.\nاللينك لسه معاه، فيقدر يرجع بيه.'}
          safeLabel="لأ، ارجع" actLabel="شيل من اللمّة"
          onClose={() => setAsk(undefined)} onAct={() => send('DELETE', `participants/${ask.remove.id}`, hostErrors)}
        />
      )}
    </>
  )
}

function CopyLink({ code }: { code: string }) {
  const [copied, setCopied] = useState(false)
  useEffect(() => {
    if (!copied) return
    const timer = setTimeout(() => setCopied(false), 2000)
    return () => clearTimeout(timer)
  }, [copied])
  return (
    <Button
      icon={copied ? 'check' : 'link'} label={copied ? 'اتنسخ' : 'انسخ اللينك'}
      onPress={() => void setStringAsync(partyLink(code)).then(() => setCopied(true))}
    />
  )
}

/** The generated types only know it as /index, but that address opens nothing. */
const home = '/' as Href

/** The host closed the party without choosing. */
export function Ended({ isHost }: { isHost: boolean }) {
  const router = useRouter()
  return (
    <EmptyState title="اللمّة خلصت">
      <Text style={[type.hint, styles.center]}>ما اخترتوش طبق المرة دي.</Text>
      {isHost && <Button kind="primary" label="ابدأ لمّة جديدة" onPress={() => router.dismissTo('/party')} />}
      <Button label="ارجع للرئيسية" onPress={() => router.dismissTo(home)} />
    </EmptyState>
  )
}

const styles = StyleSheet.create({
  head: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 8 },
  title: { flexShrink: 1 },
  center: { textAlign: 'center' },
  // They scroll by themselves, so what belongs to the chosen dish stays near.
  dishes: { maxHeight: 320 },
  people: { maxHeight: 256 },
  shadowRoom: { paddingBottom: 8 }, // or the shadow of the last plate is cut
  dish: { flexDirection: 'row', alignItems: 'center', gap: 12, paddingHorizontal: 10, paddingVertical: 6, borderRadius: 10 },
  dishOn: { backgroundColor: colors.paper },
  photo: { width: 56 },
  dishName: { flex: 1 },
  count: { fontSize: 18, color: colors.rim },
  section: { gap: 12, borderTopWidth: 2, borderColor: colors.line, paddingTop: 16 },
  recipe: { alignSelf: 'flex-start', minHeight: touch, justifyContent: 'center' },
  link: { color: colors.rim, textDecorationLine: 'underline' },
  person: { flexDirection: 'row', alignItems: 'center', gap: 8, minHeight: touch },
  who: { flex: 1, flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', columnGap: 10 },
  shrink: { flexShrink: 1 },
  remove: { minWidth: touch, minHeight: touch, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 12, borderRadius: 8 },
})
