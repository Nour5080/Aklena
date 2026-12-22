// Copied from client/src/pages/JoinParty.tsx: change both.
import { ApiError, errorMessage, hiddenNameMessage, isHiddenNameError } from '@/shared/errors'

/** Arabic text for a failed join. The server's English detail says which 409 it is. */
export function joinError(error: unknown): string {
  if (isHiddenNameError(error)) return hiddenNameMessage
  if (error instanceof ApiError && error.status === 409) {
    if (error.message.includes('full')) return 'اللمّة كملت (20 واحد).'
    if (error.message.includes('closed')) return 'اللمّة دي خلصت.'
    if (error.message.includes('name')) return 'فيه حد في اللمّة باسم زي ده. اختار اسم تاني.'
  }
  return errorMessage(error, {
    400: 'الاسم لازم يكون من حرف لـ 30 حرف.',
    404: 'اللمّة دي مش موجودة.',
    409: 'مش هينفع تدخل اللمّة دي دلوقتي.',
  })
}
