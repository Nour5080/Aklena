import { type RefObject, useRef, useState } from 'react'
import { FlatList, RefreshControl, StyleSheet, Text, TextInput, useWindowDimensions, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { activeCount, dishQuery, noFilters, type Filters } from '@/dishes/filters'
import { pickDish } from '@/dishes/pickDish'
import { useDishPages } from '@/dishes/useDishPages'
import { useFridge } from '@/fridge/fridgeContext'
import { usePartyPick } from '@/party/partyPick'
import { errorMessage } from '@/shared/errors'
import type { Cuisine } from '@/shared/types'
import { colors, touch, type } from '@/theme'
import { useAction } from '@/useAction'
import { Button } from './Button'
import { ChoiceChip } from './Chip'
import { Cloth } from './Cloth'
import { DishCard } from './DishCard'
import { EmptyState } from './EmptyState'
import { FilterSheet } from './FilterSheet'
import { ErrorMessage, Loading } from './Message'
import { PartyPickButton } from './PartyPickButton'

const side = 16
const gap = 12
const narrowest = 156 // of a card, at the normal font size

type Props = {
  /** The filters it opens with. */
  start?: Partial<Filters>
  onOpen: (dishId: string) => void
  onFridge: () => void
}

/** The dish list with its search and filters. */
export function DishList({ start, onOpen, onFridge }: Props) {
  const { userId } = useAuth()
  const party = usePartyPick() // null outside a party
  const insets = useSafeAreaInsets()
  const { width, fontScale } = useWindowDimensions()
  const [filters, setFilters] = useState({ ...noFilters, ...start })
  const [sheetOpen, setSheetOpen] = useState(false)
  // What is typed in the search box. Outside the list, which starts again with other filters; a ref, so typing
  // does not render the list.
  const draft = useRef(filters.search)
  const { ids: fridge } = useFridge()
  const fridgeOn = filters.fridge && fridge.length > 0
  const query = dishQuery(filters, fridge)
  const dishes = useDishPages(query, userId)
  const cuisines = useApi<Cuisine[]>('/api/cuisines?onlyWithDishes=true')

  const active = activeCount(filters)
  const change = (changes: Partial<Filters>) => setFilters((old) => ({ ...old, ...changes }))

  // Bigger letters need wider cards, so with a large font there is one in a row.
  const room = width - insets.left - insets.right - 2 * side
  const columns = Math.max(1, Math.floor((room + gap) / (narrowest * fontScale + gap)))
  const cardWidth = Math.floor((room - gap * (columns - 1)) / columns)

  return (
    <Cloth cloth="plain">
      <FlatList
        // A list cannot change its number of columns, and other filters start again at the top.
        key={`${columns}|${query}`}
        data={dishes.items} keyExtractor={(dish) => dish.id} numColumns={columns}
        renderItem={({ item }) => (
          <View style={[styles.item, { width: cardWidth }]}>
            <DishCard dish={item} onPress={() => onOpen(item.id)} />
            <PartyPickButton dishId={item.id} nameAr={item.nameAr} addKind="primary" />
          </View>
        )}
        style={{ marginTop: insets.top }} contentContainerStyle={styles.content}
        columnWrapperStyle={columns > 1 ? styles.row : undefined}
        keyboardShouldPersistTaps="handled"
        onEndReached={dishes.more} onEndReachedThreshold={0.6}
        refreshControl={<RefreshControl refreshing={dishes.refreshing} onRefresh={dishes.refresh} colors={[colors.rim]} />}
        ListHeaderComponent={(
          <View style={styles.header}>
            <View>
              <Text accessibilityRole="header" style={type.h1}>كل الأطباق</Text>
              <Text style={type.hint}>
                {fridgeOn ? 'مترتبة باللي عندك: الأقرب فوق.'
                  : userId === null ? `مترتبة بالاسم.${party ? '' : ' سجّل دخول عشان تترتب على ذوقك.'}`
                  : 'مترتبة على ذوقك: اللي بتحبه فوق، واللي أكلته قريب تحت.'}
              </Text>
            </View>
            {dishes.refreshError !== undefined && (
              <ErrorMessage onRetry={dishes.retry}>{errorMessage(dishes.refreshError)}</ErrorMessage>
            )}
            <SearchBox draftRef={draft} onSearch={(search) => change({ search })} />
            <Button icon="filter" label={`الفلاتر${active > 0 ? ` (${active})` : ''}`} onPress={() => setSheetOpen(true)} />
            {/* The fridge's screen is outside the party. */}
            {!party && <Button icon="fridge" label={`عندي إيه في التلاجة؟ (${fridge.length})`} onPress={onFridge} />}
            {fridge.length > 0 && (
              <ChoiceChip
                icon={fridgeOn ? 'check' : undefined} label="وريني اللي أقدر أعمله باللي عندي"
                selected={fridgeOn} onPress={() => change({ fridge: !fridgeOn })}
              />
            )}
            {userId !== null && (
              // Every filter counts, except the text search. key: other filters start without the last error.
              <PickForMe key={query} userId={userId} query={dishQuery({ ...filters, search: '' }, fridge)} onOpen={onOpen} />
            )}
          </View>
        )}
        ListEmptyComponent={dishes.started ? (
          <EmptyState
            title={fridgeOn ? 'مفيش طبق فيه حاجة من اللي عندك.'
              : query ? 'مفيش أطباق بالاختيارات دي.' : 'لسه مفيش أطباق منشورة.'}
          >
            {fridgeOn && !party && <Button label="زوّد مكونات" onPress={onFridge} />}
            {query !== '' && <Button kind="primary" label="شيل الفلاتر" onPress={() => { draft.current = ''; setFilters(noFilters) }} />}
          </EmptyState>
        ) : undefined}
        // Under the dishes: a failed next page keeps the ones that are already here.
        ListFooterComponent={dishes.error !== undefined
          ? <ErrorMessage onRetry={dishes.retry}>{errorMessage(dishes.error)}</ErrorMessage>
          : !dishes.started || dishes.hasMore ? <Loading /> : undefined}
      />
      {sheetOpen && (
        <FilterSheet
          filters={filters} cuisines={cuisines.data ?? []} total={dishes.started ? dishes.total : undefined}
          onChange={change} onClose={() => setSheetOpen(false)}
        />
      )}
    </Cloth>
  )
}

/** "اختارلي": the server picks a dish that fits the filters, then it opens. */
function PickForMe({ userId, query, onOpen }: { userId: string; query: string; onOpen: (dishId: string) => void }) {
  const { busy, error, run } = useAction()
  const pick = () => run(async () => {
    const dish = await pickDish(userId, new URLSearchParams(query))
    onOpen(dish.id)
  }, (e) => errorMessage(e, { 404: 'مفيش طبق يناسب الاختيارات دي (أو كلها مش بتحبها).' }))
  return (
    <>
      <Button label={busy ? 'بنختار…' : 'اختارلي من دول'} disabled={busy} onPress={() => void pick()} />
      {error && <ErrorMessage>{error}</ErrorMessage>}
    </>
  )
}

function SearchBox({ draftRef, onSearch }: { draftRef: RefObject<string>; onSearch: (text: string) => void }) {
  // oxlint-disable-next-line react/refs -- read once, when the box appears again
  const [text, setText] = useState(() => draftRef.current)
  const write = (value: string) => {
    draftRef.current = value
    setText(value)
  }
  const send = () => {
    const sent = text.trim()
    write(sent)
    onSearch(sent)
  }
  return (
    <TextInput
      accessibilityLabel="دوّر على طبق" placeholder="دوّر على طبق: كشري، pasta…" placeholderTextColor={colors.inkSoft}
      cursorColor={colors.rim} selectionColor={colors.line} maxLength={200} inputMode="search" returnKeyType="search"
      value={text} onChangeText={write} onSubmitEditing={send} style={styles.search}
    />
  )
}

const styles = StyleSheet.create({
  content: { gap, paddingHorizontal: side, paddingTop: 16, paddingBottom: 32 },
  row: { gap },
  item: { gap: 6 },
  header: { gap: 12, marginBottom: 4 },
  search: {
    ...type.body, minHeight: touch, paddingHorizontal: 16, paddingVertical: 8,
    backgroundColor: colors.enamel, borderWidth: 2, borderColor: colors.field, borderRadius: 8,
  },
})
