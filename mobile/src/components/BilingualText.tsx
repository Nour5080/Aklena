import { Text, type TextStyle } from 'react-native'
import { type } from '@/theme'

/**
 * Text that may be English inside the Arabic app. Android finds the direction of the letters itself, but not the side
 * they start from: in a right to left app, "right" and "left" are swapped, so "right" means the left side.
 */
export function BilingualText({ text, isArabic, style }: { text: string; isArabic: boolean; style?: TextStyle }) {
  return <Text style={[type.body, !isArabic && { textAlign: 'right' }, style]}>{text}</Text>
}
