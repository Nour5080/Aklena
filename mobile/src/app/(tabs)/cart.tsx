import { useRouter } from 'expo-router'
import { useCallback, useState } from 'react'
import { Pressable, StyleSheet, Text, View } from 'react-native'
import { api } from '@/api/client'
import { useApi } from '@/api/useApi'
import { useCart } from '@/cart/CartContext'
import { undoSeconds } from '@/cart/undo'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { ErrorMessage, Loading, OkMessage } from '@/components/Message'
import { NeedsLogin } from '@/components/NeedsLogin'
import { Plate } from '@/components/Plate'
import { Screen } from '@/components/Screen'
import { ShoppingList } from '@/components/ShoppingList'
import { UndoBar } from '@/components/UndoBar'
import { listLink } from '@/dishes/listLink'
import { ApiError, errorMessage } from '@/shared/errors'
import type { CartItem, EatResult } from '@/shared/types'
import { colors, touch, type } from '@/theme'
import { useAction } from '@/useAction'
import { useOnReturn } from '@/useOnReturn'
import { useOpen } from '@/useOpen'

type Undo = { meal: EatResult; dishName: string; deadline: number }

export default function Cart() {
  return <NeedsLogin><CartScreen /></NeedsLogin>
}

function CartScreen() {
  const router = useRouter()
  const openScreen = useOpen()
  const { data: items, error: loadError, loading, put, refresh, reload } = useApi<CartItem[]>('/api/cart')
  const { refresh: refreshBadge } = useCart()
  const { busy, error, setError, run } = useAction()
  const [notice, setNotice] = useState<string>()
  const [undo, setUndo] = useState<Undo>()

  // Dishes are added on other screens, and the last message is old by then.
  useOnReturn(useCallback(() => {
    setNotice(undefined)
    setError(undefined)
    refresh()
    refreshBadge()
  }, [refresh, refreshBadge, setError]))

  /** One request at a time: every button is disabled while it runs. After it, the real cart is loaded, also when it failed. */
  function change(request: () => Promise<void>, special: Record<number, string> = {}) {
    setNotice(undefined)
    void run(async () => {
      try {
        await request()
      } finally {
        refresh()
        refreshBadge()
      }
    }, (e) => errorMessage(e, special))
  }

  const remove = (item: CartItem) => change(async () => {
    await api(`/api/cart/${item.dishId}`, { method: 'DELETE' })
    put(items!.filter((other) => other.dishId !== item.dishId))
  })

  const eat = (item: CartItem) => change(async () => {
    const meal = await api<EatResult>(`/api/cart/${item.dishId}/eat`, { method: 'POST' })
    setUndo({ meal, dishName: item.nameAr, deadline: Date.now() + undoSeconds * 1000 })
    put([])
  }, { 404: 'الطبق ده مابقاش في السلة.' })

  const undoMeal = ({ meal }: Undo) => change(async () => {
    try {
      await api(`/api/meals/${meal.mealLogId}/undo`, { method: 'POST' })
    } catch (e) {
      // Too late, or done before. After any other error, like no connection, the bar stays for another try.
      if (e instanceof ApiError && (e.status === 400 || e.status === 404)) setUndo(undefined)
      throw e
    }
    setUndo(undefined)
    setNotice('رجّعنا السلة زي ما كانت.')
  }, { 400: 'عدّى وقت التراجع، والأكلة اتسجلت.', 404: 'الأكلة دي اتلغت قبل كده.' })

  const forgetUndo = useCallback(() => setUndo(undefined), [])

  return (
    <Screen
      cloth="gingham"
      footer={undo && (
        <UndoBar
          key={undo.meal.mealLogId} dishName={undo.dishName} deadline={undo.deadline} busy={busy}
          onUndo={() => undoMeal(undo)} onExpire={forgetUndo}
        />
      )}
    >
      <Text accessibilityRole="header" style={type.h1}>السلة</Text>
      {notice && <OkMessage>{notice}</OkMessage>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {loading && <Loading />}
      {loadError !== undefined && <ErrorMessage onRetry={reload}>{errorMessage(loadError)}</ErrorMessage>}
      {items?.length === 0 && (
        <EmptyState title="السلة فاضية">
          <Button kind="primary" label="دوّر على طبق" onPress={() => router.navigate(listLink())} />
        </EmptyState>
      )}
      {items && items.length > 0 && (
        <>
          <View style={styles.items}>
            {items.map((item) => (
              <View key={item.dishId} style={styles.item}>
                <View style={styles.plate}><Plate url={item.imageUrl} name={item.nameAr} size="card" /></View>
                <View style={styles.side}>
                  <Pressable
                    accessibilityRole="link" style={styles.nameBox}
                    onPress={() => openScreen({ pathname: '/dishes/[id]', params: { id: item.dishId } })}
                  >
                    <Text style={type.h3}>{item.nameAr}</Text>
                  </Pressable>
                  <View style={styles.actions}>
                    <Button kind="hot" label="هناكله" disabled={busy} onPress={() => eat(item)} />
                    <Button label="شيله" disabled={busy} onPress={() => remove(item)} />
                  </View>
                </View>
              </View>
            ))}
          </View>
          {/* key: other dishes, so the list is loaded again. */}
          <ShoppingList key={items.map((item) => item.dishId).join()} />
        </>
      )}
    </Screen>
  )
}

const styles = StyleSheet.create({
  items: { gap: 14 },
  item: {
    flexDirection: 'row', alignItems: 'center', gap: 16, padding: 14,
    backgroundColor: colors.enamel, borderRadius: 14, boxShadow: '0px 6px 14px rgba(20, 35, 61, 0.18)',
  },
  plate: { width: 96 },
  side: { flex: 1, gap: 4 },
  nameBox: { minHeight: touch, justifyContent: 'center' },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
})
