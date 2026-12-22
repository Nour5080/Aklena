import { useRouter } from 'expo-router'
import { Button } from './Button'
import { EmptyState } from './EmptyState'

export function NoParty() {
  const router = useRouter()
  return (
    <EmptyState title="اللمّة دي مش موجودة.">
      <Button kind="primary" label="ارجع للمّة" onPress={() => router.dismissTo('/party')} />
    </EmptyState>
  )
}
