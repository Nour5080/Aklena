import { json } from '@/test/fakeFetch'
import { pickDish } from './pickDish'

/** The server answers with these dishes, one after the other. Returns what was sent in `skip`, for each request. */
function fakeServer(...answers: string[]) {
  const skipped: string[][] = []
  globalThis.fetch = (async (url: string) => {
    skipped.push(new URL(url).searchParams.getAll('skip'))
    return json(200, { id: answers[skipped.length - 1] })
  }) as typeof globalThis.fetch
  return skipped
}

test('remembers the last 5, newest first', async () => {
  const skipped = fakeServer('1', '2', '3', '4', '5', '6', '7')
  for (let i = 0; i < 7; i++) await pickDish('sara')
  expect(skipped[0]).toEqual([])
  expect(skipped[2]).toEqual(['2', '1'])
  expect(skipped[6]).toEqual(['6', '5', '4', '3', '2'])
})

test('forgets them for another person', async () => {
  const skipped = fakeServer('1', '2')
  await pickDish('omar')
  await pickDish('mona')
  expect(skipped).toEqual([[], []])
})

test('skips the dish on the screen too, once', async () => {
  const skipped = fakeServer('1', '2')
  await pickDish('ali', undefined, '9')
  await pickDish('ali', undefined, '1')
  expect(skipped).toEqual([['9'], ['1']])
})

test('sends the filters', async () => {
  let asked = ''
  globalThis.fetch = (async (url: string) => { asked = url; return json(200, { id: '1' }) }) as typeof globalThis.fetch
  await pickDish('nada', new URLSearchParams({ region: 'Asian' }))
  expect(asked).toMatch(/\/api\/dishes\/pick\?region=Asian$/)
})
