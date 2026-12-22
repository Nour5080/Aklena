import { Text } from 'react-native'
import { openLink } from '@/openLink'
import type { PhotoCredit as Credit } from '@/shared/types'
import { type } from '@/theme'
import { TextLink } from './TextLink'

/**
 * Who took the photo and its license, as the license asks. The hidden right-to-left mark (200f) keeps two English
 * names next to each other in the Arabic order.
 */
export function PhotoCredit({ credit }: { credit: Credit }) {
  return (
    <Text style={[type.hint, { fontSize: 14 }]}>
      الصورة: <TextLink label={credit.creator} onPress={() => void openLink(credit.sourceUrl)} />{'،\u200f '}
      <TextLink label={credit.license} onPress={() => void openLink(credit.licenseUrl)} /> (مقصوصة)
    </Text>
  )
}
