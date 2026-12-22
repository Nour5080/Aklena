import { getItem, setItem } from 'expo-secure-store'
import { clearToken, saveToken } from '@/auth/session'
import { fakeToken } from '@/test/fakeToken'
import { forgetAllGuestTokens, forgetGuestToken, getGuestToken, saveGuestToken } from './guestTokens'

const inHours = (hours: number) => new Date(Date.now() + hours * 3_600_000).toISOString()
const joined = (guestToken: string | null, hours = 4) =>
  ({ participantId: 'p1', guestToken, guestTokenExpiresAtUtc: guestToken && inHours(hours) })

afterEach(forgetAllGuestTokens)

test('each party has its own token', () => {
  saveGuestToken('one', joined('token-1'))
  saveGuestToken('two', joined('token-2'))
  expect([getGuestToken('one'), getGuestToken('two'), getGuestToken('three')]).toEqual(['token-1', 'token-2', null])
})

test('a logged-in user gets no guest token, so nothing is saved', () => {
  saveGuestToken('one', joined(null))
  expect(getGuestToken('one')).toBeNull()
})

test('an expired one is null, and gone from the storage', () => {
  saveGuestToken('one', joined('token-1', -0.1))
  expect(getGuestToken('one')).toBeNull()
  expect(getItem('aklena.party.one')).toBeFalsy()
})

test('a broken value is the same as none', () => {
  setItem('aklena.party.one', '{"token":')
  expect(getGuestToken('one')).toBeNull()
})

test('forgetGuestToken leaves the other parties', () => {
  saveGuestToken('one', joined('token-1'))
  saveGuestToken('two', joined('token-2'))
  forgetGuestToken('one')
  expect([getGuestToken('one'), getGuestToken('two')]).toEqual([null, 'token-2'])
  expect(getItem('aklena.party.one')).toBeFalsy()
})

const saveTwo = () => {
  saveGuestToken('one', joined('token-1'))
  saveGuestToken('two', joined('token-2'))
}
const stored = () => ['one', 'two'].map((code) => getItem(`aklena.party.${code}`)).filter(Boolean)

test('forgetAllGuestTokens leaves none in the storage', () => {
  saveTwo()
  expect(stored()).toHaveLength(2)
  forgetAllGuestTokens()
  expect(stored()).toEqual([])
})

test('also those saved before the app was closed and opened', () => {
  saveTwo()
  jest.isolateModules(() => {
    // The same storage, but nothing in memory.
    jest.doMock('expo-secure-store', () => ({ getItem, setItem }))
    const again = require('./guestTokens') as typeof import('./guestTokens')
    expect(again.getGuestToken('one')).toBe('token-1')
    again.forgetAllGuestTokens()
  })
  jest.dontMock('expo-secure-store')
  expect(stored()).toEqual([])
})

test('logging out deletes them (D-98)', () => {
  saveToken(fakeToken())
  saveTwo()
  clearToken()
  expect(stored()).toEqual([])
})

test('a guest who logs in keeps them: the login only clears an old login first', () => {
  saveTwo()
  clearToken()
  expect(stored()).toHaveLength(2)
})
