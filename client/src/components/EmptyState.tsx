import type { ReactNode } from 'react'
import plate from '../assets/plate.webp'

/** An empty plate, what is empty, and what to do next. */
export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="panel empty-state">
      <img src={plate} alt="" width={170} height={170} />
      <h2>{title}</h2>
      {children}
    </div>
  )
}
