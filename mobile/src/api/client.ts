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

/** The only place that calls the API, with the rules of client/src/api/client.ts. `T` is the type you expect back. */
export async function api<T>(
  path: string,
  { method = 'GET', body, signal, token: given }: RequestOptions = {},
): Promise<T> {
  const token = given === undefined ? getToken() : given
  const headers: Record<string, string> = {}
  if (token) headers.Authorization = `Bearer ${token}`
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  let response: Response
  try {
    response = await fetch(apiUrl + path, { method, headers, body: JSON.stringify(body), signal })
  } catch (error) {
    if (signal?.aborted) throw error
    throw new ApiError(0, 'The server could not be reached.')
  }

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
