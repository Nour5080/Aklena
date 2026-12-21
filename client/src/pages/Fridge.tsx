import { Link } from 'react-router-dom'
import { FridgePicker } from '../components/FridgePicker'
import { ErrorMessage, Loading } from '../components/Message'
import { useAuth } from '../auth/AuthContext'
import { useFridge } from '../fridgeContext'
import { toHave } from '../fridge'

/** What is at home: in the account when logged in, in this browser for a visitor (D-49, D-82). */
export function Fridge() {
  const { role } = useAuth()
  const { ids, ready, error, failed, add, remove, clear, reload } = useFridge()

  return (
    <>
      <header className="page-title">
        <h1>عندي إيه في التلاجة؟</h1>
        <p className="hint">زوّد اللي عندك، ونقولك تقدر تعمل إيه.</p>
        <p className="hint">
          {role !== null ? 'محفوظة في حسابك.' : (
            <>
              محفوظة على الجهاز ده بس. <Link to="/login" state={{ from: '/fridge' }}>سجّل دخول</Link> عشان تتحفظ في حسابك.
            </>
          )}
        </p>
      </header>
      {!ready ? <Loading /> : (
        <>
          {error && <ErrorMessage onRetry={reload}>{error}</ErrorMessage>}
          {!failed && (
            <FridgePicker ids={ids} onAdd={add} onRemove={remove} onClear={clear}>
              <Link to={`/dishes?have=${toHave(ids)}`} className="button primary">وريني اللي أقدر أعمله</Link>
            </FridgePicker>
          )}
        </>
      )}
    </>
  )
}
