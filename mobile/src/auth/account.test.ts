import { getGuestToken, saveGuestToken } from '@/party/guestTokens'
import { fakeFetch, json } from '@/test/fakeFetch'
import { fakeToken } from '@/test/fakeToken'
import { accountError, changePassword, login, logoutEverywhere } from './account'
import { clearToken, getToken, saveToken } from './session'

const mine = fakeToken()
const fresh = fakeToken({ ageHours: 1 })
const other = fakeToken({ sub: 'user-2' })
const answer = (accessToken: string) => json(200, { accessToken })

afterEach(clearToken)

test('login_savesTheToken', async () => {
  fakeFetch(answer(mine))
  await login('a@b.c', 'password')
  expect(getToken()).toBe(mine)
})

test('login_phoneClockTooFarAhead_saysSo', async () => {
  saveGuestToken('one', { participantId: 'p', guestToken: 'guest', guestTokenExpiresAtUtc: '2027-01-01T00:00:00Z' })
  fakeFetch(answer(fakeToken({ ageHours: 8 * 24 })))
  const error = await login('a@b.c', 'password').catch((e: unknown) => e)
  expect(accountError(error)).toContain('ساعة الموبايل')
  expect([getToken(), getGuestToken('one')]).toEqual([null, 'guest'])
})

describe('changePassword', () => {
  test('savesTheNewToken', async () => {
    saveToken(mine)
    fakeFetch(answer(fresh))
    await changePassword('old', 'new')
    expect(getToken()).toBe(fresh)
  })

  test('answerAfterARenewal_isSaved', async () => {
    saveToken(mine)
    fakeFetch(async () => {
      saveToken(fakeToken({ ageHours: 2 }))
      return answer(fresh)
    })
    await changePassword('old', 'new')
    expect(getToken()).toBe(fresh)
  })

  test.each([['a logout', null], ['another login', other]])('answerAfter %s is dropped', async (_, now) => {
    saveToken(mine)
    fakeFetch(async () => {
      clearToken()
      if (now) saveToken(now)
      return answer(fresh)
    })
    await changePassword('old', 'new')
    expect(getToken()).toBe(now)
  })
})

describe('logoutEverywhere', () => {
  test('logsOutHereToo', async () => {
    saveToken(mine)
    fakeFetch(new Response(null, { status: 204 }))
    await logoutEverywhere()
    expect(getToken()).toBeNull()
  })

  test('answerAfterAnotherLogin_leavesThatOne', async () => {
    saveToken(mine)
    fakeFetch(async () => {
      saveToken(other)
      return new Response(null, { status: 204 })
    })
    await logoutEverywhere()
    expect(getToken()).toBe(other)
  })
})
