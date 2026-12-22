import { getItem } from 'expo-secure-store'
import { fakeToken } from '@/test/fakeToken'
import { clearToken, getToken, onTokenChange, readRole, readUserId, saveToken, shouldRenew } from './session'

afterEach(clearToken)

describe('shouldRenew', () => {
  test.each([
    ['younger than a day', fakeToken({ ageHours: 23.9 }), false],
    ['older than a day', fakeToken({ ageHours: 24.1 }), true],
    ['an old admin token', fakeToken({ ageHours: 25, role: 'Admin' }), false],
    ['expired', fakeToken({ ageHours: 7 * 24 + 1 }), false],
    ['not a token', 'abc', false],
  ])('%s', (_, token, wanted) => {
    saveToken(token)
    expect(shouldRenew(Date.now())).toBe(wanted)
  })

  test('without a token', () => expect(shouldRenew(Date.now())).toBe(false))
})

test('a valid token tells who is logged in', () => {
  saveToken(fakeToken({ sub: 'nour', role: 'User' }))
  expect([readUserId(), readRole()]).toEqual(['nour', 'User'])
})

test.each([['expired', fakeToken({ ageHours: 200 })], ['broken', 'a.b.c']])('%s token: a visitor', (_, token) => {
  saveToken(token)
  expect([readUserId(), readRole()]).toEqual([null, null])
})

test('clearToken leaves nothing in the phone\'s storage', () => {
  const token = fakeToken()
  saveToken(token)
  expect(getItem('aklena.token')).toBe(token)
  clearToken()
  expect(getToken()).toBeNull()
  expect(getItem('aklena.token')).toBeFalsy()
})

test('the token is still there after the app is closed and opened', () => {
  const token = fakeToken()
  saveToken(token)
  jest.isolateModules(() => {
    jest.doMock('expo-secure-store', () => ({ getItem: () => token }))
    expect((require('./session') as typeof import('./session')).getToken()).toBe(token)
  })
  jest.dontMock('expo-secure-store')
})

test('a logout works also when the storage does not', () => {
  jest.isolateModules(() => {
    const setItem = jest.fn()
    jest.doMock('expo-secure-store', () => ({ getItem: () => null, setItem }))
    const session = require('./session') as typeof import('./session')
    session.saveToken(fakeToken())
    const heard = jest.fn()
    session.onTokenChange(heard)
    setItem.mockImplementation(() => { throw new Error('Keystore') })
    session.clearToken()
    expect(session.getToken()).toBeNull()
    expect(heard).toHaveBeenCalledTimes(1)
  })
  jest.dontMock('expo-secure-store')
})

test('onTokenChange hears a login and a logout, until it is stopped', () => {
  const heard = jest.fn()
  const stop = onTokenChange(heard)
  saveToken(fakeToken())
  clearToken()
  stop()
  saveToken(fakeToken())
  expect(heard).toHaveBeenCalledTimes(2)
})
