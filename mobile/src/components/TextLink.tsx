import { Text, type TextStyle } from 'react-native'

/** A link inside a line of text. */
export function TextLink({ label, onPress, style }: { label: string; onPress: () => void; style?: TextStyle }) {
  return <Text accessibilityRole="link" onPress={onPress} style={[{ textDecorationLine: 'underline' }, style]}>{label}</Text>
}
