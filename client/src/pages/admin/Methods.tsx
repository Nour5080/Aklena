import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, errorMessage } from '../../api/client'
import type { AdminMethod, MethodStatus, PagedResult } from '../../api/types'
import { useApi } from '../../api/useApi'
import { ErrorMessage, Loading } from '../../components/Message'
import { Pager } from '../../components/Pager'
import { dateTimeLabel, methodStatusLabels } from '../../labels'

const statuses = Object.keys(methodStatusLabels) as MethodStatus[]

export function Methods() {
  const [params, setParams] = useSearchParams()
  const status = statuses.find((s) => s === params.get('status')) ?? 'PendingReview'
  const page = params.get('page') ?? '1'
  const methods = useApi<PagedResult<AdminMethod>>(`/api/admin/methods?${new URLSearchParams({ status, page })}`)

  return (
    <>
      <div className="admin-head">
        <h1>طرق التحضير</h1>
      </div>

      <label className="status-filter">
        الحالة
        <select value={status} onChange={(e) => setParams({ status: e.target.value })}>
          {statuses.map((s) => <option key={s} value={s}>{methodStatusLabels[s]}</option>)}
        </select>
      </label>

      {methods.loading && <Loading />}
      {methods.error !== undefined && (
        <ErrorMessage onRetry={methods.reload}>{errorMessage(methods.error)}</ErrorMessage>
      )}
      {methods.data && methods.data.items.length === 0 && <p className="message">مفيش طرق تحضير هنا.</p>}
      {methods.data && methods.data.items.length > 0 && (
        <>
          <ul className="method-list">
            {methods.data.items.map((method) => (
              <MethodItem key={method.id} method={method} onChanged={methods.reload} />
            ))}
          </ul>
          <Pager {...methods.data} onChange={(p) => setParams({ status, page: String(p) })} />
        </>
      )}
    </>
  )
}

function MethodItem({ method, onChanged }: { method: AdminMethod; onChanged: () => void }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()

  async function act(action: 'publish' | 'reject') {
    setBusy(true)
    setError(undefined)
    try {
      await api(`/api/admin/methods/${method.id}/${action}`, { method: 'POST' })
      onChanged()
    } catch (e) {
      setError(errorMessage(e))
      setBusy(false)
    }
  }

  return (
    <li>
      {/* dir="auto": users write in Arabic or English, so each text picks its own direction. */}
      <h2 dir="auto">{method.title}</h2>
      <p className="item-meta">
        <Link to={`/dishes/${method.dishId}`}>{method.dishNameAr}</Link>
        ، <bdi>{method.authorName}</bdi>، {dateTimeLabel(method.createdAtUtc)}
      </p>
      {/* Plain text only: users wrote it, so it must never be rendered as HTML. */}
      <p className="method-text" dir="auto">{method.instructions}</p>
      {error && <p className="taste-error" role="alert">{error}</p>}
      <div className="actions">
        {method.status !== 'Published' && (
          <button type="button" className="primary" disabled={busy} onClick={() => void act('publish')}>نشر</button>
        )}
        {method.status !== 'Rejected' && (
          <button type="button" className="danger" disabled={busy} onClick={() => void act('reject')}>رفض</button>
        )}
      </div>
    </li>
  )
}
