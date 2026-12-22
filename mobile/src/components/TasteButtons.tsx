import { useRouter } from 'expo-router'
import { useState } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { api } from '@/api/client'
import { useAuth } from '@/auth/AuthContext'
import { useCart } from '@/cart/CartContext'
import { errorMessage } from '@/shared/errors'
import { type } from '@/theme'
import { useAction } from '@/useAction'
import { useOpen } from '@/useOpen'
import { Button } from './Button'
import { ErrorMessage } from './Message'
import { TextLink } from './TextLink'

type Props = { dishId: string; myLiked: boolean | null; inCart: boolean }

/** Like, dislike and the cart button on the dish page. Visitors see a button to log in instead. */
export function TasteButtons({ dishId, myLiked, inCart }: Props) {
  const { userId } = useAuth()
  const router = useRouter()
  const openScreen = useOpen()
  const { refresh } = useCart()
  const { busy, error, run } = useAction()
  // Starts from what the server sent, then follows the user's taps.
  const [liked, setLiked] = useState(myLiked)
  const [carted, setCarted] = useState(inCart)

  if (userId === null) {
    return (
      <View style={styles.taste}>
        <Text style={type.hint}>سجّل دخولك عشان تقول رأيك في الطبق وتحطه في السلة.</Text>
        <Button kind="primary" label="دخول" onPress={() => openScreen('/login')} />
      </View>
    )
  }

  /** Pressing the active button again clears the reaction. */
  const react = (value: boolean) => run(async () => {
    const url = `/api/dishes/${dishId}/reaction`
    if (liked === value) await api(url, { method: 'DELETE' })
    else await api(url, { method: 'PUT', body: { liked: value } })
    setLiked(liked === value ? null : value)
  })

  const toggleCart = () => run(async () => {
    await api(`/api/cart/${dishId}`, { method: carted ? 'DELETE' : 'PUT' })
    setCarted(!carted)
    refresh()
  }, (e) => errorMessage(e, carted ? {} : { 400: 'السلة فيها 30 طبق. شيل طبق منها الأول.' }))

  return (
    <View style={styles.taste}>
      <Button kind={carted ? 'plain' : 'hot'} label={carted ? 'شيله من السلة' : 'حطه في السلة'} disabled={busy} onPress={() => void toggleCart()} />
      <View style={styles.opinions}>
        <View style={styles.half}>
          <Button icon="like" label="بحبه" kind={liked === true ? 'primary' : 'plain'} selected={liked === true} disabled={busy} onPress={() => void react(true)} />
        </View>
        <View style={styles.half}>
          <Button icon="dislike" label="مش بحبه" kind={liked === false ? 'primary' : 'plain'} selected={liked === false} disabled={busy} onPress={() => void react(false)} />
        </View>
      </View>
      {carted && <Text style={type.hint}>الطبق في <TextLink label="السلة" onPress={() => router.dismissTo('/cart')} />.</Text>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
    </View>
  )
}

const styles = StyleSheet.create({
  taste: { gap: 10 },
  opinions: { flexDirection: 'row', gap: 10 },
  half: { flex: 1 },
})
