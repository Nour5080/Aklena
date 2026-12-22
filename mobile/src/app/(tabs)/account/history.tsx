import { useRouter } from 'expo-router'
import { useState } from 'react'
import { Pressable, StyleSheet, Text, View } from 'react-native'
import { useApi } from '@/api/useApi'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { ErrorMessage, Loading } from '@/components/Message'
import { NeedsLogin } from '@/components/NeedsLogin'
import { Pager } from '@/components/Pager'
import { Plate } from '@/components/Plate'
import { Screen } from '@/components/Screen'
import { listLink } from '@/dishes/listLink'
import { errorMessage } from '@/shared/errors'
import { dateTimeLabel, mealSourceLabels } from '@/shared/labels'
import type { MealLog, PagedResult } from '@/shared/types'
import { colors, type } from '@/theme'
import { useOnReturn } from '@/useOnReturn'
import { useOpen } from '@/useOpen'

export default function History() {
  return <NeedsLogin back><HistoryScreen /></NeedsLogin>
}

function HistoryScreen() {
  const router = useRouter()
  const openScreen = useOpen()
  const [page, setPage] = useState(1)
  const { data, error, loading, refresh, reload } = useApi<PagedResult<MealLog>>(`/api/meals?page=${page}`)
  useOnReturn(refresh) // this screen stays alive while a meal is recorded or undone in the cart

  const pages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1
  // An undone meal can take the last page away.
  if (data && page > pages) setPage(pages)

  return (
    <Screen cloth="gingham" back>
      <Text accessibilityRole="header" style={type.h1}>أكلت إيه</Text>
      {loading && <Loading />}
      {error !== undefined && <ErrorMessage onRetry={reload}>{errorMessage(error)}</ErrorMessage>}
      {data?.totalCount === 0 && (
        <EmptyState title="لسه مسجلتش أي أكلة">
          <Text style={[type.hint, styles.center]}>لما تدوس "هناكله" في السلة، هتظهر هنا.</Text>
          <Button kind="primary" label="دوّر على طبق" onPress={() => router.navigate(listLink())} />
        </EmptyState>
      )}
      {data && data.items.length > 0 && (
        <>
          <View style={styles.meals}>
            {data.items.map((meal) => (
              <Pressable
                key={meal.id} accessibilityRole="link" style={({ pressed }) => [styles.meal, pressed && styles.pressed]}
                onPress={() => openScreen({ pathname: '/dishes/[id]', params: { id: meal.dishId } })}
              >
                <View style={styles.plate}><Plate url={meal.imageUrl} name={meal.dishNameAr} size="card" /></View>
                <View style={styles.side}>
                  <Text style={type.h3}>{meal.dishNameAr}</Text>
                  <Text style={type.hint}>{dateTimeLabel(meal.eatenAtUtc)}، {mealSourceLabels[meal.source]}</Text>
                </View>
              </Pressable>
            ))}
          </View>
          <Pager page={page} pages={pages} onChange={setPage} />
        </>
      )}
    </Screen>
  )
}

const styles = StyleSheet.create({
  center: { textAlign: 'center' },
  meals: { gap: 12 },
  meal: { flexDirection: 'row', alignItems: 'center', gap: 16, paddingHorizontal: 14, paddingVertical: 10, backgroundColor: colors.enamel, borderRadius: 14 },
  pressed: { backgroundColor: colors.sky },
  plate: { width: 76 },
  side: { flex: 1 },
})
