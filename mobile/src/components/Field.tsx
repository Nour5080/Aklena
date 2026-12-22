import { useState, type ComponentProps, type ComponentRef } from 'react'
import { StyleSheet, Text, TextInput, View } from 'react-native'
import { colors, touch, type } from '@/theme'

/** For a `ref` that moves the keyboard to this box. */
export type Box = ComponentRef<typeof TextInput>

type Props = Omit<ComponentProps<typeof TextInput>, 'style'> & { label: string }

/** A text box with its name above it. */
export function Field({ label, onFocus, onBlur, ...input }: Props) {
  const [focused, setFocused] = useState(false)
  return (
    <View style={styles.field}>
      {/* The box carries the name for screen readers, so they do not say it twice. */}
      <Text style={type.strong} accessible={false} importantForAccessibility="no">{label}</Text>
      <TextInput
        accessibilityLabel={label} placeholderTextColor={colors.inkSoft} cursorColor={colors.rim} selectionColor={colors.line}
        {...input}
        onFocus={(e) => { setFocused(true); onFocus?.(e) }}
        onBlur={(e) => { setFocused(false); onBlur?.(e) }}
        style={[styles.input, focused && styles.focused, input.multiline && styles.long]}
      />
    </View>
  )
}

const styles = StyleSheet.create({
  field: { gap: 6 },
  input: {
    ...type.body, minHeight: touch, paddingHorizontal: 14, paddingVertical: 8,
    backgroundColor: colors.enamel, borderWidth: 2, borderColor: colors.field, borderRadius: 8,
  },
  focused: { borderColor: colors.rim },
  long: { minHeight: 144, textAlignVertical: 'top' },
})
