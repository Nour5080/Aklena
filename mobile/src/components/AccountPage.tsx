import { useFocusEffect, useRouter } from 'expo-router'
import { useCallback, type ReactNode } from 'react'
import { StyleSheet, View } from 'react-native'
import { useApi } from '@/api/useApi'
import { useAuth } from '@/auth/AuthContext'
import { leaveLogin } from '@/auth/leaveLogin'
import type { DishSummary, PagedResult } from '@/shared/types'
import { Panel } from './Panel'
import { Plate } from './Plate'
import { Screen } from './Screen'

/** Login and register: the form, with two real dishes behind its top edge. The form never waits for them. */
export function AccountPage({ children }: { children: ReactNode }) {
  const { userId } = useAuth()
  const router = useRouter()
  // Closes itself once someone is logged in, and only while it is the screen in front: the answer may arrive after
  // the person went back, and two quick taps can open this screen twice.
  useFocusEffect(useCallback(() => {
    if (userId !== null) leaveLogin(router)
  }, [userId, router]))

  const dishes = useApi<PagedResult<DishSummary>>('/api/dishes?pageSize=3')
  const [first, second] = dishes.data?.items ?? []

  return (
    <Screen cloth="cotton" back>
      <View style={styles.tray} pointerEvents="none">
        {first && <View style={[styles.plate, styles.start]}><Plate url={first.imageUrl} name={first.nameAr} size="card" /></View>}
        {second && <View style={[styles.plate, styles.end]}><Plate url={second.imageUrl} name={second.nameAr} size="card" /></View>}
      </View>
      <Panel>{children}</Panel>
    </Screen>
  )
}

const styles = StyleSheet.create({
  tray: { height: 118, marginBottom: -18 },
  plate: { position: 'absolute', width: 190 },
  start: { start: -24, top: 0 },
  end: { end: -24, top: 12 },
})
