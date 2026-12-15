import { useState, type FormEvent } from 'react'
import { api, errorMessage } from '../../api/client'
import type { AdminIngredient, FillKnownResult, PagedResult } from '../../api/types'
import { useApi } from '../../api/useApi'
import { IngredientSearch } from '../../components/IngredientSearch'
import { ErrorMessage, Loading } from '../../components/Message'
import { Pager } from '../../components/Pager'

const conflictMessages = {
  400: 'لازم يكون فيه اسم، و"بيتحسب كـ" مش ينفع: مكوّن رئيسي نفسه بيتحسب كحاجة تانية، أو حاجات تانية بتتحسب عليه، أو هو نفسه.',
  409: 'فيه مكوّن تاني بنفس الاسم الإنجليزي.',
}

export function Ingredients() {
  const [untranslated, setUntranslated] = useState(true)
  const [searchText, setSearchText] = useState('')
  // `search` is what was submitted; `searchText` is what is still being typed.
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)

  const query = new URLSearchParams({
    untranslated: String(untranslated),
    search,
    page: String(page),
    pageSize: '20',
  })
  const ingredients = useApi<PagedResult<AdminIngredient>>(`/api/admin/ingredients?${query}`)

  function submitSearch(event: FormEvent) {
    event.preventDefault()
    setSearch(searchText.trim())
    setPage(1)
  }

  return (
    <>
      <div className="admin-head">
        <h1>المكونات</h1>
      </div>

      <div className="admin-columns">
        <FillKnown onFilled={ingredients.reload} />
        <AddIngredient onAdded={ingredients.reload} />
      </div>

      <form className="search" onSubmit={submitSearch}>
        <input
          type="search"
          value={searchText}
          maxLength={100}
          placeholder="دوّر على مكوّن"
          aria-label="دوّر على مكوّن"
          onChange={(e) => setSearchText(e.target.value)}
        />
        <button type="submit">دوّر</button>
      </form>
      <label className="check-label">
        <input
          type="checkbox"
          checked={untranslated}
          onChange={(e) => {
            setUntranslated(e.target.checked)
            setPage(1)
          }}
        />
        من غير اسم عربي بس
      </label>

      {ingredients.loading && <Loading />}
      {ingredients.error !== undefined && (
        <ErrorMessage onRetry={ingredients.reload}>{errorMessage(ingredients.error)}</ErrorMessage>
      )}
      {ingredients.data && ingredients.data.items.length === 0 && <p className="message">مفيش مكونات هنا.</p>}
      {ingredients.data && ingredients.data.items.length > 0 && (
        <>
          <ul className="ingredient-rows">
            {ingredients.data.items.map((ingredient) => (
              <IngredientRow key={ingredient.id} ingredient={ingredient} />
            ))}
          </ul>
          <Pager {...ingredients.data} onChange={setPage} />
        </>
      )}
    </>
  )
}

