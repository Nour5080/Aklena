// Copied from client/src/pages/JoinParty.tsx, PartyRoom.tsx and client/src/party.ts: change both.
import { ApiError, errorMessage, hiddenNameMessage, isHiddenNameError } from '@/shared/errors'
import type { PartyParticipant } from '@/shared/types'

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

/** What a person sees when the server does not know them in this party. */
const notInParty = 'مش قادرين نتأكد إنك في اللمّة. ادخلها تاني.'

/** Texts for a failed write to the party cart (the same for the room and the dish screens). */
export const cartErrors: Record<number, string> = {
  400: 'سلة اللمّة وصلت 30 طبق.',
  401: notInParty,
  403: 'مش مسموح لك بده.',
  404: 'الطبق ده مش موجود.',
  409: 'اللمّة خلصت.',
}

/** Removing your own pick: a 404 means it was already gone. */
export const removeMineErrors: Record<number, string> = { ...cartErrors, 404: 'اختيارك ده اتشال قبل كده.' }

/** What only the host can do. */
export const hostErrors: Record<number, string> = {
  400: 'الطبق ده مش في سلة اللمّة.',
  401: notInParty,
  403: 'ده لصاحب اللمّة بس.',
  404: 'الشخص ده مش في اللمّة خلاص.',
  409: 'اللمّة خلصت.',
}

/** A name in a sentence. A guest can write any name, so it always says that they are a guest. */
export const nameOf = (person: PartyParticipant) => (person.isGuest ? `${person.name} (ضيف)` : person.name)
