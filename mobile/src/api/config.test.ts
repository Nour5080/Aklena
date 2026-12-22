import { addressOf } from './config'

const name = 'EXPO_PUBLIC_API_URL'
const local = 'http://localhost:5095'

test('a release build with an http:// address fails to start with a clear message', () =>
  expect(() => addressOf(name, 'http://api.example.com', local, false)).toThrow('EXPO_PUBLIC_API_URL must be an https address'))

test.each([undefined, '', 'api.example.com', 'https://'])('a release build with %p as its address fails too', (value) =>
  expect(() => addressOf(name, value, local, false)).toThrow('must be an https address'))

test('a release build takes an https address, without the last slash', () =>
  expect(addressOf(name, 'https://api.example.com/', local, false)).toBe('https://api.example.com'))

test('a development build uses the computer when no address is given', () =>
  expect(addressOf(name, undefined, local, true)).toBe(local))

test('a development build may use http', () =>
  expect(addressOf(name, 'http://localhost:9000', local, true)).toBe('http://localhost:9000'))
