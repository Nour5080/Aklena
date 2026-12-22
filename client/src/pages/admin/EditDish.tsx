import { useRef, useState, type FormEvent } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { api, errorMessage } from '../../api/client'
import type { AdminDish, AdminDishIngredient, AdminIngredient, Cuisine, Effort, MealTime } from '../../api/types'
import { useApi } from '../../api/useApi'
import { IngredientName, IngredientSearch } from '../../components/IngredientSearch'
import { Icon } from '../../components/Icon'
import { ErrorMessage, Loading } from '../../components/Message'
import { effortLabels, mealLabels, statusLabels } from '../../labels'

/** Loads what the form needs, then shows it. */
export function EditDish() {
  const { id } = useParams()
  const dish = useApi<AdminDish>(`/api/admin/dishes/${id}`)
  const cuisines = useApi<Cuisine[]>('/api/cuisines')

  const failed = [dish, cuisines].find((request) => request.error !== undefined)
  if (failed) return <ErrorMessage onRetry={failed.reload}>{errorMessage(failed.error)}</ErrorMessage>
  if (!dish.data || !cuisines.data) return <Loading />

  return <DishForm key={dish.data.id} dish={dish.data} cuisines={cuisines.data} />
}

export function NewDish() {
  const cuisines = useApi<Cuisine[]>('/api/cuisines')
  if (cuisines.loading) return <Loading />
  if (!cuisines.data) return <ErrorMessage onRetry={cuisines.reload}>{errorMessage(cuisines.error)}</ErrorMessage>

  return <DishForm cuisines={cuisines.data} />
}

const mealTimes = Object.keys(mealLabels) as MealTime[]

type Action = 'save' | 'publish' | 'reject' | 'return-to-review'

