import { StyleSheet, Text, View } from 'react-native'
import { usePartyPick } from '@/party/partyPick'
import { type } from '@/theme'
import { Button } from './Button'

type Props = { dishId: string; nameAr: string; /** The button's look while the dish is not picked. */ addKind: 'primary' | 'hot' }

/** Inside a party: add the dish to it, or take your pick back. Nothing outside a party. */
export function PartyPickButton({ dishId, nameAr, addKind }: Props) {
  const party = usePartyPick()
  if (!party) return null
  const mine = party.mine.has(dishId)
  const count = party.counts.get(dishId) ?? 0
  return (
    <View style={styles.pick}>
      <Button
        kind={mine ? 'plain' : addKind} icon={mine ? 'check' : undefined} label={mine ? 'مضاف، شيله' : 'ضيف للمّة'}
        spoken={mine ? `شيل ${nameAr} من اختياراتي` : `ضيف ${nameAr} للمّة`}
        disabled={party.busy} onPress={() => party.toggle(dishId)}
      />
      {count > 0 && <Text style={[type.hint, styles.count]}>{count} عايزينه</Text>}
    </View>
  )
}

const styles = StyleSheet.create({ pick: { gap: 4 }, count: { textAlign: 'center' } })
