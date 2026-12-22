import { useRouter } from 'expo-router'
import { useState } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { api } from '@/api/client'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { startsArabic } from '@/direction'
import { errorMessage } from '@/shared/errors'
import { methodStatusLabels } from '@/shared/labels'
import type { PreparationMethod } from '@/shared/types'
import { colors, type } from '@/theme'
import { useAction } from '@/useAction'
import { BilingualText } from './BilingualText'
import { Button } from './Button'
import { Chip } from './Chip'
import { ConfirmDialog } from './ConfirmDialog'
import { Field } from './Field'
import { ErrorMessage, Loading, OkMessage } from './Message'
import { Panel } from './Panel'

/** Other people's ways to cook the dish, plus a form to share your own (logged in only). */
export function PreparationMethods({ dishId, askToLogin }: { dishId: string; askToLogin: boolean }) {
  const { userId } = useAuth()
  const router = useRouter()
  const methods = useApi<PreparationMethod[]>(`/api/dishes/${dishId}/methods`)
  const { busy, error, run } = useAction()
  const [writing, setWriting] = useState(false)
  const [deleting, setDeleting] = useState<string | null>(null)

  const remove = (id: string) => run(async () => {
    await api(`/api/methods/${id}`, { method: 'DELETE' })
    methods.reload()
  }, (e) => errorMessage(e, { 404: 'الطريقة دي مش موجودة.' }))

  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={type.h2}>طرق تحضير تانية</Text>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {methods.loading && <Loading />}
      {methods.error !== undefined && <ErrorMessage onRetry={methods.reload}>{errorMessage(methods.error)}</ErrorMessage>}
      {methods.data?.length === 0 && <Text style={type.hint}>لسه محدش شارك طريقة تانية.</Text>}
      {methods.data?.map((m) => (
        <View key={m.id} style={styles.method}>
          <BilingualText text={m.title} isArabic={startsArabic(m.title)} style={type.h3} />
          <Text style={type.hint}>بقلم {m.authorName}</Text>
          <BilingualText text={m.instructions} isArabic={startsArabic(m.instructions)} />
          {m.isMine && (
            <View style={styles.mine}>
              {m.status !== 'Published' && <Chip label={methodStatusLabels[m.status]} />}
              <Button kind="danger" label="امسح" disabled={busy} onPress={() => setDeleting(m.id)} />
            </View>
          )}
        </View>
      ))}

      {userId === null ? askToLogin && <Button label="سجّل دخول عشان تشارك طريقتك" onPress={() => router.push('/login')} />
        : writing ? <MethodForm dishId={dishId} onSent={methods.reload} />
        : <Button label="شارك طريقتك" onPress={() => setWriting(true)} />}

      {deleting && (
        <ConfirmDialog
          title="تمسح الطريقة دي؟" text="مش هتعرف ترجّعها بعد كده." safeLabel="سيبها" actLabel="امسحها"
          onClose={() => setDeleting(null)} onAct={() => void remove(deleting)}
        />
      )}
    </View>
  )
}

const limits = 'العنوان من 3 لـ 100 حرف، والخطوات من 20 لـ 4000 حرف.'

function MethodForm({ dishId, onSent }: { dishId: string; onSent: () => void }) {
  const { busy, error, setError, run } = useAction()
  const [title, setTitle] = useState('')
  const [instructions, setInstructions] = useState('')
  const [sent, setSent] = useState(false)

  function submit() {
    setSent(false)
    const body = { title: title.trim(), instructions: instructions.trim() }
    if (body.title.length < 3 || body.instructions.length < 20) return setError(limits)
    void run(async () => {
      await api(`/api/dishes/${dishId}/methods`, { method: 'POST', body })
      setTitle('')
      setInstructions('')
      setSent(true)
      onSent()
    }, (e) => errorMessage(e, { 400: `${limits} ولو عندك 3 طرق مستنية مراجعة، استنى لما تتراجع.` }))
  }

  return (
    <Panel>
      <Text accessibilityRole="header" style={type.h3}>شارك طريقتك</Text>
      <Field label="العنوان" maxLength={100} value={title} onChangeText={setTitle} />
      <Field label="الخطوات" multiline maxLength={4000} value={instructions} onChangeText={setInstructions} />
      <Text style={type.hint}>{instructions.length}/4000</Text>
      {error && <ErrorMessage>{error}</ErrorMessage>}
      {sent && <OkMessage>اتبعتت! هتظهر للناس بعد المراجعة.</OkMessage>}
      <Button kind="primary" label={busy ? 'بنبعت…' : 'ابعت'} disabled={busy} onPress={submit} />
    </Panel>
  )
}

const styles = StyleSheet.create({
  section: { gap: 14 },
  method: { gap: 4, borderStartWidth: 6, borderColor: colors.rim, paddingStart: 14 },
  mine: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: 12, marginTop: 6 },
})
