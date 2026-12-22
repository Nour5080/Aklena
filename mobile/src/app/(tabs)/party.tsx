import { Image } from 'expo-image'
import { useRouter } from 'expo-router'
import { useState } from 'react'
import { StyleSheet, Text } from 'react-native'
import { api } from '@/api/client'
import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/Button'
import { Field } from '@/components/Field'
import { ErrorMessage } from '@/components/Message'
import { Panel } from '@/components/Panel'
import { Screen } from '@/components/Screen'
import { partyCodeFrom, roomLink } from '@/party/link'
import { type } from '@/theme'
import { useAction } from '@/useAction'

export default function PartyTab() {
  return (
    <Screen cloth="gingham">
      <StartParty />
      <PasteLink />
    </Screen>
  )
}

function StartParty() {
  const { userId } = useAuth()
  const router = useRouter()
  const { busy, error, run } = useAction()

  const start = () => void run(async () => {
    // 200 means you already have an open party: the answer is the same, so we just go to it.
    const { code } = await api<{ code: string }>('/api/parties', { method: 'POST' })
    router.push(roomLink(code))
  })

  return (
    <Panel>
      <Image source={require('../../../assets/tray.webp')} style={styles.tray} />
      <Text accessibilityRole="header" style={[type.h1, styles.center]}>لمّة</Text>
      <Text style={[type.body, styles.center]}>
        ابدأ لمّة وابعت اللينك لصحابك. كل واحد يختار الأكلات اللي نفسه فيها،
        وإنت تقرر هتاكلوا إيه. اللي ملوش حساب يقدر يدخل باسمه بس.
      </Text>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {userId === null
        ? <Button kind="primary" label="سجّل دخول عشان تبدأ لمّة" onPress={() => router.push('/login')} />
        : <Button kind="hot" label={busy ? 'بنجهّز اللمّة…' : 'ابدأ لمّة'} disabled={busy} onPress={start} />}
    </Panel>
  )
}

function PasteLink() {
  const router = useRouter()
  const [text, setText] = useState('')
  const [wrong, setWrong] = useState(false)

  function open() {
    const code = partyCodeFrom(text)
    setWrong(code === null)
    if (code === null) return
    setText('')
    router.push(roomLink(code))
  }

  return (
    <Panel>
      <Text accessibilityRole="header" style={type.h2}>حد بعتلك لينك؟</Text>
      <Field
        label="الصق لينك اللمّة هنا" keyboardType="url" autoCapitalize="none" autoCorrect={false} maxLength={2000}
        value={text} onChangeText={(next) => { setText(next); setWrong(false) }} returnKeyType="go" onSubmitEditing={open}
      />
      {wrong && <ErrorMessage>ده مش لينك لمّة. انسخ اللينك كله والصقه هنا.</ErrorMessage>}
      <Button label="افتح اللمّة" disabled={text.trim() === ''} onPress={open} />
    </Panel>
  )
}

const styles = StyleSheet.create({
  tray: { alignSelf: 'center', width: 180, height: 180 },
  center: { textAlign: 'center' },
})
