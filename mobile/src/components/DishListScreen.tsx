import { useLocalSearchParams, useRouter } from 'expo-router'
import { dishLink } from '@/dishes/listLink'
import { usePartyPick } from '@/party/partyPick'
import { DishList } from './DishList'

/** The dish list as a screen: in its tab, and inside a party. */
export function DishListScreen() {
  const router = useRouter()
  const party = usePartyPick()
  // Other screens open the list with a filter on; `at` makes each time a new list (see listLink).
  const { cuisineId, fridge, at } = useLocalSearchParams<{ cuisineId?: string; fridge?: string; at?: string }>()
  return (
    <DishList
      key={at} start={{ cuisineId: cuisineId ?? '', fridge: fridge === '1' }}
      onOpen={(id) => router.push(dishLink(id, party?.code))}
      onFridge={() => router.push('/dishes/fridge')}
    />
  )
}
