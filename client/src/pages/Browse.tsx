import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { api, errorMessage } from '../api/client'
import type { Cuisine, DishSummary, PagedResult, Region } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { DishImage } from '../components/DishImage'
import { ErrorMessage, Loading } from '../components/Message'
import { Pager } from '../components/Pager'
import { minutesLabel, regionLabels } from '../labels'

export function Browse() {
  // The filters live in the address, so Back and shared links keep them.
  const { role } = useAuth()
  const [params, setParams] = useSearchParams()
  const region = params.get('region') ?? ''
  const cuisineId = params.get('cuisineId') ?? ''
  const search = params.get('search') ?? ''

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
        </div>
        {role !== null && <PickForMe region={region} cuisineId={cuisineId} />}
      </section>

      {dishes.loading && <Loading />}
      {dishes.error !== undefined && (
        <ErrorMessage onRetry={dishes.reload}>{errorMessage(dishes.error)}</ErrorMessage>
      )}
      {dishes.data && dishes.data.items.length === 0 && (
        <div className="message">
          <p>{params.size > 0 ? 'مفيش أطباق بالاختيارات دي.' : 'لسه مفيش أطباق منشورة.'}</p>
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

/** "اختارلي": the server picks among the user's top 5 for the current region / country, then we open it. */
function PickForMe({ region, cuisineId }: { region: string; cuisineId: string }) {
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function pick() {
    setBusy(true)
    setError(undefined)
    const query = new URLSearchParams()
    if (region) query.set('region', region)
    if (cuisineId) query.set('cuisineId', cuisineId)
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
