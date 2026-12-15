import { Link, useSearchParams } from 'react-router-dom'
import { errorMessage } from '../../api/client'
import type { AdminDish, DishStatus, PagedResult } from '../../api/types'
import { useApi } from '../../api/useApi'
import { Icon } from '../../components/Icon'
import { ErrorMessage, Loading } from '../../components/Message'
import { Pager } from '../../components/Pager'
import { statusLabels } from '../../labels'

const statuses = Object.keys(statusLabels) as DishStatus[]

export function DishList() {
  const [params, setParams] = useSearchParams()
  const status = statuses.find((s) => s === params.get('status')) ?? 'PendingReview'
  const page = params.get('page') ?? '1'
  const dishes = useApi<PagedResult<AdminDish>>(`/api/admin/dishes?${new URLSearchParams({ status, page })}`)

  return (
    <>
      <div className="admin-head">
        <h1>الأطباق</h1>
        <Link to="/admin/dishes/new" className="button primary"><Icon name="plus" /> طبق جديد</Link>
      </div>

      <nav className="chips status-chips" aria-label="حالة الطبق">
        {statuses.map((s) => (
          <Link key={s} to={`?status=${s}`} className="chip chip-choice" aria-current={s === status ? 'page' : undefined}>
            {statusLabels[s]}
          </Link>
        ))}
      </nav>

      {dishes.loading && <Loading />}
      {dishes.error !== undefined && (
        <ErrorMessage onRetry={dishes.reload}>{errorMessage(dishes.error)}</ErrorMessage>
      )}
      {dishes.data && dishes.data.items.length === 0 && (
        <div className="message">
          <p>مفيش أطباق هنا.</p>
          {status === 'PendingReview' && <Link to="/admin/import">استورد أطباق</Link>}
        </div>
      )}
      {dishes.data && dishes.data.items.length > 0 && (
        <>
          <ul className="admin-list">
            {dishes.data.items.map((dish) => (
              <li key={dish.id}>
                <Link to={`/admin/dishes/${dish.id}`}>
                  <strong>{dish.nameAr ?? <bdi lang="en">{dish.nameEn}</bdi>}</strong>
                  <span className="hint">{dish.cuisineNameAr}{!dish.nameAr && '، محتاج اسم عربي'}</span>
                  <Icon name="left" />
                </Link>
              </li>
            ))}
          </ul>
          <Pager {...dishes.data} onChange={(p) => setParams({ status, page: String(p) })} />
        </>
      )}
    </>
  )
}
