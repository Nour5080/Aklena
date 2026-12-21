import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import type { CartItem, EatResult } from '../api/types'
import { useApi } from '../api/useApi'
import { useCart } from '../cart/CartContext'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { Icon } from '../components/Icon'
import { ErrorMessage, Loading } from '../components/Message'
import { ShoppingList } from '../components/ShoppingList'

/**
 * The server's undo window (D-44). The countdown starts when the answer arrives, by the browser's clock,
 * because the two clocks can differ. The server still decides: a late undo gets a 400.
 */
const undoSeconds = 30

type Undo = { meal: EatResult; dishName: string; deadline: number }

export function Cart() {
  const cart = useApi<CartItem[]>('/api/cart')
  const { refresh } = useCart() // the number in the header
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [notice, setNotice] = useState<string>()
  const [undo, setUndo] = useState<Undo>()

  /** One request at a time: every button is disabled while it runs. */
  async function run(request: () => Promise<void>, special: Record<number, string> = {}) {
    setBusy(true)
    setError(undefined)
    setNotice(undefined)
    try {
      await request()
    } catch (e) {
      setError(errorMessage(e, special))
    } finally {
      setBusy(false)
      refresh()
    }
  }

  const remove = (item: CartItem) =>
    run(async () => {
      await api(`/api/cart/${item.dishId}`, { method: 'DELETE' })
      cart.reload()
    })

  const eat = (item: CartItem) =>
    run(async () => {
      const meal = await api<EatResult>(`/api/cart/${item.dishId}/eat`, { method: 'POST' })
      setUndo({ meal, dishName: item.nameAr, deadline: Date.now() + undoSeconds * 1000 })
      cart.reload()
    }, { 404: 'الطبق ده مابقاش في السلة. حدّث الصفحة.' })

  const undoMeal = () =>
    run(async () => {
      if (!undo) return
      try {
        await api(`/api/meals/${undo.meal.mealLogId}/undo`, { method: 'POST' })
        setNotice('رجّعنا السلة زي ما كانت.')
      } finally {
        setUndo(undefined) // done, or too late: the bar goes away either way
        cart.reload()
      }
    }, { 400: 'عدّى وقت التراجع، والأكلة اتسجلت.', 404: 'الأكلة دي اتلغت قبل كده.' })

  return (
    <>
      <h1 className="cloth-title">السلة</h1>
      {notice && <p className="message message-ok" role="status">{notice}</p>}
      {error && <ErrorMessage>{error}</ErrorMessage>}

      {cart.loading && <Loading />}
      {cart.error !== undefined && <ErrorMessage onRetry={cart.reload}>{errorMessage(cart.error)}</ErrorMessage>}
      {cart.data?.length === 0 && (
        <EmptyState title="السلة فاضية">
          <Link to="/dishes" className="button primary">دوّر على طبق</Link>
        </EmptyState>
      )}
      {cart.data && cart.data.length > 0 && (
        <div className="cart-page">
          <ul className="cart-items">
            {cart.data.map((item) => (
              <li key={item.dishId}>
                <DishImage url={item.imageUrl} name={item.nameAr} size="card" />
                <Link to={`/dishes/${item.dishId}`} className="item-name">{item.nameAr}</Link>
                <div className="item-actions">
                  <button type="button" className="hot" disabled={busy} onClick={() => eat(item)}>هناكله</button>
                  <button type="button" disabled={busy} onClick={() => remove(item)}>شيله</button>
                </div>
              </li>
            ))}
          </ul>
          {/* The key changes with the cart, so the list loads again after remove / eat. */}
          <ShoppingList key={cart.data.map((i) => i.dishId).join(',')} />
        </div>
      )}

      {undo && (
        <UndoBar
          key={undo.meal.mealLogId}
          dishName={undo.dishName}
          deadline={undo.deadline}
          busy={busy}
          onUndo={undoMeal}
          onExpire={() => setUndo(undefined)}
        />
      )}
    </>
  )
}

type UndoBarProps = { dishName: string; deadline: number; busy: boolean; onUndo: () => void; onExpire: () => void }

/** A bar at the bottom with a countdown. It hides itself when the time is up. */
function UndoBar({ dishName, deadline, busy, onUndo, onExpire }: UndoBarProps) {
  const [now, setNow] = useState(Date.now)
  const secondsLeft = Math.max(0, Math.ceil((deadline - now) / 1000))

  // Ticks once a second. The cleanup stops the timer when the bar goes away.
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(timer)
  }, [])

  useEffect(() => {
    if (secondsLeft === 0) onExpire()
  }, [secondsLeft, onExpire])

  return (
    <div className="undo-bar" role="status">
      <p>سجّلنا إنكم هتاكلوا {dishName}، وفضّينا السلة.</p>
      <button type="button" disabled={busy || secondsLeft === 0} onClick={onUndo}>
        <Icon name="undo" /> تراجع ({secondsLeft})
      </button>
    </div>
  )
}
