import { getToken } from '../auth/session'

export const baseUrl = import.meta.env.VITE_API_URL ?? 'http://localhost:5095'

/** A failed request. `status` is 0 when the server could not be reached at all. */
export class ApiError extends Error {
  readonly status: number

  constructor(status: number, detail: string) {
    super(detail)
    this.status = status
  }
}

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  signal?: AbortSignal
  /** Use this token instead of the session one (a party guest's). Even null counts: no token at all. */
  token?: string | null
}

let onUnauthorized = () => {}

/** AuthProvider uses this to log the user out when the server rejects the token. */
export function setUnauthorizedHandler(handler: () => void) {
  onUnauthorized = handler
}

/** The only place that calls the API. `T` is the type you expect back. */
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
    response = await fetch(baseUrl + path, { method, headers, body: JSON.stringify(body), signal })
  } catch (error) {
    if (signal?.aborted) throw error
    throw new ApiError(0, 'The server could not be reached.')
  }

  if (!response.ok) {
    // A token passed in by the caller (a guest's) never logs the user out. Neither does an old one: changing the
    // password replaced it while this request was on its way.
    if (response.status === 401 && token && given === undefined && token === getToken()) onUnauthorized()
    const problem = await response.json().catch(() => null)
    throw new ApiError(response.status, problem?.detail ?? response.statusText)
  }

  // 204 has no body to read.
  return response.status === 204 ? (undefined as T) : response.json()
}

const defaultMessages: Record<number, string> = {
  0: 'مش قادرين نوصل للسيرفر. اتأكد إنه شغال وجرّب تاني.',
  400: 'فيه بيانات مش مظبوطة. راجعها وجرّب تاني.',
  401: 'لازم تسجّل دخولك الأول.',
  403: 'الصفحة دي للأدمن بس.',
  404: 'مالقيناش اللي بتدوّر عليه.',
  429: 'طلبات كتير ورا بعض. استنى دقيقة وجرّب تاني.',
  502: 'موقع TheMealDB مش بيرد دلوقتي. جرّب كمان شوية.',
}

/** A name with characters nobody can see: it usually comes from pasting. */
export const isHiddenNameError = (error: unknown) =>
  error instanceof ApiError && error.status === 400 && error.message.includes('visible characters')

export const hiddenNameMessage = 'الاسم فيه حروف مخفية. امسحه واكتبه بإيدك.'

/** Arabic text for an error. A page can replace the text for a status that means something special there. */
export function errorMessage(error: unknown, special: Record<number, string> = {}): string {
  const status = error instanceof ApiError ? error.status : -1
  return special[status] ?? defaultMessages[status] ?? 'حصلت مشكلة عندنا. جرّب تاني.'
}
