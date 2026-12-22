import { useRouter } from 'expo-router'
import { useRef, useState } from 'react'
import { Text } from 'react-native'
import { api } from '@/api/client'
import { useAuth } from '@/auth/AuthContext'
import { leaveLogin } from '@/auth/leaveLogin'
import { AccountPage } from '@/components/AccountPage'
import { Button } from '@/components/Button'
import { Field, type Box } from '@/components/Field'
import { ErrorMessage } from '@/components/Message'
import { errorMessage, hiddenNameMessage, isHiddenNameError } from '@/shared/errors'
import { type } from '@/theme'
import { useAction } from '@/useAction'

export default function Register() {
  const { login } = useAuth()
  const router = useRouter()
  const { busy, error, setError, run } = useAction()
  const [displayName, setDisplayName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const emailBox = useRef<Box>(null)
  const passwordBox = useRef<Box>(null)

  function submit() {
    if (!displayName.trim() || !email.trim()) return setError('اكتب اسمك والإيميل.')
    if (password.length < 8) return setError('الباسورد لازم يكون 8 حروف على الأقل.')
    void run(async () => {
      await api('/api/auth/register', { method: 'POST', token: null, body: { displayName, email: email.trim(), password } })
      await login(email.trim(), password)
      leaveLogin(router)
    }, (e) => isHiddenNameError(e) ? hiddenNameMessage : errorMessage(e, { 409: 'الإيميل ده عليه حساب. سجّل دخولك بيه.' }))
  }

  return (
    <AccountPage>
      <Text accessibilityRole="header" style={type.h1}>حساب جديد</Text>
      <Field
        label="اسمك" autoComplete="name" maxLength={100}
        value={displayName} onChangeText={setDisplayName} returnKeyType="next" submitBehavior="submit" onSubmitEditing={() => emailBox.current?.focus()}
      />
      <Field
        ref={emailBox} label="الإيميل" keyboardType="email-address" autoCapitalize="none" autoCorrect={false} autoComplete="email" maxLength={256}
        value={email} onChangeText={setEmail} returnKeyType="next" submitBehavior="submit" onSubmitEditing={() => passwordBox.current?.focus()}
      />
      <Field
        ref={passwordBox} label="الباسورد (8 حروف على الأقل)" secureTextEntry autoCapitalize="none" autoComplete="new-password" maxLength={128}
        value={password} onChangeText={setPassword} returnKeyType="go" onSubmitEditing={submit}
      />
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <Button kind="primary" label={busy ? 'بنعمل الحساب…' : 'اعمل الحساب'} disabled={busy} onPress={submit} />
      <Text style={type.body}>عندك حساب؟</Text>
      <Button label="سجّل دخولك" onPress={() => router.replace('/login')} />
    </AccountPage>
  )
}
