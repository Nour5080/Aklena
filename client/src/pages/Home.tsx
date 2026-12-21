import { useEffect, useRef, useState, type CSSProperties } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import type { DishDetails, DishSummary, PagedResult } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import tray from '../assets/tray.webp'
import { useCart } from '../cart/CartContext'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { Garnish } from '../components/Garnish'
import { Icon } from '../components/Icon'
import { IngredientLabel } from '../components/IngredientLabel'
import { ErrorMessage, Loading } from '../components/Message'
import { TasteLine } from '../components/TasteLine'
import { nameFit } from '../fit'
import { needsOf } from '../fridge'
import { useFridge } from '../fridgeContext'
import { factsLine, needsLine } from '../labels'
import { pickDish } from '../pickDish'

const platesOnTray = 5
const spinMs = 1600 // the same as .wheel-spinning in food.css

export function Home() {
  const [params] = useSearchParams()
  const top = useApi<PagedResult<DishSummary>>(`/api/dishes?pageSize=${platesOnTray}`)

  // The dish list used to live here, so old links with filters still work.
  if (params.size > 0) return <Navigate to={`/dishes?${params}`} replace />
  if (top.loading) return <Loading />
  if (!top.data) return <div className="wrap"><ErrorMessage onRetry={top.reload}>{errorMessage(top.error)}</ErrorMessage></div>
  if (top.data.items.length === 0) return <EmptyState title="لسه مفيش أطباق منشورة." />
  return <Tray initial={top.data.items} />
}

/** The remainder that stays positive: -1 of 5 is 4. */
const wrap = (n: number, size: number) => ((n % size) + size) % size

/** A round tray that turns: the dish at the top is the one on screen. */
function Tray({ initial }: { initial: DishSummary[] }) {
  const { role, userId } = useAuth()
  const navigate = useNavigate()
  const [dishes, setDishes] = useState(initial)
  // Counts steps and never wraps around, so the tray keeps turning the same way past the last dish.
  const [turn, setTurn] = useState(0)
  const [picking, setPicking] = useState(false)
  const [spinning, setSpinning] = useState(false)
  const [error, setError] = useState<string>()
  const timer = useRef<number>(undefined)
  useEffect(() => () => clearTimeout(timer.current), [])

  const size = dishes.length
  const current = dishes[wrap(turn, size)]
  // The list has no ingredients or reaction, so they come a moment later. The page works without them.
  const { data: details } = useApi<DishDetails>(`/api/dishes/${current.id}`)

  function step(by: number) {
    setError(undefined)
    setTurn(turn + by)
  }

  /** "اختارلي": the server picks, then the tray spins and stops on its answer. */
  async function pick() {
    setPicking(true)
    setError(undefined)
    try {
      const dish = await pickDish(userId, undefined, current.id)
      let index = dishes.findIndex((d) => d.id === dish.id)
      if (index < 0) {
        // Not on the tray: it takes the place furthest from the top, where the change is not seen.
        index = wrap(turn + Math.floor(size / 2), size)
        setDishes(dishes.map((d, i) => (i === index ? dish : d)))
      }
      setSpinning(true)
      setTurn(turn + size + wrap(index - turn, size)) // one full turn, then on to the dish
      const still = window.matchMedia('(prefers-reduced-motion: reduce)').matches
      timer.current = window.setTimeout(() => {
        setSpinning(false)
        setPicking(false)
      }, still ? 0 : spinMs)
    } catch (e) {
      setError(errorMessage(e, { 404: 'مفيش طبق نختاره: كل الأطباق مش بتحبها.' }))
      setPicking(false)
    }
  }

  return (
    <section className="home">
      <div className="home-text">
        <h1>هناكل إيه النهارده؟</h1>
        {/* Screen readers hear the new dish each time the tray stops. */}
        <p className="sr-only" aria-live="polite">{picking ? 'بنختار' : current.nameAr}</p>
        {picking
          ? <p className="home-name" style={nameFit('بنختار')}>بنختار</p>
          // key: a new dish starts clean, without the old dish's ingredients or error
          : <CurrentDish key={current.id} dish={current} details={details} />}
        {error && <p className="taste-error" role="alert">{error}</p>}
      </div>

      <div className={`wheel ${spinning ? 'wheel-spinning' : ''}`}>
        <img className="wheel-tray" src={tray} alt="" />
        {dishes.map((dish, index) => {
          const isCurrent = dish === current
          return (
            <button
              key={index} type="button" className="bare wheel-plate" data-current={isCurrent}
              style={{ '--angle': `${((turn - index) * 360) / size}deg` } as CSSProperties}
              // The arrows do the same for the keyboard, so only the top plate takes a Tab stop.
              tabIndex={isCurrent ? 0 : -1} disabled={picking}
              aria-label={isCurrent ? `افتح ${dish.nameAr}` : dish.nameAr}
              onClick={() => {
                if (isCurrent) navigate(`/dishes/${dish.id}`)
                else {
                  // The shorter way around.
                  const ahead = wrap(index - turn, size)
                  step(ahead > size / 2 ? ahead - size : ahead)
                }
              }}
            >
              <DishImage url={dish.imageUrl} name={dish.nameAr} />
            </button>
          )
        })}

        {!picking && details && <Garnish key={current.id} ingredients={details.ingredients} />}
        <div className="wheel-hub">
          {size > 1 && (
            <button type="button" className="bare wheel-arrow" aria-label="الطبق اللي قبله" disabled={picking} onClick={() => step(-1)}>
              <Icon name="right" size={24} />
            </button>
          )}
          {role === null
            ? <Link to="/login" className="wheel-pick">اختارلي</Link>
            : <button type="button" className="wheel-pick" disabled={picking} onClick={() => void pick()}>{picking ? 'ثانية' : 'اختارلي'}</button>}
          {size > 1 && (
            <button type="button" className="bare wheel-arrow" aria-label="الطبق اللي بعده" disabled={picking} onClick={() => step(1)}>
              <Icon name="left" size={24} />
            </button>
          )}
        </div>
      </div>
    </section>
  )
}

