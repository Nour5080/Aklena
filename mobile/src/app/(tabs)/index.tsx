import { useRouter } from 'expo-router'
import { useCallback, useState } from 'react'
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { AddToCart } from '@/components/AddToCart'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { Garnish } from '@/components/Garnish'
import { ErrorMessage, Loading } from '@/components/Message'
import { Screen } from '@/components/Screen'
import { TasteLine } from '@/components/TasteLine'
import { Wheel } from '@/components/Wheel'
import { pickDish } from '@/dishes/pickDish'
import { placeOnWheel, wrap } from '@/dishes/wheel'
import { nameSize } from '@/fit'
import { errorMessage } from '@/shared/errors'
import { factsLine } from '@/shared/labels'
import type { DishDetails, DishSummary, PagedResult } from '@/shared/types'
import { colors, type } from '@/theme'
import { useAction } from '@/useAction'
import { useOnReturn } from '@/useOnReturn'
import { spinMs, useWheel } from '@/useWheel'

const platesOnTray = 5

export default function Home() {
  const { userId } = useAuth()
  const top = useApi<PagedResult<DishSummary>>(`/api/dishes?pageSize=${platesOnTray}`)
  // This screen stays alive behind the others, and what is done there changes the order.
  useOnReturn(top.refresh)

  const dishes = top.data?.items
  return (
    <Screen cloth="cotton">
      {top.loading && <Loading />}
      {top.error !== undefined && <ErrorMessage onRetry={top.reload}>{errorMessage(top.error)}</ErrorMessage>}
      {dishes?.length === 0 && <EmptyState title="لسه مفيش أطباق منشورة." />}
      {/* key: another person, or another top 5, starts with a new tray */}
      {dishes && dishes.length > 0 && <Tray key={[userId, ...dishes.map((d) => d.id)].join()} initial={dishes} />}
    </Screen>
  )
}

function Tray({ initial }: { initial: DishSummary[] }) {
  const { userId } = useAuth()
  const router = useRouter()
  const { width, height } = useWindowDimensions()
  const [dishes, setDishes] = useState(initial)
  const [turn, setTurn] = useState(0)
  const { position, still, turnTo } = useWheel()
  const { busy: picking, error, setError, run } = useAction()

  const current = dishes[wrap(turn, dishes.length)]!
  // The list has no ingredients or reaction, so they come a moment later. The screen works without them.
  const { data: details, refresh } = useApi<DishDetails>(`/api/dishes/${current.id}`)
  useOnReturn(refresh)

  const step = useCallback((to: number) => {
    setError(undefined)
    setTurn(to)
    turnTo(to)
  }, [setError, turnTo])

  /** "اختارلي": the server picks, then the tray spins and stops on its answer. */
  const pick = () => run(async () => {
    const next = placeOnWheel(dishes, await pickDish(userId, undefined, current.id), turn)
    setDishes(next.dishes)
    setTurn(next.turn)
    turnTo(next.turn, spinMs)
    if (!still) await new Promise((resolve) => setTimeout(resolve, spinMs))
  }, (e) => errorMessage(e, { 404: 'مفيش طبق نختاره: كل الأطباق مش بتحبها.' }))

  // As big as the width allows, but the buttons under the tray stay on the screen of a normal phone.
  const plate = Math.max(width * 0.6, Math.min(width * 0.815, (height - 370) / 1.5, 400))
  const name = picking ? 'بنختار' : current.nameAr
  const open = (dish: DishSummary) => router.push({ pathname: '/dishes/[id]', params: { id: dish.id } })

  return (
    <>
      <View style={styles.text}>
        <Text accessibilityRole="header" style={type.strong}>هناكل إيه النهارده؟</Text>
        {/* Screen readers say the new dish each time the tray stops. The size follows the screen, not the font size. */}
        <Text
          accessibilityLiveRegion="polite" allowFontScaling={false} numberOfLines={2} adjustsFontSizeToFit
          style={[styles.name, { fontSize: Math.min(64, nameSize(name, width - 40)) }]}
        >
          {name}
        </Text>
        <Text style={[type.strong, styles.center]}>{picking ? ' ' : factsLine(current)}</Text>
        <View style={styles.taste}>{!picking && details && <TasteLine dishId={current.id} liked={details.myLiked} />}</View>
      </View>

      <View style={styles.bleed}>
        <Wheel
          dishes={dishes} turn={turn} position={position} plate={plate} busy={picking}
          onTurn={step} onOpen={open} onPick={() => (userId === null ? router.push('/login') : void pick())}
        >
          {!picking && details && <Garnish key={current.id} ingredients={details.ingredients} plate={plate} />}
        </Wheel>
      </View>

      <View style={styles.sheet}>
        {error && <ErrorMessage>{error}</ErrorMessage>}
        <View style={styles.actions}>
          {userId === null ? (
            <>
              <Button kind="primary" label="شوف الطبق" disabled={picking} onPress={() => open(current)} />
              <Button label="سجّل دخول" onPress={() => router.push('/login')} />
            </>
          ) : (
            <>
              {/* key: another dish starts without the error of the one before */}
              <AddToCart key={current.id} dishId={current.id} disabled={picking} />
              <Button label="المكونات والطريقة" disabled={picking} onPress={() => open(current)} />
            </>
          )}
        </View>
      </View>
    </>
  )
}

const styles = StyleSheet.create({
  text: { alignItems: 'center' },
  center: { textAlign: 'center' },
  // Always the same height, so the tray stays where it is; a name in two lines gets smaller letters.
  name: { ...type.h1, alignSelf: 'stretch', height: 116, textAlign: 'center', textAlignVertical: 'center' },
  taste: { minHeight: 26, alignItems: 'center' },
  bleed: { marginHorizontal: -20, marginVertical: -18 },
  // The white table under the tray, down to the end of the screen.
  sheet: { flexGrow: 1, gap: 12, marginHorizontal: -20, marginBottom: -32, paddingHorizontal: 20, paddingVertical: 16, backgroundColor: colors.enamel },
  actions: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'center', gap: 10 },
})
