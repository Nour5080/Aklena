import { StyleSheet, Text, View } from 'react-native'
import { stepsOf } from '@/dishes/steps'
import { colors } from '@/theme'
import { BilingualText } from './BilingualText'

/** Cooking steps, numbered. A text in one piece stays a paragraph. English steps run from left to right. */
export function Steps({ ar, en }: { ar: string | null; en: string | null }) {
  const text = ar ?? en ?? ''
  const isArabic = ar !== null
  const steps = stepsOf(text)
  if (steps.length < 2) return <BilingualText text={text} isArabic={isArabic} />
  return (
    <View style={styles.list}>
      {steps.map((step, index) => (
        <View key={index} style={[styles.step, !isArabic && styles.english]}>
          <View style={styles.number}>
            <Text allowFontScaling={false} style={styles.digit}>{index + 1}</Text>
          </View>
          <BilingualText text={step} isArabic={isArabic} style={styles.text} />
        </View>
      ))}
    </View>
  )
}

const styles = StyleSheet.create({
  list: { gap: 20 },
  step: { flexDirection: 'row', gap: 14 },
  english: { flexDirection: 'row-reverse' },
  number: { width: 48, height: 48, alignItems: 'center', justifyContent: 'center', borderWidth: 4, borderColor: colors.rim, borderRadius: 24 },
  digit: { fontFamily: 'Lalezar', fontSize: 24, color: colors.rim },
  text: { flex: 1, paddingTop: 10 },
})
