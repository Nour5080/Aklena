import type { ReactNode } from 'react'
import type { DishSummary, PagedResult } from '../api/types'
import { useApi } from '../api/useApi'
import tray from '../assets/tray.webp'
import { DishImage } from './DishImage'

/** Login and register: the form next to a tray of real dishes. The form never waits for the dishes. */
export function AccountPage({ children }: { children: ReactNode }) {
  const dishes = useApi<PagedResult<DishSummary>>('/api/dishes?pageSize=3')

  return (
    <div className="account">
      {children}
      <div className="account-tray" aria-hidden="true">
        <img src={tray} alt="" />
        {dishes.data?.items.map((dish) => <DishImage key={dish.id} url={dish.imageUrl} name={dish.nameAr} size="card" />)}
      </div>
    </div>
  )
}
