import { Modal, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { colors, type } from '@/theme'
import { Button } from './Button'

type Props = { title: string; text: string; safeLabel: string; actLabel: string; onClose: () => void; onAct: () => void }

/**
 * Asks before something that cannot be taken back. Show it only while it should be open.
 * The safe button comes first. Android's back button and a touch outside are the same as the safe button.
 */
export function ConfirmDialog({ title, text, safeLabel, actLabel, onClose, onAct }: Props) {
  const insets = useSafeAreaInsets()
  return (
    <Modal transparent animationType="fade" statusBarTranslucent navigationBarTranslucent onRequestClose={onClose}>
      <View style={[styles.screen, { paddingTop: insets.top + 16, paddingBottom: insets.bottom + 16 }]}>
        <Pressable style={StyleSheet.absoluteFill} onPress={onClose} accessible={false} importantForAccessibility="no" />
        {/* It scrolls when a large font does not fit the screen. */}
        <ScrollView style={styles.box} contentContainerStyle={styles.body} accessibilityViewIsModal>
          <Text accessibilityRole="header" style={type.h2}>{title}</Text>
          <Text style={type.body}>{text}</Text>
          <Button kind="primary" label={safeLabel} onPress={onClose} />
          <Button kind="danger" label={actLabel} onPress={() => { onClose(); onAct() }} />
        </ScrollView>
      </View>
    </Modal>
  )
}

const styles = StyleSheet.create({
  screen: { flex: 1, justifyContent: 'center', paddingHorizontal: 20, backgroundColor: colors.shade },
  box: {
    flexGrow: 0, width: '100%', maxWidth: 464, alignSelf: 'center',
    backgroundColor: colors.enamel, borderTopWidth: 6, borderColor: colors.rim, borderRadius: 16,
  },
  body: { gap: 16, paddingHorizontal: 22, paddingVertical: 24 },
})
