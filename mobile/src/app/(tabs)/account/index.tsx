import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { Screen } from '@/components/Screen'
import { useOpen } from '@/useOpen'

export default function Account() {
  const { userId, logout } = useAuth()
  const openScreen = useOpen()

  return (
    <Screen cloth="cotton">
      <EmptyState title="حسابي">
        {userId === null ? (
          <>
            <Button kind="primary" label="دخول" onPress={() => openScreen('/login')} />
            <Button label="اعمل حساب" onPress={() => openScreen('/register')} />
          </>
        ) : (
          <>
            <Button label="أكلت إيه" onPress={() => openScreen('/account/history')} />
            <Button label="الإعدادات" onPress={() => openScreen('/account/settings')} />
            <Button kind="quiet" label="خروج" onPress={logout} />
          </>
        )}
      </EmptyState>
    </Screen>
  )
}
