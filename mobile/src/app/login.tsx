import { useRouter } from 'expo-router'
import { useRef, useState } from 'react'
import { Text } from 'react-native'
import { useAuth } from '@/auth/AuthContext'
import { leaveLogin } from '@/auth/leaveLogin'
import { AccountPage } from '@/components/AccountPage'
import { Button } from '@/components/Button'
import { Field, type Box } from '@/components/Field'
import { ErrorMessage } from '@/components/Message'
import { errorMessage } from '@/shared/errors'
import { type } from '@/theme'
import { useAction } from '@/useAction'

export default function Login() {
  const { login } = useAuth()
  const router = useRouter()
  const { busy, error, setError, run } = useAction()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const passwordBox = useRef<Box>(null)

  function submit() {
    if (!email.trim() || !password) return setError('اكتب الإيميل والباسورد.')
    void run(async () => {
      await login(email.trim(), password)
      leaveLogin(router)
    }, (e) => errorMessage(e, { 401: 'الإيميل أو الباسورد غلط. بعد 5 محاولات غلط لازم تستنى 5 دقايق.' }))
  }

  return (
    <AccountPage>
      <Text accessibilityRole="header" style={type.h1}>تسجيل الدخول</Text>
      <Field
        label="الإيميل" keyboardType="email-address" autoCapitalize="none" autoCorrect={false} autoComplete="email" maxLength={256}
        value={email} onChangeText={setEmail} returnKeyType="next" submitBehavior="submit" onSubmitEditing={() => passwordBox.current?.focus()}
      />
      <Field
        ref={passwordBox} label="الباسورد" secureTextEntry autoCapitalize="none" autoComplete="current-password" maxLength={128}
        value={password} onChangeText={setPassword} returnKeyType="go" onSubmitEditing={submit}
      />
      {error && <ErrorMessage>{error}</ErrorMessage>}
      <Button kind="primary" label={busy ? 'بندخّلك…' : 'دخول'} disabled={busy} onPress={submit} />
      <Text style={type.body}>معندكش حساب؟</Text>
      {/* replace, so after either form one step back is the screen that asked for the login */}
      <Button label="اعمل حساب" onPress={() => router.replace('/register')} />
    </AccountPage>
  )
}