function DishForm({ dish, cuisines }: { dish?: AdminDish; cuisines: Cuisine[] }) {
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  // Inputs hold text, so every field is a string here and is converted when saving.
  // `initial` keeps the loaded values, to tell whether the admin changed anything.
  const [initial] = useState(() => ({
    nameAr: dish?.nameAr ?? '',
    nameEn: dish?.nameEn ?? '',
    cuisineId: dish ? String(dish.cuisineId) : '',
    prepMinutes: dish?.prepMinutes ? String(dish.prepMinutes) : '',
    effort: dish?.effort ?? '',
    meals: dish?.meals ?? 'None',
    descriptionAr: dish?.descriptionAr ?? '',
    descriptionEn: dish?.descriptionEn ?? '',
    instructionsAr: dish?.instructionsAr ?? '',
    instructionsEn: dish?.instructionsEn ?? '',
    videoUrl: dish?.videoUrl ?? '',
    imageUrl: dish?.imageUrl ?? '',
  }))
  const [form, setForm] = useState(initial)

  /** The props that connect one input to one field of the form. */
  function field(name: keyof typeof form) {
    return {
      value: form[name],
      onChange: (e: { target: { value: string } }) => setForm({ ...form, [name]: e.target.value }),
    }
  }

  /** The API holds the meals as one text: "Breakfast, Dinner", or "None". */
  function toggleMeal(meal: MealTime) {
    const chosen = form.meals.split(', ')
    const next = mealTimes.filter((m) => (m === meal ? !chosen.includes(m) : chosen.includes(m)))
    setForm({ ...form, meals: next.join(', ') || 'None' })
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    // Each button carries its action, so one form can save, publish or reject.
    const button = (event.nativeEvent as SubmitEvent).submitter as HTMLButtonElement | null
    const action = (button?.value || 'save') as Action

    // Reject and return-to-review only change the status, so typed changes would be lost.
    const changed = (Object.keys(form) as (keyof typeof form)[]).some((name) => form[name] !== initial[name])
    const keepsEdits = action === 'save' || action === 'publish'
    if (!keepsEdits && changed && !window.confirm('التعديلات اللي كتبتها مش هتتحفظ. تكمّل من غيرها؟')) return

    if ((action === 'publish' || !dish || dish.status === 'Published') && action !== 'reject' && !form.nameAr.trim()) {
      setError('اكتب الاسم العربي الأول. الطبق مابيتنشرش من غيره.')
      return
    }

    const body = {
      ...form,
      cuisineId: Number(form.cuisineId),
      prepMinutes: form.prepMinutes ? Number(form.prepMinutes) : null,
      effort: form.effort || null,
    }

    setBusy(true)
    setError(undefined)
    try {
      if (!dish) {
        await api('/api/admin/dishes', { method: 'POST', body })
      } else {
        // Reject and return-to-review do not need the form to be valid, so they leave the fields alone.
        if (action === 'save' || action === 'publish') await api(`/api/admin/dishes/${dish.id}`, { method: 'PUT', body })
        if (action !== 'save') await api(`/api/admin/dishes/${dish.id}/${action}`, { method: 'POST' })
      }
      navigate(`/admin/dishes?status=${dish?.status ?? 'Published'}`)
    } catch (e) {
      setError(errorMessage(e, { 400: 'فيه بيانات مش مظبوطة. الفيديو لازم يكون لينك YouTube، والصورة لينك https.' }))
      setBusy(false)
    }
  }

  return (
    <>
    <form className="panel panel-wide" onSubmit={submit}>
      <header>
        <h1>{dish ? dish.nameAr ?? dish.nameEn : 'طبق جديد'}</h1>
        <p className="hint">{dish ? statusLabels[dish.status] : 'الطبق اللي بتضيفه بنفسك بيتنشر على طول.'}</p>
      </header>

      <div className="form-grid">
        <label>الاسم بالعربي<input maxLength={200} {...field('nameAr')} /></label>
        <label>الاسم بالإنجليزي<input dir="ltr" required maxLength={200} {...field('nameEn')} /></label>
        <label>
          المطبخ
          <select required {...field('cuisineId')}>
            <option value="">اختار بلد</option>
            {cuisines.map((c) => <option key={c.id} value={c.id}>{c.nameAr}</option>)}
          </select>
        </label>
        <label>وقت التحضير بالدقايق<input type="number" min={1} max={1440} {...field('prepMinutes')} /></label>
        <label>
          المجهود
          <select {...field('effort')}>
            <option value="">مش محدد</option>
            {(Object.keys(effortLabels) as Effort[]).map((e) => <option key={e} value={e}>{effortLabels[e]}</option>)}
          </select>
        </label>
        <div className="choices" role="group" aria-label="الوجبة">
          <p className="label">الوجبة (ممكن أكتر من واحدة)</p>
          {mealTimes.map((m) => (
            <button
              key={m} type="button" className="chip chip-choice"
              aria-pressed={form.meals.split(', ').includes(m)} onClick={() => toggleMeal(m)}
            >
              {mealLabels[m]}
            </button>
          ))}
        </div>
        <label>لينك الفيديو (YouTube)<input type="url" dir="ltr" maxLength={2048} {...field('videoUrl')} /></label>
        <label>لينك الصورة (TheMealDB أو Wikimedia أو Flickr)<input type="url" dir="ltr" maxLength={2048} {...field('imageUrl')} /></label>
      </div>

      <div className="form-grid">
        <label>طريقة العمل بالعربي<textarea maxLength={8000} {...field('instructionsAr')} /></label>
        <label>طريقة العمل بالإنجليزي<textarea dir="ltr" maxLength={8000} {...field('instructionsEn')} /></label>
        <label>الوصف بالعربي<textarea maxLength={8000} {...field('descriptionAr')} /></label>
        <label>الوصف بالإنجليزي<textarea dir="ltr" maxLength={8000} {...field('descriptionEn')} /></label>
      </div>

      {error && <ErrorMessage>{error}</ErrorMessage>}

      <div className="actions">
        {/* Enter inside a field uses the first button, so it must be the safe one. */}
        <button type="submit" value="save" className={dish?.status === 'PendingReview' ? '' : 'primary'} disabled={busy}>
          {dish ? 'احفظ' : 'انشر الطبق'}
        </button>
        {dish?.status === 'PendingReview' && (
          <button type="submit" value="publish" className="primary" disabled={busy}>احفظ وانشر</button>
        )}
        {dish?.status === 'Rejected' && (
          <button type="submit" value="return-to-review" formNoValidate disabled={busy}>رجّعه للمراجعة</button>
        )}
        {dish && dish.status !== 'Rejected' && (
          <button type="submit" value="reject" className="danger" formNoValidate disabled={busy}>
            {dish.status === 'Published' ? 'اخفيه وارفضه' : 'ارفض'}
          </button>
        )}
      </div>
    </form>
      {/* A new dish has no id yet, so its ingredients can only be added after it is saved. */}
      {dish && <DishIngredientsEditor dishId={dish.id} />}
    </>
  )
}

const maxIngredients = 40

type IngredientRow = {
  /** Only for React: the same ingredient may appear twice, and rows move around. */
  key: number
  ingredientId: number
  nameAr: string | null
  nameEn: string | null
  quantityEn: string
  quantityAr: string
}

