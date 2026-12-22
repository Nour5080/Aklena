import type { AppStateStatus } from 'react-native'
import { ApiError } from '@/shared/errors'
import { watchParty, type Connection } from './watchParty'

/** A connection that writes down what is asked of it. */
class FakeConnection implements Connection {
  calls: string[] = []
  stopped = false
  private changed = () => {}
  private closed: () => void = () => {}
  constructor(readonly token: string, private readonly startFails: boolean, private readonly watchFails: boolean) {}
  on(_: string, action: () => void) { this.changed = action }
  onclose(action: () => void) { this.closed = action }
  async start() { if (this.startFails) throw new Error('no network') }
  async invoke<T>(name: string, ...args: unknown[]) {
    this.calls.push([name, ...args].join(' '))
    if (this.watchFails) throw new Error('refused')
    return undefined as T
  }
  async stop() { this.stopped = true; this.closed() }
  say() { this.changed() }
  drop() { this.closed() }
}

function setUp() {
  const made: FakeConnection[] = []
  const next = { startFails: false, watchFails: false }
  let tell: (state: AppStateStatus) => void = () => {}
  const removeListener = jest.fn()
  let tokens = 0
  const hubToken = jest.fn(async () => `token-${++tokens}`)
  const onChanged = jest.fn()
  const stop = watchParty({
    code: 'the-code', hubToken, onChanged,
    connect: (token) => {
      const connection = new FakeConnection(token, next.startFails, next.watchFails)
      made.push(connection)
      return connection
    },
    appState: {
      currentState: 'active',
      addEventListener: (_, listener) => { tell = listener; return { remove: removeListener } },
    },
  })
  return { made, next, hubToken, onChanged, stop, removeListener, app: (state: AppStateStatus) => tell(state) }
}

const settle = (ms = 0) => jest.advanceTimersByTimeAsync(ms)

beforeEach(() => jest.useFakeTimers())
afterEach(() => jest.useRealTimers())

test('Watch is called once per connection, and then the party is loaded: something may have changed before it', async () => {
  const { made, onChanged } = setUp()
  await settle(60_000)
  expect(made.map((c) => c.calls)).toEqual([['Watch the-code']])
  expect(onChanged).toHaveBeenCalledTimes(1)
})

test('a change on the server loads the party again', async () => {
  const { made, onChanged } = setUp()
  await settle()
  onChanged.mockClear()
  made[0].say()
  expect(onChanged).toHaveBeenCalledTimes(1)
})

test('a dropped connection is replaced, with a new hub token and one Watch', async () => {
  const { made } = setUp()
  await settle()
  made[0].drop()
  await settle(1000)
  expect(made.map((c) => c.token)).toEqual(['token-1', 'token-2'])
  expect(made[1].calls).toEqual(['Watch the-code'])
})

test('without a network it tries again, later each time, until it works', async () => {
  const { made, next, onChanged } = setUp()
  next.startFails = true
  await settle(7_000) // after 1, 2 and 4 seconds
  expect(made).toHaveLength(4)
  expect(onChanged).not.toHaveBeenCalled()
  await settle(600_000)
  const tries = made.length
  await settle(60_000)
  expect(made.length - tries).toBe(2) // never further apart than 30 seconds
  next.startFails = false
  await settle(30_000)
  expect(onChanged).toHaveBeenCalledTimes(1)
})

test('when Watch fails, that connection is closed and another one is tried', async () => {
  const { made, next } = setUp()
  next.watchFails = true
  await settle()
  expect(made[0].stopped).toBe(true)
  next.watchFails = false
  await settle(1000)
  expect(made).toHaveLength(2)
  expect(made[1].stopped).toBe(false)
})

test.each([401, 403, 404])('a hub token refused with %i loads the party and does not try again', async (status) => {
  const { made, hubToken, onChanged } = setUp()
  hubToken.mockRejectedValue(new ApiError(status, 'no'))
  await settle()
  made[0]?.drop()
  await settle(120_000)
  expect(hubToken).toHaveBeenCalledTimes(2)
  expect(onChanged).toHaveBeenCalledTimes(2) // the first connection, then the refusal
})

test('in the background there is no connection; coming back loads the party at once and opens a new one', async () => {
  const { made, onChanged, app } = setUp()
  await settle()
  app('background')
  expect(made[0].stopped).toBe(true)
  await settle(120_000)
  expect(made).toHaveLength(1)
  onChanged.mockClear()
  app('active')
  expect(onChanged).toHaveBeenCalledTimes(1)
  await settle()
  expect(made.map((c) => c.calls)).toEqual([['Watch the-code'], ['Watch the-code']])
})

test('"active" twice does not open a second connection', async () => {
  const { made, app } = setUp()
  await settle()
  app('active')
  await settle(1000)
  expect(made).toHaveLength(1)
})

test('leaving the screen stops the connection for good', async () => {
  const { made, stop, onChanged, removeListener } = setUp()
  await settle()
  onChanged.mockClear()
  stop()
  made[0].say()
  await settle(120_000)
  expect(made).toHaveLength(1)
  expect(made[0].stopped).toBe(true)
  expect(removeListener).toHaveBeenCalled()
  expect(onChanged).not.toHaveBeenCalled()
})

test('leaving while the hub token is on its way opens nothing', async () => {
  const { made, stop } = setUp()
  stop()
  await settle(120_000)
  expect(made).toHaveLength(0)
})
