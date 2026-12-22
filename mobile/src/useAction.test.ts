import { oneAtATime } from './useAction'

test('run_twiceAtOnce_sendsOneRequest', async () => {
  let finish = () => {}
  const request = jest.fn(() => new Promise<void>((resolve) => { finish = resolve }))
  const run = oneAtATime()

  const first = run(request)
  await run(request)
  expect(request).toHaveBeenCalledTimes(1)

  finish()
  await first
  void run(request)
  expect(request).toHaveBeenCalledTimes(2)
})

test('a request that failed does not block the next one', async () => {
  const run = oneAtATime()
  await expect(run(() => Promise.reject(new Error('x')))).rejects.toThrow('x')
  const next = jest.fn(() => Promise.resolve())
  await run(next)
  expect(next).toHaveBeenCalled()
})
