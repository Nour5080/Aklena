import { useEffect, useState, type KeyboardEvent, type ReactNode } from 'react'
import { api, errorMessage } from '../api/client'
import type { IngredientOption } from '../api/types'
import { useApi } from '../api/useApi'
import { maxFridgeItems } from '../fridge'
import { Icon } from './Icon'
import { IngredientLabel } from './IngredientLabel'

const maxSuggestions = 8
const maxResults = 20

type Props = {
  ids: number[]
  onAdd: (id: number) => void
  onRemove: (id: number) => void
  onClear: () => void
  /** Shown under the saved ingredients, when there are any. */
  children?: ReactNode
}

/** "What is in my fridge": search, add, remove. The provider decides where the ids are kept. */
export function FridgePicker({ ids, onAdd, onRemove, onClear, children }: Props) {
  const [text, setText] = useState('')
  const [results, setResults] = useState<IngredientOption[]>()
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)
  // Names by id. Saved ids only have numbers, so their names are loaded once; added ones are kept from the search.
  const [names, setNames] = useState<Record<number, IngredientOption>>({})

  const missingKey = ids.filter((id) => !names[id]).join(',')
  useEffect(() => {
    if (!missingKey) return
    const controller = new AbortController()
    api<IngredientOption[]>(`/api/ingredients?ids=${missingKey}`, { signal: controller.signal })
      .then((found) => setNames((old) => ({ ...old, ...Object.fromEntries(found.map((i) => [i.id, i])) })))
      .catch(() => {}) // chips fall back to a plain number, the fridge still works
    return () => controller.abort()
  }, [missingKey])

  const full = ids.length >= maxFridgeItems

  async function search() {
    setBusy(true)
    setError(undefined)
    try {
      const query = new URLSearchParams({ search: text.trim() })
      setResults(await api<IngredientOption[]>(`/api/ingredients?${query}`))
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  function onKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key !== 'Enter') return
    event.preventDefault()
    void search()
  }

  function add(ingredient: IngredientOption) {
    if (full || ids.includes(ingredient.id)) return
    setNames((old) => ({ ...old, [ingredient.id]: ingredient }))
    onAdd(ingredient.id)
  }

  // Without a search, suggest the ingredients that the most dishes use (an empty search returns them).
  // The server sends more than we show, so adding one to the fridge brings the next one in its place.
  const common = useApi<IngredientOption[]>('/api/ingredients')
  const searched = text.trim() !== '' && results !== undefined
  const offered = (searched ? results : common.data)
    ?.filter((i) => !ids.includes(i.id))
    .slice(0, searched ? maxResults : maxSuggestions)

  return (
    <div className="fridge">
      <section className="panel">
        <div className="search">
          <input
            type="search"
            value={text}
            maxLength={100}
            placeholder="دوّر على مكوّن: بصل، tomato…"
            aria-label="دوّر على مكوّن"
            onChange={(e) => setText(e.target.value)}
            onKeyDown={onKeyDown}
          />
          <button type="button" className="primary" disabled={busy} onClick={() => void search()}>دوّر</button>
        </div>
        {error && <p className="taste-error" role="alert">{error}</p>}
        {full && <p className="hint">وصلت للحد الأقصى ({maxFridgeItems} مكوّن). شيل حاجة عشان تزوّد.</p>}
        {searched && offered?.length === 0 && (
          <p className="hint">{results.length === 0 ? 'مفيش نتايج.' : 'كل النتايج عندك في التلاجة.'}</p>
        )}
        {offered && offered.length > 0 && (
          <>
            <p className="label">{searched ? 'النتايج' : 'ممكن يكون عندك'}</p>
            <ul className="chips">
              {offered.map((i) => (
                <li key={i.id}>
                  <button type="button" className="chip chip-choice" disabled={full} onClick={() => add(i)}>
                    <Icon name="plus" size={16} /> <IngredientLabel name={i.name} isArabic={i.nameIsArabic} />
                  </button>
                </li>
              ))}
            </ul>
          </>
        )}
      </section>

      <section className="panel">
        <h2>في التلاجة ({ids.length})</h2>
        {ids.length === 0 ? <p className="hint">فاضية. زوّد أول مكوّن.</p> : (
          <>
            <ul className="chips">
              {ids.map((id) => (
                <li key={id} className="chip chip-removable">
                  {names[id] ? <IngredientLabel name={names[id].name} isArabic={names[id].nameIsArabic} /> : id}
                  <button
                    type="button" className="bare" aria-label={`شيل ${names[id]?.name ?? id} من التلاجة`}
                    onClick={() => onRemove(id)}
                  >
                    <Icon name="close" size={16} />
                  </button>
                </li>
              ))}
            </ul>
            {children}
            <button type="button" className="danger" onClick={onClear}>فضّي التلاجة</button>
          </>
        )}
      </section>
    </div>
  )
}
