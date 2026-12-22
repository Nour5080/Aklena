import { Image } from 'expo-image'
import { useRouter } from 'expo-router'
import { useState } from 'react'
import { StyleSheet, Text } from 'react-native'
import { api } from '@/api/client'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { saveGuestToken } from '@/party/guestTokens'
import { joinError } from '@/party/texts'
import { ApiError, errorMessage } from '@/shared/errors'
import type { JoinResult, PartyPreview } from '@/shared/types'
import { type } from '@/theme'
import { useAction } from '@/useAction'
import { Button } from './Button'
import { Field } from './Field'
import { ErrorMessage, Loading } from './Message'
import { NoParty } from './NoParty'
import { Panel } from './Panel'

type Props = { code: string; /** They were in the party until the host took them out. */ removed: boolean; onJoined: () => void }

/** What a person sees before they are in the party. `onJoined` makes the room load. */
export function JoinParty({ code, removed, onJoined }: Props) {
  const { userId } = useAuth()
  const router = useRouter()
  const preview = useApi<PartyPreview>(`/api/parties/${code}/preview`)
  const { busy, error, run } = useAction()
  const [name, setName] = useState('')
  const loggedIn = userId !== null

  const join = () => void run(async () => {
    // A logged-in user sends no body; a visitor sends a name and gets a guest token back.
    const body = loggedIn ? undefined : { guestName: name.trim() }
    saveGuestToken(code, await api<JoinResult>(`/api/parties/${code}/join`, { method: 'POST', body }))
    onJoined()
  }, joinError)

  if (preview.loading) return <Loading />
  if (!preview.data) {
    const notFound = preview.error instanceof ApiError && preview.error.status === 404
    return notFound ? <NoParty /> : <ErrorMessage onRetry={preview.reload}>{errorMessage(preview.error)}</ErrorMessage>
  }

  const { hostName, status, participantCount } = preview.data
  const closed = status !== 'Open'

  return (
    <Panel>
      <Image source={require('../../assets/tray.webp')} style={styles.tray} />
      <Text accessibilityRole="header" style={[type.h1, styles.center]}>لمّة {hostName}</Text>
      <Text style={[type.hint, styles.center]}>{participantCount} في اللمّة</Text>
      {removed && !closed && <Text style={[type.body, styles.center]}>صاحب اللمّة خرّجك منها.</Text>}
      {closed ? (
        <Text style={[type.strong, styles.center]}>اللمّة دي خلصت.</Text>
      ) : (
        <>
          {error && <ErrorMessage>{error}</ErrorMessage>}
          {!loggedIn && (
            <Field
              label="اسمك" maxLength={30} autoComplete="name" value={name} onChangeText={setName}
              returnKeyType="go" onSubmitEditing={() => { if (name.trim()) join() }}
            />
          )}
          <Button
            kind="hot" label={busy ? 'بندخّلك…' : loggedIn ? 'ادخل اللمّة' : 'ادخل'}
            disabled={busy || (!loggedIn && name.trim() === '')} onPress={join}
          />
          {!loggedIn && (
            <>
              <Text style={[type.hint, styles.center]}>عندك حساب؟</Text>
              {/* The login comes back to this screen. */}
              <Button label="سجّل دخولك" onPress={() => router.push('/login')} />
            </>
          )}
        </>
      )}
    </Panel>
  )
}

const styles = StyleSheet.create({
  tray: { alignSelf: 'center', width: 180, height: 180 },
  center: { textAlign: 'center' },
})
