import { usePartyPick } from '../partyPick'

type Props = { dishId: string; nameAr: string; className: string; /** The button's look while the dish is not picked. */ addClass: string }

/** Inside a party: add the dish to it, or take your pick back. Nothing outside a party. */
export function PartyPickButton({ dishId, nameAr, className, addClass }: Props) {
  const party = usePartyPick()
  if (!party) return null
  const mine = party.mine.has(dishId)
  const count = party.counts.get(dishId) ?? 0
  return (
    <div className={className}>
      {count > 0 && <p className="hint">{count} عايزينه</p>}
      <button
        type="button"
        className={mine ? 'picked' : addClass}
        aria-label={mine ? `شيل ${nameAr} من اختياراتي` : `ضيف ${nameAr} للّمة`}
        disabled={party.busy}
        onClick={() => party.toggle(dishId)}
      >
        {mine ? 'مضاف، شيله' : 'ضيف للّمة'}
      </button>
    </div>
  )
}
