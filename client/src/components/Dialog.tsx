import { useEffect, useRef, type ReactNode } from 'react'

type Props = { label: string; className?: string; onClose: () => void; children: ReactNode }

/**
 * A window over the page. The browser's own <dialog> keeps the keyboard inside it and closes on Esc.
 * Render it only while it should be open.
 */
export function Dialog({ label, className = '', onClose, children }: Props) {
  const ref = useRef<HTMLDialogElement>(null)

  // "Modal" can only be asked for in code, not in the HTML.
  useEffect(() => {
    const dialog = ref.current
    dialog?.showModal()
    return () => dialog?.close()
  }, [])

  return (
    <dialog
      ref={ref}
      className={`dialog ${className}`}
      aria-label={label}
      // Esc: the parent decides, so its state and the screen stay the same.
      onCancel={(e) => {
        if (e.target !== ref.current) return
        e.preventDefault()
        onClose()
      }}
      // A click on the dark area around it lands on the <dialog> itself, not on its content.
      onClick={(e) => { if (e.target === ref.current) onClose() }}
    >
      <div className="dialog-body">{children}</div>
    </dialog>
  )
}
