import { useState } from 'react'
import { Link } from 'react-router-dom'
import { FridgePicker } from '../components/FridgePicker'
import { loadFridge, saveFridge, toHave } from '../fridge'

/** What is at home, saved in this browser only (D-49). */
export function Fridge() {
  const [ids, setIds] = useState(loadFridge)

  function change(next: number[]) {
    saveFridge(next)
    setIds(next)
  }

  return (
    <>
      <header className="page-title">
        <h1>عندي إيه في التلاجة؟</h1>
        <p className="hint">زوّد اللي عندك، ونقولك تقدر تعمل إيه.</p>
      </header>
      <FridgePicker ids={ids} onChange={change}>
        <Link to={`/dishes?have=${toHave(ids)}`} className="button primary">وريني اللي أقدر أعمله</Link>
      </FridgePicker>
    </>
  )
}
