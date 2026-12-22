// Copied from client/src/api/client.ts: change both.

/** A failed request. `status` is 0 when the server could not be reached at all. */
export class ApiError extends Error {
  readonly status: number

  constructor(status: number, detail: string) {
    super(detail)
    this.status = status
  }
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