const maxChips = 8

function CurrentDish({ dish, details }: { dish: DishSummary; details: DishDetails | undefined }) {
  const { role } = useAuth()
  const { ids: fridge } = useFridge() // empty until it is loaded
  const needs = needsOf(details?.ingredients ?? [], fridge)

  return (
    <>
      <p className="home-name" style={nameFit(dish.nameAr)}>{dish.nameAr}</p>
      <p className="home-facts">{factsLine(dish)}</p>
      <div className="home-taste">
        {details && <TasteLine dishId={dish.id} liked={details.myLiked} />}
      </div>
      <div className="home-needs">
        {needs.length > 0 && (
          <>
            <p>{needsLine(needs, fridge.length === 0)}</p>
            <ul className="chips">
              {needs.slice(0, maxChips).map((n) => (
                <li key={n.mainId} className={`chip ${fridge.length === 0 ? 'chip-outline' : n.have ? '' : 'chip-missing'}`}>
                  <IngredientLabel name={n.name} isArabic={n.nameIsArabic} />
                </li>
              ))}
              {needs.length > maxChips && <li className="chip chip-plain">و{needs.length - maxChips} كمان</li>}
            </ul>
          </>
        )}
      </div>
      <div className="home-actions">
        {role === null
          ? <Link to={`/dishes/${dish.id}`} className="button primary">شوف الطبق</Link>
          : <AddToCart dishId={dish.id} />}
        {role === null
          ? <Link to="/login" className="button">سجّل دخول</Link>
          : <Link to={`/dishes/${dish.id}`} className="text-link">المكونات والطريقة</Link>}
      </div>
    </>
  )
}

function AddToCart({ dishId }: { dishId: string }) {
  const { ids, refresh } = useCart()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function add() {
    setBusy(true)
    setError(undefined)
    try {
      await api(`/api/cart/${dishId}`, { method: 'PUT' })
      refresh()
    } catch (e) {
      setError(errorMessage(e, { 400: 'السلة فيها 30 طبق. شيل طبق منها الأول.' }))
    } finally {
      setBusy(false)
    }
  }

  if (ids.includes(dishId)) return <Link to="/cart" className="button"><Icon name="check" /> في السلة</Link>
  return (
    <>
      <button type="button" className="primary" disabled={busy} onClick={() => void add()}>حطه في السلة</button>
      {error && <p className="taste-error" role="alert">{error}</p>}
    </>
  )
}
