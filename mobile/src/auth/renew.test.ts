import { fakeFetch, json } from '@/test/fakeFetch'
import { fakeToken } from '@/test/fakeToken'
import { renew } from './renew'
import { clearToken, getToken, saveToken } from './session'

const old = fakeToken({ ageHours: 30 })
const renewed = fakeToken()
const answer = () => json(200, { accessToken: renewed, expiresAtUtc: '2027-01-01T00:00:00Z' })

beforeEach(() => saveToken(old))
afterEach(clearToken)

test('renew_savesTheNewToken', async () => {
  const fetch = fakeFetch(answer())
  await renew()
  expect(getToken()).toBe(renewed)
  expect(fetch.mock.calls[0]![0]).toMatch(/\/api\/auth\/renew$/)
})

test('renew_answerAfterLogout_isDropped', async () => {
  fakeFetch(async () => {
    clearToken()
    return answer()
  })
  await renew()
  expect(getToken()).toBeNull()
})

test('renew_answerAfterPasswordChange_isDropped', async () => {
  const afterChange = fakeToken({ ageHours: 1 })
  fakeFetch(async () => {
    saveToken(afterChange)
    return answer()
  })
  await renew()
  expect(getToken()).toBe(afterChange)
})

test('renew_noConnection_keepsTheOldToken', async () => {
  fakeFetch(new TypeError('Network request failed'))
  await renew()
  expect(getToken()).toBe(old)
})

test('renew_429_keepsTheOldToken', async () => {
  fakeFetch(json(429, { detail: 'slow down' }))
  await renew()
  expect(getToken()).toBe(old)
})

test('renew_401_logsOut', async () => {
  fakeFetch(json(401, {}))
  await renew()
  expect(getToken()).toBeNull()
})

test('renew_visitor_asksNothing', async () => {
  clearToken()
  const fetch = fakeFetch(answer())
  await renew()
  expect(fetch).not.toHaveBeenCalled()
})
