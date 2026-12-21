import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '../api/client'
import type { Cuisine, DishSummary, Effort, MealTime, Region } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { Dialog } from '../components/Dialog'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { Icon } from '../components/Icon'
import { IngredientLabel } from '../components/IngredientLabel'
import { LoadMore } from '../components/LoadMore'
import { ErrorMessage, Loading } from '../components/Message'
import { PartyPickButton } from '../components/PartyPickButton'
import { toHave } from '../fridge'
import { useFridge } from '../fridgeContext'
import { effortLabels, mealLabels, minutesLabel, regionLabels } from '../labels'
import { usePartyPick } from '../partyPick'
import { pickDish } from '../pickDish'
import { useDishPages } from '../useDishPages'

const timeOptions = [15, 30, 60, 120]

export function Browse() {
  const [params] = useSearchParams()
  const { ready } = useFridge()
  // With the fridge filter on, wait for the fridge: asking without it would show the whole list first.
  return params.has('fridge') && !ready ? <Loading /> : <DishBrowser />
}

function DishBrowser() {
  // The filters live in the address, so Back and shared links keep them.
  const { role, userId } = useAuth()
  const party = usePartyPick() // null outside a party
  const base = party ? `/party/${party.code}/dishes` : '/dishes'
  const [params, setParams] = useSearchParams()
  const region = params.get('region') ?? ''
  const cuisineId = params.get('cuisineId') ?? ''
  const search = params.get('search') ?? ''
  const maxMinutes = params.get('maxMinutes') ?? ''
  const effort = params.get('effort') ?? ''
  const meal = params.get('meal') ?? ''
  // The address only says that the filter is on (`fridge=1`), never what is in the fridge: after a logout, Back or
  // the address itself would show it to whoever comes next (D-83). The ids come from the fridge of who is here now.
  const { ids: saved, ready: fridgeReady } = useFridge()
  const filterOn = params.has('fridge') && saved.length > 0
  const query = new URLSearchParams(params)
  query.delete('fridge')
  query.delete('have') // an old saved link, like `page`
  query.delete('page')
  if (filterOn) query.set('have', toHave(saved))
  const [sheetOpen, setSheetOpen] = useState(false) // phones only

  const cuisines = useApi<Cuisine[]>('/api/cuisines?onlyWithDishes=true')
  const dishes = useDishPages(query.toString(), userId)

  const regions = (Object.keys(regionLabels) as Region[]).filter((r) => cuisines.data?.some((c) => c.region === r))
  const countries = cuisines.data?.filter((c) => !region || c.region === region) ?? []

  /** Changes some filters; the list starts again. An empty value removes the filter. */
  function setFilters(changes: Record<string, string>) {
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const [name, value] of Object.entries(changes)) {
      if (value) next.set(name, value)
      else next.delete(name)
    }
    setParams(next)
  }

  // The same filters sit beside the list on wide screens and in a dialog on phones.
  const filters = (
    <>
      <Choices
        label="الوجبة" all="أي وجبة" value={meal}
        options={(Object.keys(mealLabels) as MealTime[]).map((m) => [m, mealLabels[m]])}
        onChange={(value) => setFilters({ meal: value })}
      />
      <Choices
        label="المنطقة" all="كل المناطق" value={region}
        options={regions.map((r) => [r, regionLabels[r]])}
        onChange={(value) => setFilters({ region: value, cuisineId: '' })}
      />
      <Choices
        label="البلد" all="كل البلاد" value={cuisineId}
        options={countries.map((c) => [String(c.id), c.nameAr])}
        onChange={(value) => setFilters({ cuisineId: value })}
      />
      <Choices
        label="الوقت" all="أي وقت" value={maxMinutes}
        options={timeOptions.map((n) => [String(n), `لحد ${minutesLabel(n)}`])}
        onChange={(value) => setFilters({ maxMinutes: value })}
      />
      <Choices
        label="المجهود" all="أي مجهود" value={effort}
        options={(Object.keys(effortLabels) as Effort[]).map((e) => [e, effortLabels[e]])}
        onChange={(value) => setFilters({ effort: value })}
      />
    </>
  )
  const active = [meal, region, cuisineId, maxMinutes, effort].filter(Boolean).length

  return (
    <div className="browse">
      <header className="browse-title">
        <h1>كل الأطباق</h1>
        <p className="hint">
          {filterOn ? 'مترتبة باللي عندك: الأقرب فوق.'
            : role === null ? (party ? 'مترتبة بالاسم.' : 'مترتبة بالاسم. سجّل دخول عشان تترتب على ذوقك.')
            : 'مترتبة على ذوقك: اللي بتحبه فوق، واللي أكلته قريب تحت.'}
        </p>
      </header>

      <div className="browse-search">
        {/* key: a new search from the address starts with a fresh box */}
        <SearchBox key={search} initial={search} onSearch={(text) => setFilters({ search: text })} />
        <button type="button" className="filter-button" onClick={() => setSheetOpen(true)}>
          <Icon name="filter" /> الفلاتر{active > 0 && ` (${active})`}
        </button>
      </div>

      <aside className="browse-side">
        <div className="browse-filters">{filters}</div>
        {/* The fridge page is outside the party, so inside one there is no link to it. */}
        {!party && (
          <Link to="/fridge" className="button primary fridge-link">
            عندي إيه في التلاجة؟ ({saved.length}) <Icon name="fridge" size={24} />
          </Link>
        )}
        {(!party || filterOn || saved.length > 0) && (
          <label className="check-label">
            <input
              type="checkbox"
              checked={filterOn}
              disabled={!fridgeReady || (!filterOn && saved.length === 0)}
              onChange={(e) => setFilters({ fridge: e.target.checked ? '1' : '' })}
            />
            وريني اللي أقدر أعمله باللي عندي
          </label>
        )}
        {role !== null && <PickForMe params={query} base={base} />}
      </aside>

      {sheetOpen && (
        <Dialog label="الفلاتر" className="sheet" onClose={() => setSheetOpen(false)}>
          <div className="sheet-head">
            <h2>الفلاتر</h2>
            <button type="button" className="bare icon-button" aria-label="اقفل الفلاتر" onClick={() => setSheetOpen(false)}>
              <Icon name="close" size={24} />
            </button>
          </div>
          {filters}
          <button type="button" className="primary" onClick={() => setSheetOpen(false)}>
            وريني الأطباق{dishes.started && ` (${dishes.total})`}
          </button>
        </Dialog>
      )}

      <div className="browse-list">
        {!dishes.started && dishes.error === undefined && <Loading />}
        {dishes.started && dishes.items.length === 0 && (
          <EmptyState
            title={filterOn ? 'مفيش طبق فيه حاجة من اللي عندك.'
              : params.size > 0 ? 'مفيش أطباق بالاختيارات دي.' : 'لسه مفيش أطباق منشورة.'}
          >
            {filterOn && !party && <Link to="/fridge" className="button">زوّد مكونات</Link>}
            {params.size > 0 && <button type="button" className="primary" onClick={() => setParams({})}>شيل الفلاتر</button>}
          </EmptyState>
        )}
        {dishes.items.length > 0 && (
          <ul className="dish-grid">
            {dishes.items.map((dish) => (
              <li key={dish.id} className={party ? 'dish-item' : undefined}>
                <Link to={`${base}/${dish.id}`} className="dish-card">
                  <DishImage url={dish.imageUrl} name={dish.nameAr} size="card" />
                  <h2>{dish.nameAr}</h2>
                  <p className="hint">
                    {dish.cuisineNameAr}
                    {dish.prepMinutes && `، ${minutesLabel(dish.prepMinutes)}`}
                  </p>
                  {typeof dish.matchPercent === 'number' && (
                    <p className="match">
                      {dish.missingCount === 0 ? 'عندك كل المكونات ✓' : `عندك ${dish.matchPercent}٪ من المكونات`}
                    </p>
                  )}
                  <Missing dish={dish} />
                </Link>
                {party && <PartyPickButton dishId={dish.id} nameAr={dish.nameAr} className="dish-pick" addClass="primary" />}
              </li>
            ))}
          </ul>
        )}
        {/* Under the dishes: a failed next page keeps the ones that are already here. */}
        {dishes.error !== undefined
          ? <ErrorMessage onRetry={dishes.retry}>{errorMessage(dishes.error)}</ErrorMessage>
          : dishes.hasMore && <LoadMore onVisible={dishes.more} />}
      </div>
    </div>
  )
}

