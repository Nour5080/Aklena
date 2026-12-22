import { clearToken, getToken, saveToken } from '@/auth/session'
import { fakeFetch, json } from '@/test/fakeFetch'
import { fakeToken } from '@/test/fakeToken'
import { api, maxWait } from './client'

const token = fakeToken()
const refused = () => json(401, { detail: 'no' })

beforeEach(() => saveToken(token))
afterEach(clearToken)

test('api_sendsTheSessionToken', async () => {
  const fetch = fakeFetch(json(200, { ok: true }))

  await expect(api('/api/cart')).resolves.toEqual({ ok: true })

  const [url, init] = fetch.mock.calls[0]!
  expect(url).toBe('http://localhost:5095/api/cart')
  expect(init.headers).toMatchObject({ Authorization: `Bearer ${token}` })
})

test('api_givenNoToken_sendsNone', async () => {
  const fetch = fakeFetch(json(200, {}))
  await api('/api/dishes', { token: null })
  expect(fetch.mock.calls[0]![1].headers).not.toHaveProperty('Authorization')
})

test('api_noConnection_isStatus0', async () => {
  fakeFetch(new TypeError('Network request failed'))
  await expect(api('/api/cart')).rejects.toMatchObject({ status: 0 })
})

test('api_aBrokenAnswer_isAnApiError', async () => {
  fakeFetch(new Response('<html>', { status: 500 }))
  await expect(api('/api/cart')).rejects.toMatchObject({ status: 500 })
})

test.each([502, 503, 504])('api_%s_isStatus0: the host answered, not our server', async (status) => {
  fakeFetch(new Response('<html>', { status }))
  await expect(api('/api/cart')).rejects.toMatchObject({ status: 0 })
})

describe('no answer', () => {
  beforeEach(() => jest.useFakeTimers())
  afterEach(() => jest.useRealTimers())
  const never = () => new Promise<never>(() => {})

  test('api_noAnswerAtAll_stopsWithStatus0', async () => {
    const fetch = fakeFetch(never)
    const failed = expect(api('/api/cart')).rejects.toMatchObject({ status: 0 })
    await jest.advanceTimersByTimeAsync(maxWait)
    await failed
    expect(fetch.mock.calls[0]![1].signal?.aborted).toBe(true)
  })

  test('api_anAnswerThatStopsHalfway_stopsWithStatus0', async () => {
    fakeFetch({ ok: true, status: 200, json: never } as unknown as Response)
    const failed = expect(api('/api/cart')).rejects.toMatchObject({ status: 0 })
    await jest.advanceTimersByTimeAsync(maxWait)
    await failed
  })

  test('api_answerInTime_leavesNoTimer', async () => {
    fakeFetch(json(200, {}))
    await api('/api/cart')
    expect(jest.getTimerCount()).toBe(0)
  })
})

test('api_cancelledByTheScreen_cancelsTheRequest', async () => {
  const fetch = fakeFetch(json(200, {}))
  fetch.mockImplementation((_, init) => new Promise((_resolve, reject) => {
    init.signal!.addEventListener('abort', () => reject(new Error('aborted')))
  }))
  const screen = new AbortController()
  const failed = expect(api('/api/cart', { signal: screen.signal })).rejects.toThrow('aborted')
  screen.abort()
  await failed
})

test('api_401_withTheSessionToken_logsOut', async () => {
  fakeFetch(refused())
  await expect(api('/api/cart')).rejects.toMatchObject({ status: 401, message: 'no' })
  expect(getToken()).toBeNull()
})

test('api_401_withAGivenToken_doesNotLogOut', async () => {
  fakeFetch(refused())
  await expect(api('/api/parties/x', { token: 'guest' })).rejects.toMatchObject({ status: 401 })
  expect(getToken()).toBe(token)
})

test('api_401_forAnOlderToken_doesNotLogOut', async () => {
  const newer = fakeToken({ ageHours: 1 })
  fakeFetch(async () => {
    saveToken(newer) // the password changed while this request was on its way
    return refused()
  })
  await expect(api('/api/cart')).rejects.toMatchObject({ status: 401 })
  expect(getToken()).toBe(newer)
})

test('api_204_returnsUndefined', async () => {
  fakeFetch(new Response(null, { status: 204 }))
  await expect(api('/api/cart/1', { method: 'DELETE' })).resolves.toBeUndefined()
})