/** Loads the dish's ingredient list, then hands it to the editor. */
function DishIngredientsEditor({ dishId }: { dishId: string }) {
  const list = useApi<AdminDishIngredient[]>(`/api/admin/dishes/${dishId}/ingredients`)

  return (
    <section className="panel panel-wide dish-ingredients">
      <h2>المكونات</h2>
      {list.loading && <Loading />}
      {list.error !== undefined && <ErrorMessage onRetry={list.reload}>{errorMessage(list.error)}</ErrorMessage>}
      {list.data && <IngredientsForm dishId={dishId} initial={list.data} />}
    </section>
  )
}

function IngredientsForm({ dishId, initial }: { dishId: string; initial: AdminDishIngredient[] }) {
  const nextKey = useRef(initial.length)
  const [rows, setRows] = useState<IngredientRow[]>(() =>
    initial.map((i, index) => ({
      key: index,
      ingredientId: i.ingredientId,
      nameAr: i.nameAr,
      nameEn: i.nameEn,
      quantityEn: i.quantityEn ?? '',
      quantityAr: i.quantityAr ?? '',
    })),
  )
  const [adding, setAdding] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [saved, setSaved] = useState(false)

  const tooMany = rows.length > maxIngredients

  function update(key: number, patch: Partial<IngredientRow>) {
    setSaved(false)
    setRows(rows.map((r) => (r.key === key ? { ...r, ...patch } : r)))
  }

  function move(index: number, by: -1 | 1) {
    const target = index + by
    if (target < 0 || target >= rows.length) return
    const next = [...rows]
    ;[next[index], next[target]] = [next[target], next[index]]
    setSaved(false)
    setRows(next)
  }

  function add(ingredient: AdminIngredient) {
    setSaved(false)
    setRows([
      ...rows,
      {
        key: nextKey.current++,
        ingredientId: ingredient.id,
        nameAr: ingredient.nameAr,
        nameEn: ingredient.nameEn,
        quantityEn: '',
        quantityAr: '',
      },
    ])
    setAdding(false)
  }

  async function save() {
    setBusy(true)
    setError(undefined)
    setSaved(false)
    try {
      // The whole list is replaced, in this order.
      const items = rows.map((r) => ({
        ingredientId: r.ingredientId,
        quantityEn: r.quantityEn.trim() || null,
        quantityAr: r.quantityAr.trim() || null,
      }))
      await api(`/api/admin/dishes/${dishId}/ingredients`, { method: 'PUT', body: { items } })
      setSaved(true)
    } catch (e) {
      setError(errorMessage(e, { 400: 'فيه مكوّن مش موجود أو عدد المكونات كبير. راجع القايمة وجرّب تاني.' }))
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      {rows.length === 0 && <p className="hint">لسه مفيش مكونات للطبق ده.</p>}
      <ol className="dish-ingredient-rows">
        {rows.map((row, index) => (
          <li key={row.key}>
            <strong className="dish-ingredient-name">
              <IngredientName nameAr={row.nameAr} nameEn={row.nameEn} />
            </strong>
            <input
              dir="ltr"
              lang="en"
              maxLength={100}
              placeholder="Quantity"
              aria-label="الكمية بالإنجليزي"
              value={row.quantityEn}
              onChange={(e) => update(row.key, { quantityEn: e.target.value })}
            />
            <input
              maxLength={100}
              placeholder="الكمية"
              aria-label="الكمية بالعربي"
              value={row.quantityAr}
              onChange={(e) => update(row.key, { quantityAr: e.target.value })}
            />
            <div className="item-actions">
              <button type="button" aria-label="لفوق" disabled={index === 0} onClick={() => move(index, -1)}><Icon name="up" /></button>
              <button type="button" aria-label="لتحت" disabled={index === rows.length - 1} onClick={() => move(index, 1)}><Icon name="down" /></button>
              <button
                type="button"
                className="danger"
                aria-label="شيل المكوّن"
                onClick={() => {
                  setSaved(false)
                  setRows(rows.filter((r) => r.key !== row.key))
                }}
              >
                <Icon name="close" />
              </button>
            </div>
          </li>
        ))}
      </ol>

      {adding ? (
        <>
          <IngredientSearch autoFocus onPick={add} />
          <button type="button" onClick={() => setAdding(false)}>إلغاء</button>
        </>
      ) : (
        <div>
          <button type="button" onClick={() => setAdding(true)}>إضافة مكوّن</button>
        </div>
      )}

      {tooMany && <ErrorMessage>الحد الأقصى {maxIngredients} مكوّن. شيل {rows.length - maxIngredients} عشان تقدر تحفظ.</ErrorMessage>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {saved && <p className="message message-ok" role="status">اتحفظت المكونات.</p>}

      <div className="actions">
        <button type="button" className="primary" disabled={busy || tooMany} onClick={() => void save()}>
          حفظ المكونات
        </button>
      </div>
    </>
  )
}
