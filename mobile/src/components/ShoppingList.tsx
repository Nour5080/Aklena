import { useFocusEffect } from 'expo-router'
import { useCallback, useState } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { useApi } from '@/api/useApi'
import { useFridge } from '@/fridge/fridgeContext'
import { errorMessage } from '@/shared/errors'
import { toHave } from '@/shared/fridge'
import type { ShoppingItem } from '@/shared/types'
import { type } from '@/theme'
import { useOpen } from '@/useOpen'
import { Button } from './Button'
import { Chip, ChoiceChip } from './Chip'
import { ErrorMessage, Loading } from './Message'
import { Panel } from './Panel'

/** What the cart dishes need. The cart gives it a new `key` when its dishes change, so it loads again. */
export function ShoppingList() {
  const { ids, ready } = useFridge()
  const openScreen = useOpen()
  // The fridge as it is while this screen is open. This screen stays alive behind the fridge screen, and must not ask
  // the server again for each ingredient that is added there.
  const [fridge, setFridge] = useState(ids)
  useFocusEffect(useCallback(() => setFridge(ids), [ids]))

  return (
    <Panel>
      <Text accessibilityRole="header" style={type.h2}>قايمة المشتريات</Text>
      {/* Asked for after the fridge is known: an empty fridge while loading would ask twice. */}
      {ready ? <List fridge={fridge} /> : <Loading />}
      <Text style={type.hint}>الأطباق اللي لسه مالهاش مكونات مش ظاهرة هنا.</Text>
      <Button icon="fridge" label="عدّل التلاجة" onPress={() => openScreen('/dishes/fridge')} />
    </Panel>
  )
}

function List({ fridge }: { fridge: number[] }) {
  const list = useApi<ShoppingItem[]>(`/api/cart/shopping-list${fridge.length > 0 ? `?have=${toHave(fridge)}` : ''}`)
  const [onlyMissing, setOnlyMissing] = useState(true)

  if (list.error !== undefined) return <ErrorMessage onRetry={list.reload}>{errorMessage(list.error)}</ErrorMessage>
  if (!list.data) return <Loading />

  // With an empty fridge everything is missing, so there is nothing to choose.
  const shown = list.data.filter((item) => fridge.length === 0 || !onlyMissing || !item.have)
  return (
    <>
      {fridge.length > 0 && (
        <ChoiceChip
          icon={onlyMissing ? 'check' : undefined} label="وريني الناقص بس"
          selected={onlyMissing} onPress={() => setOnlyMissing(!onlyMissing)}
        />
      )}
      {shown.length === 0 && <Text style={type.strong}>{list.data.length > 0 ? 'عندك كل حاجة!' : 'مفيش مكونات لسه.'}</Text>}
      {shown.length > 0 && (
        <View>
          {shown.map((item) => (
            <View key={item.ingredientId} accessible style={styles.item}>
              <View style={styles.line}>
                <Text style={styles.name}>{item.name}</Text>
                {item.have && <Chip kind="have" label="عندي ✓" />}
                {item.isStaple && <Chip kind="plain" label="أساسي" />}
              </View>
              {/* By position: one dish can use the same main ingredient twice (Onion, Red Onions). */}
              {item.uses.map((use, index) => (
                // The two hidden marks keep an English quantity ("1/2 cup") in its own direction.
                <Text key={index} style={type.hint}>{use.dishNameAr}: {`\u2068${use.quantity ?? 'من غير كمية'}\u2069`}</Text>
              ))}
            </View>
          ))}
        </View>
      )}
    </>
  )
}

const styles = StyleSheet.create({
  item: { paddingVertical: 10, borderBottomWidth: 2, borderColor: '#dbe3ee' },
  line: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: 8 },
  name: { ...type.strong, fontSize: 18, flexGrow: 1, flexShrink: 1 },
})
