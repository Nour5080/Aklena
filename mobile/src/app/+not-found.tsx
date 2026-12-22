import { useRouter, type Href } from 'expo-router'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { Screen } from '@/components/Screen'

/** The generated types only know it as /index, but that address opens nothing. */
const home = '/' as Href

/** A link to a page that the app does not have. */
export default function NotFound() {
  const router = useRouter()
  return (
    <Screen cloth="gingham" back>
      <EmptyState title="الصفحة دي مش موجودة.">
        <Button kind="primary" label="ارجع للرئيسية" onPress={() => router.dismissTo(home)} />
      </EmptyState>
    </Screen>
  )
}