const maxChips = 8

type ChoicesProps = {
  label: string
  all: string
  value: string
  /** [value, text] */
  options: [string, string][]
  onChange: (value: string) => void
}

/** One filter: a row of chips, or a drop-down when there are too many options (the countries). */
function Choices({ label, all, value, options, onChange }: ChoicesProps) {
  if (options.length > maxChips) {
    return (
      <label>
        {label}
        <select value={value} onChange={(e) => onChange(e.target.value)}>
          <option value="">{all}</option>
          {options.map(([v, text]) => <option key={v} value={v}>{text}</option>)}
        </select>
      </label>
    )
  }
  return (
    <div className="choices" role="group" aria-label={label}>
      <p className="label">{label}</p>
      {[['', all], ...options].map(([v, text]) => (
        // aria-pressed: screen readers say which chip is on
        <button key={v} type="button" className="chip chip-choice" aria-pressed={v === value} onClick={() => onChange(v)}>
          {text}
        </button>
      ))}
    </div>
  )
}

/** "ناقصك: …": the first missing ingredients, and how many more. Only with the fridge filter on. */
function Missing({ dish }: { dish: DishSummary }) {
  if (!dish.missing || dish.missing.length === 0) return null
  const more = (dish.missingCount ?? 0) - dish.missing.length
  return (
    <p className="missing">
      ناقصك:{' '}
      {dish.missing.map((i, index) => (
        <span key={i.id}>
          {index > 0 && '، '}
          <IngredientLabel name={i.name} isArabic={i.nameIsArabic} />
        </span>
      ))}
      {more > 0 && ` و${more} كمان`}
    </p>
  )
}

