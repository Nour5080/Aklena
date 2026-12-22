import { useRouter } from 'expo-router'
import { useEffect } from 'react'
import { Text, View } from 'react-native'
import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/Button'
import { FridgePicker } from '@/components/FridgePicker'
import { ErrorMessage, Loading } from '@/components/Message'
import { Screen } from '@/components/Screen'
import { TextLink } from '@/components/TextLink'
import { listLink } from '@/dishes/listLink'
import { useFridge } from '@/fridge/fridgeContext'
import { type } from '@/theme'
import { useOnReturn } from '@/useOnReturn'
import { useOpen } from '@/useOpen'

/** What is at home: in the account when logged in, only in memory for a visitor (D-82, D-83). */
// Above the tabs, not inside one, so that Back returns to the screen it was opened from: the cart or the list.
export default function FridgeScreen() {
  const { userId } = useAuth()
  const router = useRouter()
  const openScreen = useOpen()
  const { ids, ready, error, failed, add, remove, clear, reload, refresh } = useFridge()
  // It may have changed on the website since the app was opened.
  useEffect(() => refresh(), [refresh])
  useOnReturn(refresh)

  return (
    <Screen back>
      <View>
        <Text accessibilityRole="header" style={type.h1}>عندي إيه في التلاجة؟</Text>
        <Text style={type.hint}>زوّد اللي عندك، ونقولك تقدر تعمل إيه.</Text>
        {userId !== null ? <Text style={type.hint}>محفوظة في حسابك.</Text> : (
          <Text style={type.hint}>
            بتاعتك إنت بس، وبتفضى لما الأبلكيشن يتقفل.{' '}
            <TextLink label="سجّل دخول" onPress={() => openScreen('/login')} /> عشان يبقى ليك تلاجة محفوظة.
          </Text>
        )}
      </View>
      {!ready ? <Loading /> : (
        <>
          {error && <ErrorMessage onRetry={reload}>{error}</ErrorMessage>}
          {!failed && (
            // key: what one person searched for is not there for the next one
            <FridgePicker key={userId} ids={ids} onAdd={add} onRemove={remove} onClear={clear}>
              <Button kind="primary" label="وريني اللي أقدر أعمله" onPress={() => router.dismissTo(listLink({ fridge: true }))} />
            </FridgePicker>
          )}
        </>
      )}
    </Screen>
  )
}
