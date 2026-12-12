import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { api, errorMessage } from '../../api/client'
import type { Cuisine, ImportResult } from '../../api/types'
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
  )
}

function ResultSummary({ result }: { result: ImportResult }) {
  if (result.imported + result.skipped + result.failed === 0) {
    return <div className="message" role="status">مفيش أطباق للبلد دي على TheMealDB.</div>
  }

  return (
    <div className="message message-ok" role="status">
      <p>جديد: {result.imported} · موجود قبل كده: {result.skipped} · فشل: {result.failed}</p>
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