/** "اختارلي": the server picks a dish that fits the current filters, then we open it. */
function PickForMe({ params, base }: { params: URLSearchParams; base: string }) {
  const navigate = useNavigate()
  const { userId } = useAuth()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function pick() {
    setBusy(true)
    setError(undefined)
    // Every current filter counts, except the text search.
    const query = new URLSearchParams(params)
    query.delete('search')
    try {
      const dish = await pickDish(userId, query)
      navigate(`${base}/${dish.id}`)
    } catch (e) {
      setError(errorMessage(e, { 404: 'مفيش طبق يناسب الاختيارات دي (أو كلها مش بتحبها).' }))
      setBusy(false)
    }
  }

  return (
    <div className="pick">
      <button type="button" disabled={busy} onClick={() => void pick()}>
        {busy ? 'بنختار…' : 'اختارلي من دول'}
      </button>
      {error && <p className="taste-error" role="alert">{error}</p>}
    </div>
  )
}

function SearchBox({ initial, onSearch }: { initial: string; onSearch: (text: string) => void }) {
  const [text, setText] = useState(initial)

  function submit(event: FormEvent) {
    event.preventDefault() // stops the browser from reloading the page
    onSearch(text.trim())
  }

  return (
    <form role="search" className="search" onSubmit={submit}>
      <input
        type="search"
        aria-label="دوّر على طبق"
        placeholder="دوّر على طبق: كشري، pasta…"
        maxLength={200}
        value={text}
        onChange={(e) => setText(e.target.value)}
      />
      <button type="submit" className="primary">دوّر</button>
    </form>
  )
}
