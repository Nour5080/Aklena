import { clearToken, saveToken } from '@/auth/session'
import { fakeToken } from '@/test/fakeToken'
import { createFridge } from './store'

const sara = fakeToken({ sub: 'sara' })
const omar = fakeToken({ sub: 'omar' })

/** A small server: one list for each person. `calls` holds what it was asked, in order. */
function fakeServer(saved: Record<string, number[]>) {
  const calls: string[] = []
  const server = { calls, failSaves: 0, failLoads: 0, before: async (_call: string) => {} }
  globalThis.fetch = (async (url: string, init: RequestInit = {}) => {
    const who = new Headers(init.headers).get('Authorization')?.includes(sara) ? 'sara' : 'omar'
    const method = init.method ?? 'GET'
    const id = Number(/fridge\/(\d+)$/.exec(url)?.[1])
    const call = `${who} ${method}${id ? ` ${id}` : ''}`
    calls.push(call)
    await server.before(call)
    const mine = saved[who] ?? []
    if (method === 'GET') {
      if (server.failLoads-- > 0) return new Response('{}', { status: 500 })
      return new Response(JSON.stringify(mine), { status: 200, headers: { 'Content-Type': 'application/json' } })
    }
    if (server.failSaves-- > 0) return new Response('{}', { status: 400 })
    saved[who] = method === 'PUT' ? [...mine, id] : id ? mine.filter((x) => x !== id) : []
    return new Response(null, { status: 204 })
  }) as typeof globalThis.fetch
  return server
}

const settle = async () => { for (let i = 0; i < 60; i++) await Promise.resolve(); await new Promise((r) => setTimeout(r, 5)) }

async function openAs(token: string, who: string) {
  const fridge = createFridge()
  saveToken(token)
  fridge.open(who)
  await settle()
  return fridge
}

afterEach(clearToken)

describe('a visitor', () => {
  test('adds and removes without asking the server', () => {
    const server = fakeServer({})
    const fridge = createFridge()
    fridge.add(3); fridge.add(5); fridge.add(3); fridge.remove(3)
    expect(fridge.get()).toMatchObject({ who: null, ids: [5], ready: true })
    expect(server.calls).toEqual([])
  })

  test('their ids are gone after a login and are not sent to the account', async () => {
    const saved = { sara: [7] }
    const server = fakeServer(saved)
    const fridge = createFridge()
    fridge.add(3)
    saveToken(sara)
    fridge.open('sara')
    expect(fridge.get()).toMatchObject({ who: 'sara', ids: [], ready: false })
    await settle()
    expect(fridge.get()).toMatchObject({ ids: [7], ready: true })
    expect(server.calls).toEqual(['sara GET'])
    clearToken()
    fridge.open(null)
    expect(fridge.get().ids).toEqual([])
  })
})

describe('another person', () => {
  test('never sees the first one\'s ids, not even from a late answer', async () => {
    const server = fakeServer({ sara: [7], omar: [9] })
    let answerSara = () => {}
    server.before = (call) => (call === 'sara GET' ? new Promise((r) => { answerSara = r }) : Promise.resolve())
    const fridge = createFridge()
    saveToken(sara); fridge.open('sara')
    saveToken(omar); fridge.open('omar')
    await settle()
    answerSara()
    await settle()
    expect(fridge.get()).toMatchObject({ who: 'omar', ids: [9] })
  })

  test('does not get the saves that the first one left waiting', async () => {
    const saved: Record<string, number[]> = { sara: [], omar: [] }
    const server = fakeServer(saved)
    const fridge = await openAs(sara, 'sara')
    let answer = () => {}
    server.before = (call) => (call === 'sara PUT 1' ? new Promise((r) => { answer = r }) : Promise.resolve())
    fridge.add(1); fridge.add(2)
    await settle()
    saveToken(omar); fridge.open('omar')
    answer()
    await settle()
    expect(saved).toEqual({ sara: [1], omar: [] })
    expect(fridge.get().ids).toEqual([])
  })
})

describe('an account', () => {
  test('two quick adds show at once and reach the server in order', async () => {
    const saved = { sara: [] as number[] }
    const server = fakeServer(saved)
    const fridge = await openAs(sara, 'sara')
    fridge.add(1); fridge.add(2)
    expect(fridge.get().ids).toEqual([1, 2])
    await settle()
    expect(server.calls).toEqual(['sara GET', 'sara PUT 1', 'sara PUT 2'])
    expect(saved.sara).toEqual([1, 2])
  })

  test('a failed save loads the real list and keeps the error', async () => {
    const server = fakeServer({ sara: [7] })
    const fridge = await openAs(sara, 'sara')
    server.failSaves = 1
    fridge.add(1)
    await settle()
    expect(fridge.get()).toMatchObject({ ids: [7], failed: false, error: 'التلاجة فيها 50 مكوّن. شيل حاجة الأول.' })
  })

  test('a failed save does not hide the one after it', async () => {
    const server = fakeServer({ sara: [7] })
    const fridge = await openAs(sara, 'sara')
    server.failSaves = 1
    fridge.add(1); fridge.add(2)
    await settle()
    expect(fridge.get().ids).toEqual([7, 2])
  })

  test('a change made while the list is loading again stays', async () => {
    const saved = { sara: [7] }
    const server = fakeServer(saved)
    const fridge = await openAs(sara, 'sara')
    saved.sara = [7, 8] // on the website
    server.before = async (call) => { if (call === 'sara GET' && !fridge.get().ids.includes(1)) fridge.add(1) }
    fridge.refresh()
    await settle()
    expect(fridge.get().ids).toEqual([7, 8, 1])
  })

  test('nothing can be changed while its list is unknown; reload tries again', async () => {
    const server = fakeServer({ sara: [7] })
    server.failLoads = 1
    const fridge = await openAs(sara, 'sara')
    expect(fridge.get()).toMatchObject({ ids: [], failed: true, ready: true })
    expect(fridge.get().error).toBeTruthy()
    fridge.add(1); fridge.clear()
    fridge.reload()
    await settle()
    expect(fridge.get()).toEqual({ who: 'sara', ids: [7], ready: true, failed: false })
    expect(server.calls).toEqual(['sara GET', 'sara GET'])
  })

  test('clear empties it on the server', async () => {
    const saved = { sara: [7, 8] }
    fakeServer(saved)
    const fridge = await openAs(sara, 'sara')
    fridge.clear()
    await settle()
    expect([fridge.get().ids, saved.sara]).toEqual([[], []])
  })
})

test('the 51st ingredient is not added', () => {
  const fridge = createFridge()
  for (let id = 1; id <= 51; id++) fridge.add(id)
  expect(fridge.get().ids).toHaveLength(50)
})
