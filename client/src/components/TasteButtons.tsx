import { useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../cart/CartContext'
import { Icon } from './Icon'

type Props = { dishId: string; myLiked: boolean | null; inCart: boolean }

/** Like / dislike and the cart button on the dish page. Visitors see a link to log in instead. */
export function TasteButtons({ dishId, myLiked, inCart }: Props) {
  const { role } = useAuth()
  const location = useLocation()
  const { refresh } = useCart()
  // Starts from what the server sent, then follows the user's clicks.
  const [liked, setLiked] = useState(myLiked)
  const [carted, setCarted] = useState(inCart)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  if (role === null) {
    return (
      <p className="taste-login">
        <Link to="/login" state={{ from: location.pathname }}>سجّل دخولك</Link> عشان تقول رأيك في الطبق وتحطه في السلة.
      </p>
    )
  }

  /** Runs one request; the buttons stay disabled until it ends, so a double click sends one request. */
  async function run(request: () => Promise<unknown>, onDone: () => void, special: Record<number, string> = {}) {
    setBusy(true)
    setError(undefined)
    try {
      await request()
      onDone()
    } catch (e) {
      setError(errorMessage(e, special))
    } finally {
      setBusy(false)
    }
  }

  /** Pressing the active button again clears the reaction. */
  function react(value: boolean) {
    const url = `/api/dishes/${dishId}/reaction`
    if (liked === value) void run(() => api(url, { method: 'DELETE' }), () => setLiked(null))
    else void run(() => api(url, { method: 'PUT', body: { liked: value } }), () => setLiked(value))
  }

  function toggleCart() {
    const url = `/api/cart/${dishId}`
    if (carted) void run(() => api(url, { method: 'DELETE' }), () => { setCarted(false); refresh() })
    else void run(() => api(url, { method: 'PUT' }), () => { setCarted(true); refresh() }, { 400: 'السلة فيها 30 طبق. شيل طبق منها الأول.' })
  }

  return (
    <div className="taste">
      <div className="taste-actions">
        <button type="button" className={carted ? 'cart-button' : 'cart-button hot'} disabled={busy} onClick={toggleCart}>
          {carted ? 'شيله من السلة' : 'حطه في السلة'}
        </button>
        {/* aria-pressed tells screen readers that this button stays on */}
        <button type="button" aria-pressed={liked === true} disabled={busy} onClick={() => react(true)}>
          <Icon name="like" /> بحبه
        </button>
        <button type="button" aria-pressed={liked === false} disabled={busy} onClick={() => react(false)}>
          <Icon name="dislike" /> مش بحبه
        </button>
      </div>
      {carted && <p className="taste-note">الطبق في <Link to="/cart">السلة</Link>.</p>}
      {error && <p className="taste-error" role="alert">{error}</p>}
    </div>
  )
}
