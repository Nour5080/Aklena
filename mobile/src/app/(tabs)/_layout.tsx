import { Tabs } from 'expo-router'
import { StyleSheet, Text } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useCart } from '@/cart/CartContext'
import { Icon, type IconName } from '@/components/Icon'
import { colors, type } from '@/theme'

/** Right to left on the screen: the first one is at the right. */
const tabs: { name: string; title: string; icon: IconName }[] = [
  { name: 'index', title: 'الرئيسية', icon: 'home' },
  { name: 'dishes', title: 'الأطباق', icon: 'dishes' },
  { name: 'party', title: 'اللمّة', icon: 'party' },
  { name: 'cart', title: 'السلة', icon: 'cart' },
  { name: 'account', title: 'حسابي', icon: 'account' },
]

export default function TabsLayout() {
  // Some phones say 0 while their navigation line still lies over the bottom of the screen.
  const { ids } = useCart()
  const bottom = Math.max(useSafeAreaInsets().bottom, 10)
  return (
    <Tabs
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: colors.rim,
        tabBarInactiveTintColor: colors.inkSoft,
        tabBarStyle: [styles.bar, { height: 54 + bottom, paddingBottom: bottom }],
        tabBarHideOnKeyboard: true,
      }}
    >
      {tabs.map(({ name, title, icon }) => (
        <Tabs.Screen
          key={name} name={name}
          options={{
            title,
            tabBarBadge: name === 'cart' && ids.length > 0 ? ids.length : undefined,
            tabBarBadgeStyle: styles.badge,
            tabBarIcon: ({ color }) => <Icon name={icon} size={24} color={String(color)} />,
            // Five names share the width of the phone, so they grow less than the rest of the text.
            tabBarLabel: ({ color }) => (
              <Text numberOfLines={1} maxFontSizeMultiplier={1.2} style={[styles.label, { color }]}>{title}</Text>
            ),
          }}
        />
      ))}
    </Tabs>
  )
}

const styles = StyleSheet.create({
  bar: { backgroundColor: colors.enamel, borderTopWidth: 1, borderColor: colors.line },
  badge: { backgroundColor: colors.tomato, color: '#ffffff' },
  label: { ...type.strong, fontSize: 12 },
})
