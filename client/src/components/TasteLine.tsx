import type { MealLog, PagedResult } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { tasteLine } from '../labels'

/** What we know about this user and this dish. Visitors get a reason to log in instead. */
export function TasteLine({ dishId, liked }: { dishId: string; liked: boolean | null }) {
  const { role } = useAuth()
  if (role === null) return <p className="taste-line">سجّل دخول، نرتّبلك الأطباق على ذوقك.</p>
  return <UserTasteLine dishId={dishId} liked={liked} />
}

function UserTasteLine({ dishId, liked }: { dishId: string; liked: boolean | null }) {
  // The last 50 meals, newest first. An older meal simply is not mentioned.
  const meals = useApi<PagedResult<MealLog>>('/api/meals?pageSize=50')
  const last = meals.data?.items.find((m) => m.dishId === dishId)
  const line = tasteLine(liked, last?.eatenAtUtc)
  return line ? <p className="taste-line">{line}</p> : null
}
