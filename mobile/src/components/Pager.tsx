import { StyleSheet, Text, View } from 'react-native'
import { type } from '@/theme'
import { Button } from './Button'

type Props = { page: number; pages: number; onChange: (page: number) => void }

export function Pager({ page, pages, onChange }: Props) {
  if (pages <= 1) return null
  return (
    <View style={styles.pager}>
      <Button label="السابق" disabled={page <= 1} onPress={() => onChange(page - 1)} />
      <Text style={type.strong}>صفحة {page} من {pages}</Text>
      <Button label="التالي" disabled={page >= pages} onPress={() => onChange(page + 1)} />
    </View>
  )
}

const styles = StyleSheet.create({
  pager: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'center', gap: 14 },
})
