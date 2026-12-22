// A temporary screen: it proves the doubtful parts of docs/06-mobile-app.md §8 on a real phone. Task 6.3 deletes it.
import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'
import { Image } from 'expo-image'
import * as SecureStore from 'expo-secure-store'
import { useEffect, useRef, useState } from 'react'
import { I18nManager, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native'
import { SafeAreaView } from 'react-native-safe-area-context'
import { cardPhoto } from '@/shared/photoSize'
import { youtubeId } from '@/shared/youtube'

/** The computer's API, through the USB cable: `adb reverse tcp:5095 tcp:5095`. */
const apiUrl = 'http://localhost:5095'

type Result = { ok: boolean; note?: string }
type Party = {
  status: string
  participants: { id: string; name: string }[]
  cart: { dishId: string; nameAr: string; count: number }[]
}

// The answers on the right are the web's, from the same files in client/src.
const videos: [string, string | null][] = [
  ['https://youtu.be/dQw4w9WgXcQ', 'dQw4w9WgXcQ'],
  ['https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=5', 'dQw4w9WgXcQ'],
  ['https://www.youtube.com/shorts/dQw4w9WgXcQ', 'dQw4w9WgXcQ'],
  ['https://example.com/dQw4w9WgXcQ', null],
  ['not a link', null],
]
const oroklini = 'Oroklini%2C_Cyprus%2C_hanging_meat_skewers.jpg'
const photos: [string, string][] = [
  ['https://live.staticflickr.com/1054/4611350135_ec51d1d914_b.jpg', 'https://live.staticflickr.com/1054/4611350135_ec51d1d914_w.jpg'],
  [`https://thumb.wikimedia.org/wikipedia/commons/thumb/2/29/${oroklini}/960px-${oroklini}`, `https://thumb.wikimedia.org/wikipedia/commons/thumb/2/29/${oroklini}/330px-${oroklini}`],
  ['https://upload.wikimedia.org/wikipedia/commons/1/15/Mahshi.jpg', 'https://upload.wikimedia.org/wikipedia/commons/thumb/1/15/Mahshi.jpg/330px-Mahshi.jpg'],
  ['https://www.themealdb.com/images/media/meals/llcbn01574260722.jpg', 'https://www.themealdb.com/images/media/meals/llcbn01574260722.jpg/medium'],
]

/** Wikimedia refuses requests that only name a library, so photos are asked for in the app's name. */
const photoHeaders = { 'User-Agent': 'Aklena/0.1' }
const shown: [string, string][] = [
  ...photos.map(([url]): [string, string] => [url.split('/')[2], cardPhoto(url)]),
  ['thumb file on upload.wikimedia.org', photos[1][1].replace('thumb.wikimedia.org', 'upload.wikimedia.org')],
]

function same(got: unknown, wanted: unknown): Result {
  return got === wanted ? { ok: true } : { ok: false, note: `got ${String(got)}` }
}

function attempt(check: () => Result): Result {
  try {
    return check()
  } catch (error) {
    return { ok: false, note: String(error) }
  }
}

function firstFailure(results: Result[]): Result {
  return results.find((r) => !r.ok) ?? { ok: true }
}

const offlineChecks: [string, () => Result][] = [
  ['RTL', () => same(I18nManager.isRTL, true)],
  ['youtubeId', () => firstFailure(videos.map(([url, id]) => same(youtubeId(url), id)))],
  ['cardPhoto', () => firstFailure([...photos, ['not a link', 'not a link']].map(([url, small]) => same(cardPhoto(url), small)))],
  ['URLSearchParams', () => {
    const query = new URLSearchParams({ search: 'كشري', region: 'x' })
    query.set('region', 'Egypt')
    query.append('have', '1')
    query.append('have', '2')
    query.delete('search')
    query.set('search', 'ملوخية & رز')
    return same(query.toString(), 'region=Egypt&have=1&have=2&search=%D9%85%D9%84%D9%88%D8%AE%D9%8A%D8%A9+%26+%D8%B1%D8%B2')
  }],
  ['atob', () => same(JSON.parse(atob('eyJzdWIiOiIxIn0=')).sub, '1')],
  ['SecureStore', () => {
    SecureStore.setItem('check', 'قيمة')
    return same(SecureStore.getItem('check'), 'قيمة')
  }],
]

async function call<T>(path: string, token?: string, body?: unknown, method = body ? 'POST' : 'GET'): Promise<T> {
  const headers: Record<string, string> = {}
  if (token) headers.Authorization = `Bearer ${token}`
  if (body) headers['Content-Type'] = 'application/json'
  const response = await fetch(apiUrl + path, { method, headers, body: body ? JSON.stringify(body) : undefined })
  if (!response.ok) throw new Error(`${path}: ${response.status}`)
  return response.json() as Promise<T>
}

function Line({ name, result }: { name: string; result?: Result }) {
  const mark = result === undefined ? '…' : result.ok ? 'PASS' : 'FAIL'
  return (
    <View style={styles.line}>
      <Text style={[styles.mark, result && { color: result.ok ? '#1b7a3d' : '#c93224' }]}>{mark}</Text>
      <Text style={styles.text}>{name}{result?.note ? `: ${result.note}` : ''}</Text>
    </View>
  )
}

export default function Checks() {
  const [offline] = useState(() => offlineChecks.map(([name, check]) => ({ name, result: attempt(check) })))
  const [health, setHealth] = useState<Result>()
  const [loaded, setLoaded] = useState<Record<number, Result>>({})
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [login, setLogin] = useState<Result>()
  const [live, setLive] = useState<Result>()
  const [code, setCode] = useState<string>()
  const [party, setParty] = useState<Party>()
  const [changes, setChanges] = useState(0)
  const connection = useRef<HubConnection>(null)

  useEffect(() => {
    fetch(`${apiUrl}/health`)
      .then((r) => setHealth({ ok: r.ok, note: String(r.status) }))
      .catch((error) => setHealth({ ok: false, note: String(error) }))
    return () => {
      void connection.current?.stop()
    }
  }, [])

  async function start() {
    setLogin(undefined)
    setLive(undefined)
    let token: string
    try {
      token = (await call<{ accessToken: string }>('/api/auth/login', undefined, { email: email.trim(), password })).accessToken
      setPassword('')
      setLogin({ ok: true })
    } catch (error) {
      setLogin({ ok: false, note: String(error) })
      return
    }

    try {
      await connection.current?.stop()
      const started = await call<{ code: string }>('/api/parties', token, undefined, 'POST')
      const load = async () => setParty(await call<Party>(`/api/parties/${started.code}`, token))
      await load()
      setCode(started.code)

      const hub = new HubConnectionBuilder()
        .withUrl(`${apiUrl}/hubs/party`, {
          accessTokenFactory: async () =>
            (await call<{ token: string }>('/api/parties/hub-token', token, undefined, 'POST')).token,
          withCredentials: false,
        })
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Warning)
        .build()
      hub.on('PartyChanged', () => {
        setChanges((n) => n + 1)
        void load()
      })
      connection.current = hub
      await hub.start()
      await hub.invoke('Watch', started.code)
      setLive({ ok: true, note: 'connected' })
    } catch (error) {
      setLive({ ok: false, note: String(error) })
    }
  }

  return (
    <SafeAreaView style={styles.page}>
      <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
        <Text style={styles.title}>هناكل إيه النهارده؟</Text>
        <Text style={styles.text}>النص ده بخط IBM Plex Sans Arabic، ولازم يبدأ من اليمين.</Text>
        <Text style={[styles.text, { fontWeight: '700' }]}>وده نفس الخط بالتقيل: كشري، ملوخية، 30 دقيقة.</Text>

        {offline.map(({ name, result }) => <Line key={name} name={name} result={result} />)}
        <Line name="API /health" result={health} />

        <View style={styles.photos}>
          {shown.map(([, url], index) => (
            <Image
              key={url}
              source={{ uri: url, headers: photoHeaders }}
              style={styles.photo}
              onLoad={() => setLoaded((old) => ({ ...old, [index]: { ok: true } }))}
              onError={({ error }) => setLoaded((old) => ({ ...old, [index]: { ok: false, note: error } }))}
            />
          ))}
        </View>
        {shown.map(([name, url], index) => <Line key={url} name={name} result={loaded[index]} />)}

        <TextInput
          style={styles.input} value={email} onChangeText={setEmail} placeholder="الإيميل" placeholderTextColor="#52617a" accessibilityLabel="الإيميل"
          autoCapitalize="none" keyboardType="email-address"
        />
        <TextInput
          style={styles.input} value={password} onChangeText={setPassword} placeholder="كلمة السر" placeholderTextColor="#52617a" accessibilityLabel="كلمة السر"
          secureTextEntry autoCapitalize="none"
        />
        <Pressable style={styles.button} onPress={() => void start()} accessibilityRole="button">
          <Text style={styles.buttonText}>ادخل وابدأ لمّة</Text>
        </Pressable>
        <Line name="Login" result={login} />
        <Line name="SignalR" result={live} />

        {code && party && (
          <View>
            <Text style={styles.text} selectable>{`http://localhost:5173/party/${code}`}</Text>
            <Text style={styles.text}>PartyChanged: {changes}</Text>
            <Text style={styles.text}>الناس: {party.participants.map((p) => p.name).join('، ')}</Text>
            <Text style={styles.text}>الأطباق: {party.cart.map((d) => `${d.nameAr} (${d.count})`).join('، ') || 'مفيش'}</Text>
          </View>
        )}
      </ScrollView>
    </SafeAreaView>
  )
}

const styles = StyleSheet.create({
  page: { flex: 1, backgroundColor: '#eef3f8' },
  content: { padding: 16, gap: 8 },
  title: { fontFamily: 'Lalezar', fontSize: 32, color: '#1d4e9e' },
  text: { fontFamily: 'IBMPlexSansArabic', fontSize: 16, color: '#14233d', flexShrink: 1 },
  line: { flexDirection: 'row', gap: 8 },
  mark: { width: 48, fontWeight: '700', color: '#52617a' },
  photos: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  photo: { width: 72, height: 72, borderRadius: 36, backgroundColor: '#cbd6e4' },
  input: { backgroundColor: '#fff', borderWidth: 1, borderColor: '#cbd6e4', borderRadius: 8, padding: 12, fontFamily: 'IBMPlexSansArabic' },
  button: { backgroundColor: '#1d4e9e', borderRadius: 8, padding: 14, alignItems: 'center' },
  buttonText: { color: '#fff', fontFamily: 'IBMPlexSansArabic', fontWeight: '700', fontSize: 16 },
})
