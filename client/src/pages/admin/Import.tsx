import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { api, errorMessage } from '../../api/client'
import type { AddHomeDishesResult, Cuisine, FillIngredientsResult, ImportResult } from '../../api/types'
import { useApi } from '../../api/useApi'
import { ErrorMessage, Loading } from '../../components/Message'

export function Import() {
  const cuisines = useApi<Cuisine[]>('/api/cuisines')
  const [area, setArea] = useState('')
  const [result, setResult] = useState<ImportResult>()
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  if (cuisines.loading) return <Loading />
  if (!cuisines.data) return <ErrorMessage onRetry={cuisines.reload}>{errorMessage(cuisines.error)}</ErrorMessage>

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(undefined)
    setResult(undefined)
    try {
      setResult(await api<ImportResult>('/api/admin/imports/themealdb', { method: 'POST', body: { area } }))
    } catch (e) {
      setError(errorMessage(e, { 409: 'فيه استيراد تاني لنفس البلد حفظ الأول. استورد تاني عشان تجيب الباقي.' }))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="admin-columns">
    <form className="panel" onSubmit={submit}>
      <h1>استيراد أطباق</h1>
      <p>الأطباق بتيجي من TheMealDB وتستنى مراجعتك قبل ما تظهر لحد.</p>
      <label>
        البلد
        {/* The API expects the English name. */}
        <select required value={area} disabled={busy} onChange={(e) => setArea(e.target.value)}>
          <option value="">اختار بلد</option>
          {cuisines.data.map((c) => <option key={c.id} value={c.nameEn}>{c.nameAr}</option>)}
        </select>
      </label>
      <button type="submit" className="primary" disabled={busy}>
        {busy ? 'بنستورد… ممكن تاخد دقيقة' : 'استورد'}
      </button>

      {error && <ErrorMessage>{error}</ErrorMessage>}
      {result && <ResultSummary result={result} />}
    </form>
    <AddHomeDishes />
    <FillIngredients />
    </div>
  )
}

/** Adds the Egyptian recipes written in the server code. Pressing again adds only the new ones. */
function AddHomeDishes() {
  const [result, setResult] = useState<AddHomeDishesResult>()
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  async function run() {
    setBusy(true)
    setError(undefined)
    setResult(undefined)
    try {
      setResult(await api<AddHomeDishesResult>('/api/admin/imports/home-dishes', { method: 'POST' }))
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <h2>أكل البيت المصري</h2>
      <p>محشي وبامية ومسقعة وحواوشي وغيرهم، بالمكونات والخطوات. بيستنوا مراجعتك، واللي عدّلته قبل كده مش بيتغير، بس لو من غير صورة بياخد صورة.</p>
      <button type="button" className="primary" disabled={busy} onClick={() => void run()}>
        {busy ? 'بنضيف…' : 'ضيف الأكل المصري'}
      </button>

      {error && <ErrorMessage>{error}</ErrorMessage>}
      {result && (
        <div className="message message-ok" role="status">
          <p>جديد: {result.added}، موجود قبل كده: {result.alreadyThere}، صور اتضافت: {result.photosFilled}</p>
          {result.added > 0 && <Link to="/admin/dishes">راجع الأطباق الجديدة</Link>}
        </div>
      )}
    </section>
  )
}

/** Adds ingredients to dishes that were imported before ingredients existed. */
function FillIngredients() {
  const [result, setResult] = useState<FillIngredientsResult>()
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)

  async function run() {
    setBusy(true)
    setError(undefined)
    setResult(undefined)
    try {
      setResult(await api<FillIngredientsResult>('/api/admin/imports/ingredients', { method: 'POST' }))
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <h2>ملء المكونات للأطباق القديمة</h2>
      <p>بنجيب المكونات من TheMealDB للأطباق اللي اتستوردت قبل كده من غير مكونات.</p>
      <button type="button" className="primary" disabled={busy} onClick={() => void run()}>
        {busy ? 'بنملّي… ممكن تاخد دقيقة' : 'املّي المكونات'}
      </button>

      {error && <ErrorMessage>{error}</ErrorMessage>}
      {result && (
        <div className="message message-ok" role="status">
          <p>اتملّى: {result.filled}، فشل: {result.failed}</p>
          {result.failed > 0 && (
            <>
              <p>شغّل الزرار تاني عشان تجيب اللي فشل بس.</p>
              <ul className="import-errors" lang="en" dir="ltr">
                {result.errors.map((e) => <li key={e}>{e}</li>)}
              </ul>
            </>
          )}
        </div>
      )}
    </section>
  )
}

function ResultSummary({ result }: { result: ImportResult }) {
  if (result.imported + result.skipped + result.failed === 0) {
    return <div className="message" role="status">مفيش أطباق للبلد دي على TheMealDB.</div>
  }

  return (
    <div className="message message-ok" role="status">
      <p>جديد: {result.imported}، موجود قبل كده: {result.skipped}، فشل: {result.failed}</p>
      {result.failed > 0 && (
        <>
          <p>استورد نفس البلد تاني عشان تجيب اللي فشل بس.</p>
          <ul className="import-errors" lang="en" dir="ltr">
            {result.errors.map((e) => <li key={e}>{e}</li>)}
          </ul>
        </>
      )}
      {result.imported > 0 && <Link to="/admin/dishes">راجع الأطباق الجديدة</Link>}
    </div>
  )
}
