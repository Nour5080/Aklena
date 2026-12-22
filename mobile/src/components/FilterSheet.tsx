import { useState } from 'react'
import { Modal, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import type { Filters } from '@/dishes/filters'
import { effortLabels, mealLabels, minutesLabel, regionLabels } from '@/shared/labels'
import type { Cuisine, Effort, MealTime, Region } from '@/shared/types'
import { colors, touch, type } from '@/theme'
import { Button } from './Button'
import { ChoiceChip } from './Chip'
import { Icon } from './Icon'

const timeOptions = [15, 30, 60, 120]

type Props = {
  filters: Filters
  cuisines: Cuisine[]
  /** How many dishes fit; undefined while they are loading. */
  total: number | undefined
  onChange: (changes: Partial<Filters>) => void
  onClose: () => void
}

/** The filters, over the list. Each choice counts at once, so the button only closes it. Show it only while it is open. */
export function FilterSheet({ filters, cuisines, total, onChange, onClose }: Props) {
  const insets = useSafeAreaInsets()
  const regions = (Object.keys(regionLabels) as Region[]).filter((r) => cuisines.some((c) => c.region === r))
  const countries = cuisines.filter((c) => !filters.region || c.region === filters.region)

  return (
    <Modal transparent animationType="slide" statusBarTranslucent navigationBarTranslucent onRequestClose={onClose}>
      <View style={[styles.screen, { paddingTop: insets.top + 24 }]}>
        <Pressable style={StyleSheet.absoluteFill} onPress={onClose} accessible={false} importantForAccessibility="no" />
        <View style={styles.sheet} accessibilityViewIsModal>
          <View style={styles.head}>
            <Text accessibilityRole="header" style={type.h2}>الفلاتر</Text>
            <Pressable accessibilityRole="button" accessibilityLabel="اقفل الفلاتر" onPress={onClose} style={styles.close}>
              <Icon name="close" size={24} color={colors.ink} />
            </Pressable>
          </View>
          <ScrollView contentContainerStyle={styles.body}>
            <Choices
              label="الوجبة" all="أي وجبة" value={filters.meal} onChange={(meal) => onChange({ meal })}
              options={(Object.keys(mealLabels) as MealTime[]).map((m) => [m, mealLabels[m]])}
            />
            <Choices
              label="المنطقة" all="كل المناطق" value={filters.region} onChange={(region) => onChange({ region, cuisineId: '' })}
              options={regions.map((r) => [r, regionLabels[r]])}
            />
            {/* key: another region has other countries, so they start closed again */}
            <Choices
              key={filters.region} label="البلد" all="كل البلاد" value={filters.cuisineId} onChange={(cuisineId) => onChange({ cuisineId })}
              options={countries.map((c) => [String(c.id), c.nameAr])}
            />
            <Choices
              label="الوقت" all="أي وقت" value={filters.maxMinutes} onChange={(maxMinutes) => onChange({ maxMinutes })}
              options={timeOptions.map((n) => [String(n), `لحد ${minutesLabel(n)}`])}
            />
            <Choices
              label="المجهود" all="أي مجهود" value={filters.effort} onChange={(effort) => onChange({ effort })}
              options={(Object.keys(effortLabels) as Effort[]).map((e) => [e, effortLabels[e]])}
            />
          </ScrollView>
          <View style={[styles.foot, { paddingBottom: Math.max(insets.bottom, 10) + 10 }]}>
            <Button kind="primary" label={`وريني الأطباق${total === undefined ? '' : ` (${total})`}`} onPress={onClose} />
          </View>
        </View>
      </View>
    </Modal>
  )
}

const maxChips = 8

type ChoicesProps = {
  label: string
  all: string
  value: string
  /** [value, text] */
  options: [string, string][]
  onChange: (value: string) => void
}

/** One filter as a row of chips. Too many options (the countries) stay closed behind the current choice. */
function Choices({ label, all, value, options, onChange }: ChoicesProps) {
  const [open, setOpen] = useState(options.length <= maxChips)
  const every: [string, string][] = [['', all], ...options]
  const shown = open ? every : every.filter(([v]) => v === value)
  return (
    <View style={styles.choices}>
      <Text style={type.strong}>{label}</Text>
      <View style={styles.row}>
        {shown.map(([v, text]) => <ChoiceChip key={v} label={text} selected={v === value} onPress={() => onChange(v)} />)}
        {!open && <ChoiceChip label={`اختار ${label}…`} selected={false} onPress={() => setOpen(true)} />}
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: { flex: 1, justifyContent: 'flex-end', backgroundColor: colors.shade },
  sheet: { flexShrink: 1, backgroundColor: colors.enamel, borderTopWidth: 6, borderColor: colors.rim, borderTopStartRadius: 16, borderTopEndRadius: 16 },
  head: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingStart: 20, paddingEnd: 8, paddingTop: 6 },
  close: { width: touch, height: touch, alignItems: 'center', justifyContent: 'center' },
  body: { gap: 20, paddingHorizontal: 20, paddingTop: 8, paddingBottom: 20 },
  choices: { gap: 8 },
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  foot: { paddingHorizontal: 20, paddingTop: 10, borderTopWidth: 1, borderColor: colors.line },
})
