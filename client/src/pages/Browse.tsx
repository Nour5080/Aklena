import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import type { Cuisine, DishSummary, Effort, PagedResult, Region } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { DishImage } from '../components/DishImage'
import { Fridge, IngredientLabel } from '../components/FridgePicker'
import { ErrorMessage, Loading } from '../components/Message'
import { Pager } from '../components/Pager'
import { fromHave, loadFridge, saveFridge, toHave } from '../fridge'
import { effortLabels, minutesLabel, regionLabels } from '../labels'

const timeOptions = [15, 30, 60, 120]

export function Browse() {
  // The filters live in the address, so Back and shared links keep them.
  const { role } = useAuth()
  const [params, setParams] = useSearchParams()
  const region = params.get('region') ?? ''
  const cuisineId = params.get('cuisineId') ?? ''
  const search = params.get('search') ?? ''
  const maxMinutes = params.get('maxMinutes') ?? ''
  const effort = params.get('effort') ?? ''
  const have = params.get('have') ?? ''
  // The fridge is saved in this browser; the filter is on only while the address has `have`.
  const [saved, setSaved] = useState(loadFridge)
  const filterOn = have !== ''

  const cuisines = useApi<Cuisine[]>('/api/cuisines?onlyWithDishes=true')
  const dishes = useApi<PagedResult<DishSummary>>(`/api/dishes?${params}`)

  const regions = (Object.keys(regionLabels) as Region[]).filter((r) => cuisines.data?.some((c) => c.region === r))
  const countries = cuisines.data?.filter((c) => !region || c.region === region) ?? []

  /** Changes some filters and goes back to the first page. An empty value removes the filter. */
  function setFilters(changes: Record<string, string>) {
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const [name, value] of Object.entries(changes)) {
      if (value) next.set(name, value)
      else next.delete(name)
    }
    setParams(next)
  }

  /** Chips edited: always saved; the address changes too only while the filter is on. */
  function changeFridge(ids: number[]) {
    saveFridge(ids)
    setSaved(ids)
    if (filterOn) setFilters({ have: toHave(ids) })
  }

  function goToPage(page: number) {
    const next = new URLSearchParams(params)
    next.set('page', String(page))
    setParams(next)
    window.scrollTo({ top: 0 })
  }

  return (
    <>
      <section className="browse-head">
        <h1>هناكل إيه النهارده؟</h1>
        {role !== null && <p className="browse-hint">مترتبة على ذوقك: اللي بتحبه فوق، واللي أكلته قريب تحت.</p>}
        {/* key: a new search from the address starts with a fresh box */}
        <SearchBox key={search} initial={search} onSearch={(text) => setFilters({ search: text })} />
        <div className="filters">
          <label>
            المنطقة
            <select value={region} onChange={(e) => setFilters({ region: e.target.value, cuisineId: '' })}>
              <option value="">كل المناطق</option>
              {regions.map((r) => <option key={r} value={r}>{regionLabels[r]}</option>)}
            </select>
          </label>
          <label>
            البلد
            <select value={cuisineId} onChange={(e) => setFilters({ cuisineId: e.target.value })}>
              <option value="">كل البلاد</option>
              {countries.map((c) => <option key={c.id} value={c.id}>{c.nameAr}</option>)}
            </select>
          </label>
          <label>
            الوقت
            <select value={maxMinutes} onChange={(e) => setFilters({ maxMinutes: e.target.value })}>
              <option value="">أي وقت</option>
              {timeOptions.map((n) => <option key={n} value={n}>لحد {minutesLabel(n)}</option>)}
            </select>
          </label>
          <label>
            المجهود
            <select value={effort} onChange={(e) => setFilters({ effort: e.target.value })}>
              <option value="">أي مجهود</option>
              {(Object.keys(effortLabels) as Effort[]).map((e) => <option key={e} value={e}>{effortLabels[e]}</option>)}
            </select>
          </label>
        </div>
        <Fridge ids={filterOn ? fromHave(have) : saved} onChange={changeFridge} />
        <label className="check-label">
          <input
            type="checkbox"
            checked={filterOn}
            disabled={!filterOn && saved.length === 0}
            onChange={(e) => setFilters({ have: e.target.checked ? toHave(saved) : '' })}
          />
          وريني اللي أقدر أعمله باللي عندي
        </label>
        {role !== null && <PickForMe params={params} />}
      </section>

      {dishes.loading && <Loading />}
      {dishes.error !== undefined && (
        <ErrorMessage onRetry={dishes.reload}>{errorMessage(dishes.error)}</ErrorMessage>
      )}
      {dishes.data && dishes.data.items.length === 0 && (
        <div className="message">
          <p>
            {filterOn
              ? 'مفيش طبق فيه حاجة من اللي عندك. جرّب تزوّد مكونات أو شيل فلتر التلاجة.'
              : params.size > 0 ? 'مفيش أطباق بالاختيارات دي.' : 'لسه مفيش أطباق منشورة.'}
          </p>
          {params.size > 0 && <button type="button" onClick={() => setParams({})}>شيل الفلاتر</button>}
        </div>
      )}
      {dishes.data && dishes.data.items.length > 0 && (
        <>
          <ul className="dish-grid">
            {dishes.data.items.map((dish) => (
              <li key={dish.id}>
                <Link to={`/dishes/${dish.id}`} className="dish-card">
                  <DishImage url={dish.imageUrl} name={dish.nameAr} />
                  <h2>{dish.nameAr}</h2>
                  <p>
                    {dish.cuisineNameAr}
                    {dish.prepMinutes && ` · ${minutesLabel(dish.prepMinutes)}`}
                  </p>
                  {typeof dish.matchPercent === 'number' && (
                    <p className="match-badge">
                      {dish.missingCount === 0 ? 'عندك كل المكونات ✓' : `عندك ${dish.matchPercent}٪ من المكونات`}
                    </p>
                  )}
                  <Missing dish={dish} />
                </Link>
              </li>
            ))}
          </ul>
          <Pager {...dishes.data} onChange={goToPage} />
        </>
      )}
    </>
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

/** "اختارلي": the server picks among the user's top 5 for the current filters, then we open it. */
function PickForMe({ params }: { params: URLSearchParams }) {
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function pick() {
    setBusy(true)
    setError(undefined)
    // Every current filter counts, except the text search and the page.
    const query = new URLSearchParams(params)
    query.delete('search')
    query.delete('page')
    try {
      const dish = await api<DishSummary>(`/api/dishes/pick?${query}`)
      navigate(`/dishes/${dish.id}`)
    } catch (e) {
      setError(errorMessage(e, { 404: 'مفيش طبق يناسب الاختيارات دي (أو كلها مش بتحبها).' }))
      setBusy(false)
    }
  }

  return (
    <div className="pick">
      <button type="button" className="primary" disabled={busy} onClick={pick}>
        {busy ? 'بنختار…' : '🎲 اختارلي'}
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
