import { useState } from 'react'
import { Link } from 'react-router-dom'
import { errorMessage } from '../api/client'
import type { ShoppingItem } from '../api/types'
import { useApi } from '../api/useApi'
import { toHave } from '../fridge'
import { useFridge } from '../fridgeContext'
import { IngredientLabel } from './IngredientLabel'
import { ErrorMessage, Loading } from './Message'

/** What the cart dishes need. The cart page gives it a new `key` when the cart changes, so it loads again. */
export function ShoppingList() {
  const { ids, ready } = useFridge()
  // The list is asked for once, after the fridge is known (an empty fridge while loading would ask twice).
  if (!ready) {
    return (
      <section className="panel shopping">
        <h2>قايمة المشتريات</h2>
        <Loading />
      </section>
    )
  }
  return <List fridge={ids} />
}

function List({ fridge: given }: { fridge: number[] }) {
  // Kept as it was when the list loaded: the fridge only changes on the fridge page.
  const [fridge] = useState(given)
  const list = useApi<ShoppingItem[]>(
    `/api/cart/shopping-list${fridge.length > 0 ? `?have=${toHave(fridge)}` : ''}`,
  )
  const [missingOnly, setMissingOnly] = useState(fridge.length > 0)

  const shown = list.data?.filter((item) => !missingOnly || !item.have)

  return (
    <section className="panel shopping">
      <h2>قايمة المشتريات</h2>
      {fridge.length > 0 && (
        <label className="check-label">
          <input type="checkbox" checked={missingOnly} onChange={(e) => setMissingOnly(e.target.checked)} />
          وريني الناقص بس
        </label>
      )}
      {list.loading && <Loading />}
      {list.error !== undefined && <ErrorMessage onRetry={list.reload}>{errorMessage(list.error)}</ErrorMessage>}
      {shown && shown.length === 0 && <p className="message">{list.data?.length ? 'عندك كل حاجة!' : 'مفيش مكونات لسه.'}</p>}
      {shown && shown.length > 0 && (
        <ul className="shopping-items">
          {shown.map((item) => (
            <li key={item.ingredientId}>
              <strong><IngredientLabel name={item.name} isArabic={item.nameIsArabic} /></strong>
              {item.have && <span className="badge badge-have">عندي ✓</span>}
              {item.isStaple && <span className="badge">أساسي</span>}
              <ul className="shopping-uses">
                {/* By position: one dish can use the same main ingredient twice (Onion, Red Onions). */}
                {item.uses.map((use, index) => (
                  <li key={index}>{use.dishNameAr}: {use.quantity ?? 'من غير كمية'}</li>
                ))}
              </ul>
            </li>
          ))}
        </ul>
      )}
      <p className="hint">الأطباق اللي لسه مالهاش مكونات مش ظاهرة هنا.</p>
      <Link to="/fridge" className="text-link">عدّل التلاجة</Link>
    </section>
  )
}
