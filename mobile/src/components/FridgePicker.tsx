import { useEffect, useState, type ReactNode } from 'react'
import { Pressable, StyleSheet, Text, TextInput, View } from 'react-native'
import { api } from '@/api/client'
import { useApi } from '@/api/useApi'
import { maxFridgeItems } from '@/shared/fridge'
import type { IngredientOption } from '@/shared/types'
import { colors, touch, type } from '@/theme'
import { useAction } from '@/useAction'
import { Button } from './Button'
import { ChoiceChip } from './Chip'
import { Icon } from './Icon'
import { ErrorMessage } from './Message'
import { Panel } from './Panel'

const maxSuggestions = 8
const maxResults = 20

type Props = {
  ids: number[]
  onAdd: (id: number) => void
  onRemove: (id: number) => void
  onClear: () => void
  /** Shown under the saved ingredients, when there are any. */
  children?: ReactNode
}

/** "What is in my fridge": search, add, remove. The provider decides where the ids are kept. */
export function FridgePicker({ ids, onAdd, onRemove, onClear, children }: Props) {
  const [text, setText] = useState('')
  const [results, setResults] = useState<IngredientOption[]>()
  const { busy, error, run } = useAction()
  // Names by id. Saved ids only have numbers, so their names are loaded once; added ones are kept from the search.
  const [names, setNames] = useState<Record<number, IngredientOption>>({})

  const missingKey = ids.filter((id) => !names[id]).join(',')
  useEffect(() => {
    if (!missingKey) return
    const controller = new AbortController()
    api<IngredientOption[]>(`/api/ingredients?ids=${missingKey}`, { signal: controller.signal })
      .then((found) => setNames((old) => ({ ...old, ...Object.fromEntries(found.map((i) => [i.id, i])) })))
      .catch(() => {}) // the chips show a plain number, the fridge still works
    return () => controller.abort()
  }, [missingKey])

  const full = ids.length >= maxFridgeItems

  const search = () => run(async () => {
    const query = new URLSearchParams({ search: text.trim() })
    setResults(await api<IngredientOption[]>(`/api/ingredients?${query}`))
  })

  function add(ingredient: IngredientOption) {
    setNames((old) => ({ ...old, [ingredient.id]: ingredient }))
    onAdd(ingredient.id)
  }

  // Without a search, suggest the ingredients that the most dishes use (an empty search returns them).
  // The server sends more than we show, so adding one to the fridge brings the next one in its place.
  const common = useApi<IngredientOption[]>('/api/ingredients')
  const searched = text.trim() !== '' && results !== undefined
  const offered = (searched ? results : common.data)
    ?.filter((i) => !ids.includes(i.id))
    .slice(0, searched ? maxResults : maxSuggestions)

  return (
    <>
      <Panel>
        <View style={styles.search}>
          <TextInput
            accessibilityLabel="دوّر على مكوّن" placeholder="بصل، tomato…" placeholderTextColor={colors.inkSoft}
            cursorColor={colors.rim} selectionColor={colors.line} maxLength={100} inputMode="search" returnKeyType="search"
            value={text} onChangeText={setText} onSubmitEditing={() => void search()} style={styles.box}
          />
          <Button kind="primary" label="دوّر" disabled={busy} onPress={() => void search()} />
        </View>
        {error && <ErrorMessage>{error}</ErrorMessage>}
        {full && <Text style={type.hint}>وصلت للحد الأقصى ({maxFridgeItems} مكوّن). شيل حاجة عشان تزوّد.</Text>}
        {searched && offered?.length === 0 && (
          <Text style={type.hint}>{results.length === 0 ? 'مفيش نتايج.' : 'كل النتايج عندك في التلاجة.'}</Text>
        )}
        {offered && offered.length > 0 && (
          <View style={styles.offered}>
            <Text style={type.strong}>{searched ? 'النتايج' : 'ممكن يكون عندك'}</Text>
            <View style={styles.chips}>
              {offered.map((i) => <ChoiceChip key={i.id} icon="plus" label={i.name} disabled={full} onPress={() => add(i)} />)}
            </View>
          </View>
        )}
      </Panel>

      <Panel>
        <Text accessibilityRole="header" style={type.h2}>في التلاجة ({ids.length})</Text>
        {ids.length === 0 ? <Text style={type.hint}>فاضية. زوّد أول مكوّن.</Text> : (
          <>
            <View style={styles.chips}>
              {ids.map((id) => <Saved key={id} name={names[id]?.name ?? String(id)} onRemove={() => onRemove(id)} />)}
            </View>
            {children}
            <Button kind="danger" label="فضّي التلاجة" onPress={onClear} />
          </>
        )}
      </Panel>
    </>
  )
}

function Saved({ name, onRemove }: { name: string; onRemove: () => void }) {
  return (
    <View style={styles.saved}>
      <Text style={styles.name}>{name}</Text>
      <Pressable accessibilityRole="button" accessibilityLabel={`شيل ${name} من التلاجة`} onPress={onRemove} style={styles.remove}>
        <Icon name="close" size={18} color="#ffffff" />
      </Pressable>
    </View>
  )
}

const styles = StyleSheet.create({
  search: { flexDirection: 'row', alignItems: 'center', gap: 10 },
  box: {
    ...type.body, flex: 1, minHeight: touch, paddingHorizontal: 14, paddingVertical: 8,
    backgroundColor: colors.enamel, borderWidth: 2, borderColor: colors.field, borderRadius: 8,
  },
  offered: { gap: 10 },
  chips: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  saved: { flexDirection: 'row', alignItems: 'center', minHeight: touch, paddingStart: 16, backgroundColor: colors.rim, borderRadius: 99 },
  name: { ...type.strong, flexShrink: 1, fontSize: 15, color: '#ffffff' },
  remove: { width: touch, height: touch, alignItems: 'center', justifyContent: 'center' },
})
