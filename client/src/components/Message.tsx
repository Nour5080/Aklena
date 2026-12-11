import type { ReactNode } from 'react'

export function Loading() {
  return <p className="message" role="status">بنحضّر…</p>
}

/** role="alert" makes screen readers read the error as soon as it appears. */
export function ErrorMessage({ children, onRetry }: { children: ReactNode; onRetry?: () => void }) {
  return (
    <div className="message message-error" role="alert">
      <p>{children}</p>
      {onRetry && <button type="button" onClick={onRetry}>جرّب تاني</button>}
    </div>
  )
}
