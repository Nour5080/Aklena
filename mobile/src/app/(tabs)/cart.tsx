import { EmptyState } from '@/components/EmptyState'
import { NeedsLogin } from '@/components/NeedsLogin'
import { Screen } from '@/components/Screen'

export default function Cart() {
  return <NeedsLogin><Screen cloth="gingham"><EmptyState title="السلة" /></Screen></NeedsLogin>
}
