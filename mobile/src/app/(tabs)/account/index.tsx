import { useRouter } from 'expo-router'
import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { Screen } from '@/components/Screen'

export default function Account() {
  const { userId, logout } = useAuth()
  const router = useRouter()

  return (
    <Screen cloth="cotton">
      <EmptyState title="حسابي">
        {userId === null ? (
          <>
            <Button kind="primary" label="دخول" onPress={() => router.push('/login')} />
            <Button label="اعمل حساب" onPress={() => router.push('/register')} />
          </>
        ) : (
          <>
            <Button label="أكلت إيه" onPress={() => router.push('/account/history')} />
            <Button label="الإعدادات" onPress={() => router.push('/account/settings')} />
            <Button kind="quiet" label="خروج" onPress={logout} />
          </>
        )}
      </EmptyState>
    </Screen>
  )
}
