import { useRouter } from 'expo-router'
import { api } from '@/api/client'
import { useCart } from '@/cart/CartContext'
import { errorMessage } from '@/shared/errors'
import { useAction } from '@/useAction'
import { Button } from './Button'
import { ErrorMessage } from './Message'

/** The cart button of the home screen: once the dish is in, it opens the cart. */
export function AddToCart({ dishId, disabled }: { dishId: string; disabled: boolean }) {
  const router = useRouter()
  const { ids, refresh } = useCart()
  const { busy, error, run } = useAction()

  if (ids.includes(dishId)) return <Button icon="check" label="في السلة" disabled={disabled} onPress={() => router.navigate('/cart')} />

  const add = () => run(async () => {
    await api(`/api/cart/${dishId}`, { method: 'PUT' })
    refresh()
  }, (e) => errorMessage(e, { 400: 'السلة فيها 30 طبق. شيل طبق منها الأول.' }))

  return (
    <>
      <Button kind="primary" label="حطه في السلة" disabled={disabled || busy} onPress={() => void add()} />
      {error && <ErrorMessage>{error}</ErrorMessage>}
    </>
  )
}
