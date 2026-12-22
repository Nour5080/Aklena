import { useLocalSearchParams } from 'expo-router'
import { dishLink } from '@/dishes/listLink'
import { usePartyPick } from '@/party/partyPick'
import { useOpen } from '@/useOpen'
import { DishList } from './DishList'

/** The dish list as a screen: in its tab, and inside a party. */
export function DishListScreen() {
  const openScreen = useOpen()
  const party = usePartyPick()
  // Other screens open the list with a filter on; `at` makes each time a new list (see listLink).
  const { cuisineId, fridge, at } = useLocalSearchParams<{ cuisineId?: string; fridge?: string; at?: string }>()
  return (
    <DishList
      key={at} start={{ cuisineId: cuisineId ?? '', fridge: fridge === '1' }}
      onOpen={(id) => openScreen(dishLink(id, party?.code))}
      onFridge={() => openScreen('/dishes/fridge')}
    />
  )
}
