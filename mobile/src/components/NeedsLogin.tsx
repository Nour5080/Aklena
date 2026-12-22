import { useRouter } from 'expo-router'
import type { ReactNode } from 'react'
import { useAuth } from '@/auth/AuthContext'
import { Button } from './Button'
import { EmptyState } from './EmptyState'
import { Screen } from './Screen'

/** Around a screen that needs an account. After the login, the person is back on this screen. `back` as in Screen. */
export function NeedsLogin({ back, children }: { back?: boolean; children: ReactNode }) {
  const { userId } = useAuth()
  const router = useRouter()
  // key: another person starts with a clean screen, with nothing the one before typed or saw.
  if (userId !== null) return <Keyed key={userId}>{children}</Keyed>
  return (
    <Screen cloth="cotton" back={back}>
      <EmptyState title="لازم تسجّل دخولك الأول.">
        <Button kind="primary" label="دخول" onPress={() => router.push('/login')} />
      </EmptyState>
    </Screen>
  )
}

const Keyed = ({ children }: { children: ReactNode }) => children
