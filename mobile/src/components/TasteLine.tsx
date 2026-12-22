import { Text } from 'react-native'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { tasteLine } from '@/shared/labels'
import type { MealLog, PagedResult } from '@/shared/types'
import { type } from '@/theme'

/** What we know about this user and this dish. Visitors get a reason to log in instead. */
export function TasteLine({ dishId, liked }: { dishId: string; liked: boolean | null }) {
  const { userId } = useAuth()
  if (userId === null) return <Text style={type.body}>سجّل دخول، نرتّبلك الأطباق على ذوقك.</Text>
  return <UserTasteLine dishId={dishId} liked={liked} />
}

function UserTasteLine({ dishId, liked }: { dishId: string; liked: boolean | null }) {
  // The last 50 meals, newest first. An older meal simply is not mentioned.
  const meals = useApi<PagedResult<MealLog>>('/api/meals?pageSize=50')
  const line = tasteLine(liked, meals.data?.items.find((m) => m.dishId === dishId)?.eatenAtUtc)
  return line ? <Text style={type.body}>{line}</Text> : null
}
