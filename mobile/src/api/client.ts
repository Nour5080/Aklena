import { clearToken, getToken } from '@/auth/session'
import { ApiError } from '@/shared/errors'
import { apiUrl } from './config'

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  signal?: AbortSignal
  /** Use this token instead of the session one (a party guest's). Even null counts: no token at all. */
  token?: string | null
}

/**
 * How long a request may take, in milliseconds (D-109). Android has no limit of its own here, so on a bad connection
 * a screen would wait for ever. The host sleeps when nobody visits, and its first answer needs time.
 */
export const maxWait = 45_000

/** The only place that calls the API, with the rules of client/src/api/client.ts. `T` is the type you expect back. */
export async function api<T>(path: string, { signal, ...options }: RequestOptions = {}): Promise<T> {
  // Stops the request when the screen cancels it, and when it takes too long. React Native has no AbortSignal.any.
  const controller = new AbortController()
  const cancel = () => controller.abort()
  if (signal?.aborted) cancel()
  signal?.addEventListener('abort', cancel)

  let timer: ReturnType<typeof setTimeout> | undefined
  // A race, because an answer that stops halfway does not always notice the abort.
  const tooLong = new Promise<never>((_, reject) => {
    timer = setTimeout(() => {
      reject(new ApiError(0, 'The server did not answer in time.'))
      cancel()
    }, maxWait)
  })
  try {
    return await Promise.race([send<T>(path, options, controller.signal), tooLong])
  } finally {
    clearTimeout(timer)
    signal?.removeEventListener('abort', cancel)
  }
}

async function send<T>(
  path: string,
  { method = 'GET', body, token: given }: Omit<RequestOptions, 'signal'>,
  signal: AbortSignal,
): Promise<T> {
  const token = given === undefined ? getToken() : given
  const headers: Record<string, string> = {}
  if (token) headers.Authorization = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  let response: Response
  try {
    response = await fetch(apiUrl + path, { method, headers, body: JSON.stringify(body), signal })
  } catch (error) {
    if (signal.aborted) throw error
    throw new ApiError(0, 'The server could not be reached.')
  }

  // The host's own answers while our server is down or starting (D-109).
  if (response.status >= 502 && response.status <= 504) throw new ApiError(0, 'The host answered, not our server.')

  if (!response.ok) {
    // A token passed in by the caller (a guest's) never logs the user out. Neither does an old one: changing the
    // password replaced it while this request was on its way.
    if (response.status === 401 && token && given === undefined && token === getToken()) clearToken()
    const problem = await response.json().catch(() => null)
    throw new ApiError(response.status, problem?.detail ?? response.statusText)
  }

  // 204 has no body to read.
  return response.status === 204 ? (undefined as T) : response.json()
}
