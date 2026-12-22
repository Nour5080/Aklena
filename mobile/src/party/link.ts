import type { Href } from 'expo-router'
import { webUrl } from '@/api/config'

/** 16 random bytes in base64url: the same shape that the server makes. */
const code = '[A-Za-z0-9_-]{22}'
const onlyCode = new RegExp(`^${code}$`)

/** Check a code before it goes into the address of a request. */
export const isPartyCode = (text: string) => onlyCode.test(text)

/** The link to send to others: the website's, so it also works for someone without the app. */
export const partyLink = (partyCode: string) => `${webUrl}/party/${partyCode}`

/** The screen of a party in the app. The generated types only know it as /party/[code]/index. */
export const roomLink = (partyCode: string, removed = false) => `/party/${partyCode}${removed ? '?removed=1' : ''}` as Href

/** The code in what a person pasted: our own link, a message with the link inside, or the code alone. Else null. */
export function partyCodeFrom(text: string, site: string = webUrl): string | null {
  const alone = text.trim()
  if (isPartyCode(alone)) return alone
  const ours = site.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') // in a pattern, a dot of the address would match any letter
  return new RegExp(`${ours}/party/(${code})(?![A-Za-z0-9_-])`, 'i').exec(text)?.[1] ?? null
}
