import { Link, useSearchParams } from 'react-router-dom'
import { errorMessage } from '../api/client'
import type { MealLog, PagedResult } from '../api/types'
import { useApi } from '../api/useApi'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { ErrorMessage, Loading } from '../components/Message'
import { Pager } from '../components/Pager'
import { dateTimeLabel, mealSourceLabels } from '../labels'

export function History() {
  const [params, setParams] = useSearchParams()
  const page = params.get('page') ?? '1'
  const meals = useApi<PagedResult<MealLog>>(`/api/meals?page=${encodeURIComponent(page)}`)

  function goToPage(next: number) {
    setParams({ page: String(next) })
    window.scrollTo({ top: 0 })
  }

  return (
    <>
      <header className="page-title"><h1>أكلت إيه</h1></header>
      {meals.loading && <Loading />}
      {meals.error !== undefined && <ErrorMessage onRetry={meals.reload}>{errorMessage(meals.error)}</ErrorMessage>}
      {meals.data?.items.length === 0 && (
        <EmptyState title="لسه مسجلتش أي أكلة">
          <p className="hint">لما تدوس "هناكله" في السلة، هتظهر هنا.</p>
          <Link to="/dishes" className="button primary">دوّر على طبق</Link>
        </EmptyState>
      )}
      {meals.data && meals.data.items.length > 0 && (
        <>
          <ul className="meals">
            {meals.data.items.map((meal) => (
              <li key={meal.id}>
                <Link to={`/dishes/${meal.dishId}`}>
                  <DishImage url={meal.imageUrl} name={meal.dishNameAr} size="card" />
                  <span className="item-name">{meal.dishNameAr}</span>
                  <span className="hint">
                    <time dateTime={meal.eatenAtUtc}>{dateTimeLabel(meal.eatenAtUtc)}</time>، {mealSourceLabels[meal.source]}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
          <Pager {...meals.data} onChange={goToPage} />
        </>
      )}
    </>
  )
}
