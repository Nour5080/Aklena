import { Link } from 'react-router-dom'
import { FridgePicker } from '../components/FridgePicker'
import { ErrorMessage, Loading } from '../components/Message'
import { useAuth } from '../auth/AuthContext'
import { useFridge } from '../fridgeContext'

/** What is at home: in the account when logged in, in this tab for a visitor (D-82, D-83). */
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
              بتاعتك إنت بس، وبتفضى لما تقفل الصفحة. <Link to="/login" state={{ from: '/fridge' }}>سجّل دخول</Link> عشان يبقى ليك تلاجة محفوظة.
            </>
          )}
        </p>
      </header>
      {!ready ? <Loading /> : (
        <>
          {error && <ErrorMessage onRetry={reload}>{error}</ErrorMessage>}
          {!failed && (
            <FridgePicker ids={ids} onAdd={add} onRemove={remove} onClear={clear}>
              <Link to="/dishes?fridge=1" className="button primary">وريني اللي أقدر أعمله</Link>
            </FridgePicker>
          )}
        </>
      )}
    </>
  )
}
