import { useEffect, useState, type KeyboardEvent } from 'react'
import { api, errorMessage } from '../api/client'
import type { IngredientOption } from '../api/types'
import { maxFridgeItems } from '../fridge'

/** An ingredient name; English names keep their own direction inside the Arabic page. */
export function IngredientLabel({ name, isArabic }: { name: string; isArabic: boolean }) {
  return isArabic ? <>{name}</> : <bdi lang="en" dir="ltr">{name}</bdi>
}

type Props = { ids: number[]; onChange: (ids: number[]) => void }

/** "What is in my fridge": search, add, remove. The page decides where the ids are kept. */
export function Fridge({ ids, onChange }: Props) {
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
    onChange([...ids, ingredient.id])
  }

  const offered = results?.filter((i) => !ids.includes(i.id))

  return (
    <details className="fridge">
      <summary>🧊 عندي إيه في التلاجة؟ ({ids.length})</summary>
      <div className="fridge-body">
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
          <button type="button" disabled={busy} onClick={() => void search()}>دوّر</button>
        </div>
        {error && <p className="taste-error" role="alert">{error}</p>}
        {full && <p className="hint">وصلت للحد الأقصى ({maxFridgeItems} مكوّن). شيل حاجة عشان تزوّد.</p>}
        {offered && offered.length === 0 && <p className="hint">مفيش نتايج.</p>}
        {offered && offered.length > 0 && (
          <ul className="chips">
            {offered.map((i) => (
              <li key={i.id}>
                <button type="button" className="chip chip-add" disabled={full} onClick={() => add(i)}>
                  + <IngredientLabel name={i.name} isArabic={i.nameIsArabic} />
                </button>
              </li>
            ))}
          </ul>
        )}
        {ids.length > 0 && (
          <>
            <ul className="chips">
              {ids.map((id) => (
                <li key={id} className="chip">
                  {names[id] ? <IngredientLabel name={names[id].name} isArabic={names[id].nameIsArabic} /> : id}
                  <button type="button" aria-label="شيل من التلاجة" onClick={() => onChange(ids.filter((x) => x !== id))}>
                    ✕
                  </button>
                </li>
              ))}
            </ul>
            <button type="button" onClick={() => onChange([])}>فضّي التلاجة</button>
          </>
        )}
      </div>
    </details>
  )
}
