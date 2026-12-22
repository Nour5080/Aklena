import { clearToken, getToken, saveToken } from '@/auth/session'
import { fakeFetch, json } from '@/test/fakeFetch'
import { fakeToken } from '@/test/fakeToken'
import { api } from './client'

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
  fakeFetch(new Response('<html>', { status: 502 }))
  await expect(api('/api/cart')).rejects.toMatchObject({ status: 502 })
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
