import { useState, type KeyboardEvent } from 'react'
import { api, errorMessage } from '../api/client'
import type { AdminIngredient, PagedResult } from '../api/types'

/** The name to show for an ingredient: Arabic if it has one, else English. */
export function IngredientName({ nameAr, nameEn }: { nameAr: string | null; nameEn: string | null }) {
  return nameAr ? <>{nameAr}</> : <bdi lang="en" dir="ltr">{nameEn}</bdi>
}

type Props = {
  onPick: (ingredient: AdminIngredient) => void
  /** Ingredients that must not be offered, e.g. the one being edited. */
  excludeId?: number
  autoFocus?: boolean
}

/**
 * A small search box for ingredients. It is not a <form>, because it is used inside other forms
 * and rows, and a form cannot sit inside a form. Enter runs the search instead.
 */
export function IngredientSearch({ onPick, excludeId, autoFocus }: Props) {
  const [text, setText] = useState('')
  const [results, setResults] = useState<AdminIngredient[]>()
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  async function search() {
    setBusy(true)
    setError(undefined)
    try {
      const query = new URLSearchParams({ search: text.trim(), untranslated: 'false', pageSize: '10' })
      const page = await api<PagedResult<AdminIngredient>>(`/api/admin/ingredients?${query}`)
      setResults(page.items.filter((i) => i.id !== excludeId))
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  function onKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key !== 'Enter') return
    // Enter must not submit an outer form.
    event.preventDefault()
    void search()
  }

  return (
    <div className="ingredient-search">
      <div className="search">
        <input
          type="search"
          value={text}
          maxLength={100}
          autoFocus={autoFocus}
          placeholder="دوّر على مكوّن"
          aria-label="دوّر على مكوّن"
          onChange={(e) => setText(e.target.value)}
          onKeyDown={onKeyDown}
        />
        <button type="button" disabled={busy} onClick={() => void search()}>دوّر</button>
      </div>
      {error && <p className="taste-error" role="alert">{error}</p>}
      {results && results.length === 0 && <p className="hint">مفيش نتايج.</p>}
      {results && results.length > 0 && (
        <ul className="ingredient-results">
          {results.map((i) => (
            <li key={i.id}>
              <button type="button" onClick={() => onPick(i)}>
                <IngredientName nameAr={i.nameAr} nameEn={i.nameEn} />
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