/** Fills Arabic names, staples and "counts as" for common ingredients; the admin's own edits stay. */
function FillKnown({ onFilled }: { onFilled: () => void }) {
  const [result, setResult] = useState<FillKnownResult>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function run() {
    setBusy(true)
    setError(undefined)
    setResult(undefined)
    try {
      setResult(await api<FillKnownResult>('/api/admin/ingredients/known', { method: 'POST' }))
      onFilled()
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <h2>املّي المكونات المعروفة</h2>
      <p className="hint">
        بيحط الاسم العربي و"أساسي" و"بيتحسب كـ" للمكونات اللي لسه ما اتعدلتش. تعديلاتك مش بتتغير. شغّله تاني بعد كل استيراد.
      </p>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {result && (
        <p className="message message-ok" role="status">
          اتملّى: {result.filled}، لسه من غير عربي: {result.untranslated}
        </p>
      )}
      <button type="button" className="primary" disabled={busy} onClick={() => void run()}>
        {busy ? 'بنملّي…' : 'املّي المعروف'}
      </button>
    </section>
  )
}

/** The small form that adds one ingredient. */
function AddIngredient({ onAdded }: { onAdded: () => void }) {
  const [nameAr, setNameAr] = useState('')
  const [nameEn, setNameEn] = useState('')
  const [isStaple, setIsStaple] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    try {
      await api('/api/admin/ingredients', {
        method: 'POST',
        body: { nameAr: nameAr.trim() || null, nameEn: nameEn.trim() || null, isStaple, mainIngredientId: null },
      })
      setNameAr('')
      setNameEn('')
      setIsStaple(false)
      onAdded()
    } catch (e) {
      setError(errorMessage(e, conflictMessages))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h2>إضافة مكوّن</h2>
      <div className="ingredient-fields">
        <label>الاسم بالعربي<input maxLength={100} value={nameAr} onChange={(e) => setNameAr(e.target.value)} /></label>
        <label>
          الاسم بالإنجليزي
          <input dir="ltr" lang="en" maxLength={100} value={nameEn} onChange={(e) => setNameEn(e.target.value)} />
        </label>
        <label className="check-label">
          <input type="checkbox" checked={isStaple} onChange={(e) => setIsStaple(e.target.checked)} />
          أساسي (ملح، مية…)
        </label>
      </div>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <button type="submit" className="primary" disabled={busy || (!nameAr.trim() && !nameEn.trim())}>أضف</button>
    </form>
  )
}

type Main = { id: number; name: string } | null

/** One ingredient with its own state, so editing one row never touches another. */
function IngredientRow({ ingredient }: { ingredient: AdminIngredient }) {
  const toMain = (i: AdminIngredient): Main =>
    i.mainIngredientId === null ? null : { id: i.mainIngredientId, name: i.mainIngredientName ?? '' }

  // `saved` is what the server has now, to tell whether the row changed.
  const [saved, setSaved] = useState(() => ({
    nameAr: ingredient.nameAr ?? '',
    nameEn: ingredient.nameEn ?? '',
    isStaple: ingredient.isStaple,
    main: toMain(ingredient),
  }))
  const [form, setForm] = useState(saved)
  const [picking, setPicking] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  const changed =
    form.nameAr !== saved.nameAr ||
    form.nameEn !== saved.nameEn ||
    form.isStaple !== saved.isStaple ||
    form.main?.id !== saved.main?.id

  async function save() {
    setBusy(true)
    setError(undefined)
    try {
      await api(`/api/admin/ingredients/${ingredient.id}`, {
        method: 'PUT',
        body: {
          nameAr: form.nameAr.trim() || null,
          nameEn: form.nameEn.trim() || null,
          isStaple: form.isStaple,
          mainIngredientId: form.main?.id ?? null,
        },
      })
      setSaved(form)
    } catch (e) {
      setError(errorMessage(e, conflictMessages))
    } finally {
      setBusy(false)
    }
  }

  return (
    <li>
      <div className="ingredient-fields">
        <label>
          عربي
          <input maxLength={100} value={form.nameAr} onChange={(e) => setForm({ ...form, nameAr: e.target.value })} />
        </label>
        <label>
          English
          <input
            dir="ltr"
            lang="en"
            maxLength={100}
            value={form.nameEn}
            onChange={(e) => setForm({ ...form, nameEn: e.target.value })}
          />
        </label>
        <label className="check-label">
          <input
            type="checkbox"
            checked={form.isStaple}
            onChange={(e) => setForm({ ...form, isStaple: e.target.checked })}
          />
          أساسي (ملح، مية…)
        </label>
      </div>

      <div className="ingredient-main">
        <span>
          بيتحسب كـ: {form.main ? <bdi lang="en" dir="ltr">{form.main.name}</bdi> : 'مفيش'}
        </span>
        <button type="button" onClick={() => setPicking(!picking)}>{picking ? 'اقفل' : 'غيّر'}</button>
        {form.main && (
          <button type="button" onClick={() => setForm({ ...form, main: null })}>مفيش</button>
        )}
      </div>
      {picking && (
        <IngredientSearch
          excludeId={ingredient.id}
          onPick={(picked) => {
            setForm({ ...form, main: { id: picked.id, name: picked.nameEn ?? picked.nameAr ?? '' } })
            setPicking(false)
          }}
        />
      )}

      <div className="ingredient-foot">
        <span className="item-meta">بيدخل في {ingredient.dishCount} طبق</span>
        <button type="button" className="primary" disabled={!changed || busy} onClick={() => void save()}>احفظ</button>
      </div>
      {error && <p className="taste-error" role="alert">{error}</p>}
    </li>
  )
}
