import { useRef, useState } from 'react'
import { Text } from 'react-native'
import { api } from '@/api/client'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { Button } from '@/components/Button'
import { Field, type Box } from '@/components/Field'
import { ErrorMessage, Loading, OkMessage } from '@/components/Message'
import { NeedsLogin } from '@/components/NeedsLogin'
import { Panel } from '@/components/Panel'
import { Screen } from '@/components/Screen'
import { ApiError, errorMessage } from '@/shared/errors'
import type { Settings as SettingsData } from '@/shared/types'
import { type } from '@/theme'
import { useAction } from '@/useAction'
import { version } from '@/version'

const minDays = 1
const maxDays = 60 // D-45, same limits as the server

export default function Settings() {
  return <NeedsLogin back><SettingsScreen /></NeedsLogin>
}

function SettingsScreen() {
  const settings = useApi<SettingsData>('/api/me/settings')

  return (
    <Screen cloth="cotton" back>
      {settings.loading && <Loading />}
      {settings.error !== undefined && <ErrorMessage onRetry={settings.reload}>{errorMessage(settings.error)}</ErrorMessage>}
      {settings.data && (
        <>
          {/* The form starts from the saved value; it is a separate component so its state begins with that value. */}
          <CooldownForm initial={settings.data.cooldownDays} />
          <PasswordForm />
          <Devices />
        </>
      )}
      <Text style={[type.hint, { textAlign: 'center' }]}>أكلنا {version}</Text>
    </Screen>
  )
}

function CooldownForm({ initial }: { initial: number }) {
  const { busy, error, setError, run } = useAction()
  const [days, setDays] = useState(String(initial))
  const [saved, setSaved] = useState(false)

  function submit() {
    setSaved(false)
    const number = /^\d+$/.test(days) ? Number(days) : 0
    if (number < minDays || number > maxDays) return setError(`اكتب رقم من ${minDays} لـ ${maxDays}.`)
    void run(async () => {
      await api('/api/me/settings', { method: 'PUT', body: { cooldownDays: number } })
      setSaved(true)
    })
  }

  return (
    <Panel>
      <Text accessibilityRole="header" style={type.h1}>الإعدادات</Text>
      <Field
        label="الطبق اللي أكلته يرجع لأول القايمة بعد كام يوم؟" keyboardType="number-pad" maxLength={2}
        value={days} onChangeText={(text) => { setDays(text); setSaved(false) }} returnKeyType="done" onSubmitEditing={submit}
      />
      <Text style={type.hint}>من {minDays} لـ {maxDays} يوم. قبلها بيفضل الطبق نازل في الترتيب، وكل ما الأيام تعدّي بيطلع.</Text>
      {saved && <OkMessage>اتحفظ.</OkMessage>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <Button kind="primary" label={busy ? 'بنحفظ…' : 'احفظ'} disabled={busy} onPress={submit} />
    </Panel>
  )
}

/** The server's English detail says which 400 it is. */
function passwordError(error: unknown): string {
  if (error instanceof ApiError && error.status === 400) {
    if (error.message.includes('current password')) {
      return 'الباسورد الحالي غلط. بعد 5 محاولات غلط لازم تستنى 5 دقايق.'
    }
    if (error.message.includes('different')) return 'الباسورد الجديد لازم يكون غير الحالي.'
  }
  return errorMessage(error, { 409: 'حصل تغيير تاني في حسابك في نفس اللحظة. جرّب تاني.' })
}

function PasswordForm() {
  const { changePassword } = useAuth()
  const { busy, error, setError, run } = useAction()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [again, setAgain] = useState('')
  const [saved, setSaved] = useState(false)
  const nextBox = useRef<Box>(null)
  const againBox = useRef<Box>(null)

  function submit() {
    setSaved(false)
    if (!current) return setError('اكتب الباسورد الحالي.')
    if (next.length < 8) return setError('الباسورد الجديد لازم يكون 8 حروف على الأقل.')
    // A typing mistake would lock the owner out: there is no "forgot password" to fix it.
    if (next !== again) return setError('الباسورد الجديد مش زي بعضه في الخانتين.')
    void run(async () => {
      await changePassword(current, next)
      setCurrent('')
      setNext('')
      setAgain('')
      setSaved(true)
    }, passwordError)
  }

  const box = { secureTextEntry: true, autoCapitalize: 'none', maxLength: 128, submitBehavior: 'submit' } as const

  return (
    <Panel>
      <Text accessibilityRole="header" style={type.h2}>الباسورد</Text>
      <Field
        {...box} label="الباسورد الحالي" autoComplete="current-password"
        value={current} onChangeText={setCurrent} returnKeyType="next" onSubmitEditing={() => nextBox.current?.focus()}
      />
      <Field
        {...box} ref={nextBox} label="الباسورد الجديد (8 حروف على الأقل)" autoComplete="new-password"
        value={next} onChangeText={setNext} returnKeyType="next" onSubmitEditing={() => againBox.current?.focus()}
      />
      <Field
        {...box} ref={againBox} label="اكتب الجديد تاني" autoComplete="new-password"
        value={again} onChangeText={setAgain} returnKeyType="go" onSubmitEditing={submit}
      />
      <Text style={type.hint}>لما تغيّره، أي جهاز تاني مفتوح بحسابك هيخرج. الجهاز ده هيفضل مفتوح.</Text>
      {saved && <OkMessage>اتغيّر. أي جهاز تاني كان مفتوح خرج.</OkMessage>}
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <Button kind="primary" label={busy ? 'بنغيّره…' : 'غيّر الباسورد'} disabled={busy} onPress={submit} />
    </Panel>
  )
}

/** Cancels every token of this account on the server, so this phone has to log in again too. */
function Devices() {
  const { logout } = useAuth()
  const { busy, error, run } = useAction()

  return (
    <Panel>
      <Text accessibilityRole="header" style={type.h2}>الأجهزة</Text>
      <Text style={type.hint}>لو نسيت حسابك مفتوح على جهاز تاني، اخرج من كل الأجهزة. هتسجّل دخولك من جديد هنا كمان.</Text>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <Button
        kind="danger" label={busy ? 'بنخرّجك…' : 'اخرج من كل الأجهزة'} disabled={busy}
        onPress={() => void run(async () => {
          await api('/api/auth/logout-everywhere', { method: 'POST' })
          logout()
        })}
      />
    </Panel>
  )
}
