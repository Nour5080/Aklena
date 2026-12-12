import { useState, type FormEvent } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { api, errorMessage } from '../../api/client'
import type { AdminDish, Cuisine, Effort } from '../../api/types'
import { useApi } from '../../api/useApi'
import { ErrorMessage, Loading } from '../../components/Message'
import { effortLabels, statusLabels } from '../../labels'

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
    <form className="panel panel-wide" onSubmit={submit}>
      <header>
        <h1>{dish ? dish.nameAr ?? dish.nameEn : 'طبق جديد'}</h1>
        <p>{dish ? statusLabels[dish.status] : 'الطبق اللي بتضيفه بنفسك بيتنشر على طول.'}</p>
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
        <label>لينك الفيديو (YouTube)<input type="url" dir="ltr" maxLength={2048} {...field('videoUrl')} /></label>
        <label>لينك الصورة<input type="url" dir="ltr" maxLength={2048} {...field('imageUrl')} /></label>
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
  )
}
