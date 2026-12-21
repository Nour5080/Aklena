import { Link } from 'react-router-dom'
import type { DishSummary, PagedResult } from '../api/types'
import { useApi } from '../api/useApi'
import { usePartyPick } from '../partyPick'
import { DishImage } from './DishImage'

/** The top of the user's list, without the dish that is already open. Says nothing when there is nothing else. */
export function MoreDishes({ exceptId }: { exceptId: string }) {
  const party = usePartyPick()
  const base = party ? `/party/${party.code}/dishes` : '/dishes' // inside a party the links stay there
  const dishes = useApi<PagedResult<DishSummary>>('/api/dishes?pageSize=6')
  const others = dishes.data?.items.filter((d) => d.id !== exceptId).slice(0, 5) ?? []
  if (others.length === 0) return null

  return (
    <section className="more">
      <h2 className="wrap">ولا نفسك في حاجة تانية؟</h2>
      <ul>
        {others.map((dish) => (
          <li key={dish.id}>
            <Link to={`${base}/${dish.id}`}>
              <DishImage url={dish.imageUrl} name={dish.nameAr} size="card" />
              <span className="item-name">{dish.nameAr}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  )
}
