/** Answers every request the same way until the next call; a function decides later, for answers that arrive late. */
export function fakeFetch(answer: Response | Error | (() => Promise<Response>)) {
  const fetch = jest.fn((_url: string, _init: RequestInit) =>
    typeof answer === 'function' ? answer()
    : answer instanceof Error ? Promise.reject(answer)
    : Promise.resolve(answer))
  globalThis.fetch = fetch as unknown as typeof globalThis.fetch
  return fetch
}

export const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
