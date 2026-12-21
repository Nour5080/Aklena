import { useEffect, useRef } from 'react'
import { Loading } from './Message'

/** Sits at the end of a list, and calls `onVisible` when the scroll gets near it. */
export function LoadMore({ onVisible }: { onVisible: () => void }) {
  const end = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!end.current) return
    // 300px early, so the next dishes are often here before the reader reaches the end.
    // A new observer reports at once, so a screen taller than the list goes on loading until it is full.
    const observer = new IntersectionObserver(
      ([entry]) => { if (entry.isIntersecting) onVisible() },
      { rootMargin: '300px' },
    )
    observer.observe(end.current)
    return () => observer.disconnect()
  }, [onVisible])

  return <div ref={end}><Loading /></div>
}
