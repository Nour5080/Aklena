type Props = { page: number; pageSize: number; totalCount: number; onChange: (page: number) => void }

export function Pager({ page, pageSize, totalCount, onChange }: Props) {
  const pages = Math.ceil(totalCount / pageSize)
  if (pages <= 1) return null

  return (
    <nav className="pager" aria-label="الصفحات">
      <button type="button" disabled={page <= 1} onClick={() => onChange(page - 1)}>السابق</button>
      <span>صفحة {page} من {pages}</span>
      <button type="button" disabled={page >= pages} onClick={() => onChange(page + 1)}>التالي</button>
    </nav>
  )
}
