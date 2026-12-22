import { useLocalSearchParams, useRouter, type Href } from 'expo-router'
import { StatusBar } from 'expo-status-bar'
import { StyleSheet, Text, useWindowDimensions, View } from 'react-native'
import { useApi } from '@/api/useApi'
import { BilingualText } from '@/components/BilingualText'
import { Button } from '@/components/Button'
import { EmptyState } from '@/components/EmptyState'
import { Ingredients } from '@/components/Ingredients'
import { ErrorMessage, Loading } from '@/components/Message'
import { MoreDishes } from '@/components/MoreDishes'
import { Panel } from '@/components/Panel'
import { PhotoCredit } from '@/components/PhotoCredit'
import { Plate } from '@/components/Plate'
import { PreparationMethods } from '@/components/PreparationMethods'
import { Screen } from '@/components/Screen'
import { Steps } from '@/components/Steps'
import { TasteButtons } from '@/components/TasteButtons'
import { TasteLine } from '@/components/TasteLine'
import { TextLink } from '@/components/TextLink'
import { Video } from '@/components/Video'
import { nameSize } from '@/fit'
import { ApiError, errorMessage } from '@/shared/errors'
import { effortLabels, minutesLabel } from '@/shared/labels'
import type { DishDetails } from '@/shared/types'
import { colors, type } from '@/theme'

/** The generated types only know the list as /dishes/index. */
const dishList = (query = '') => `/dishes${query}` as Href

const fridge: number[] = [] // comes with Task 6.7

export default function DishScreen() {
  const { id } = useLocalSearchParams<{ id: string }>()
  const router = useRouter()
  const dish = useApi<DishDetails>(`/api/dishes/${encodeURIComponent(id)}`)
  // A link with a broken id is a 400: for the reader that is the same as a dish that is not there.
  const notFound = dish.error instanceof ApiError && (dish.error.status === 404 || dish.error.status === 400)

  return (
    <Screen cloth="cobalt" back>
      <StatusBar style="light" />
      {dish.loading && <Panel><Loading /></Panel>}
      {notFound ? (
        <EmptyState title="الطبق ده مش موجود أو مابقاش منشور.">
          <Button kind="primary" label="ارجع للأطباق" onPress={() => router.dismissTo(dishList())} />
        </EmptyState>
      ) : dish.error !== undefined && <ErrorMessage onRetry={dish.reload}>{errorMessage(dish.error)}</ErrorMessage>}
      {dish.data && <Dish dish={dish.data} />}
    </Screen>
  )
}

function Dish({ dish }: { dish: DishDetails }) {
  const router = useRouter()
  const { width } = useWindowDimensions()

  return (
    <>
      {/* Its size comes from the width of the screen, so the phone's font size does not change it. */}
      <Text accessibilityRole="header" allowFontScaling={false} style={[styles.name, { fontSize: nameSize(dish.nameAr, width - 40) }]}>
        {dish.nameAr}
      </Text>
      <View style={styles.plate}><Plate url={dish.imageUrl} name={dish.nameAr} size="full" /></View>

      <View style={styles.sheet}>
        <View style={styles.about}>
          <BilingualText text={dish.nameEn} isArabic={false} style={styles.english} />
          <TasteLine dishId={dish.id} liked={dish.myLiked} />
          <View style={styles.facts}>
            <Fact name="المطبخ">
              <TextLink
                label={dish.cuisineNameAr}
                // `at`: the same cuisine again is a new list, even after the filters were changed.
                onPress={() => router.dismissTo(dishList(`?cuisineId=${dish.cuisineId}&at=${Date.now()}`))}
              />
            </Fact>
            {dish.prepMinutes !== null && <Fact name="الوقت">{minutesLabel(dish.prepMinutes)}</Fact>}
            {dish.effort && <Fact name="المجهود">{effortLabels[dish.effort]}</Fact>}
          </View>
          <TasteButtons dishId={dish.id} myLiked={dish.myLiked} inCart={dish.inCart} />
          {dish.photoCredit && <PhotoCredit credit={dish.photoCredit} />}
        </View>

        {dish.ingredients.length > 0 && <Ingredients ingredients={dish.ingredients} fridge={fridge} />}
        {(dish.descriptionAr ?? dish.descriptionEn) && (
          <BilingualText text={dish.descriptionAr ?? dish.descriptionEn ?? ''} isArabic={dish.descriptionAr !== null} />
        )}
        {(dish.instructionsAr ?? dish.instructionsEn) && (
          <View style={styles.section}>
            <Text accessibilityRole="header" style={type.h2}>طريقة العمل</Text>
            <Steps ar={dish.instructionsAr} en={dish.instructionsEn} />
          </View>
        )}
        {dish.videoUrl && (
          <View style={styles.section}>
            <Text accessibilityRole="header" style={type.h2}>الفيديو</Text>
            <Video url={dish.videoUrl} imageUrl={dish.imageUrl} dishName={dish.nameAr} />
          </View>
        )}
        <PreparationMethods dishId={dish.id} />
        <MoreDishes exceptId={dish.id} onOpen={(id) => router.push({ pathname: '/dishes/[id]', params: { id } })} />
      </View>
    </>
  )
}

function Fact({ name, children }: { name: string; children: React.ReactNode }) {
  return (
    <View>
      <Text style={type.hint}>{name}</Text>
      <Text style={styles.fact}>{children}</Text>
    </View>
  )
}

const styles = StyleSheet.create({
  name: { fontFamily: 'Lalezar', color: '#ffffff', textAlign: 'center' },
  plate: { alignSelf: 'center', width: '100%', maxWidth: 416 },
  // A white sheet over the blue cloth, as wide as the screen and down to its end.
  sheet: { flexGrow: 1, gap: 32, marginHorizontal: -20, marginBottom: -32, paddingHorizontal: 20, paddingTop: 22, paddingBottom: 40, backgroundColor: colors.enamel },
  about: { gap: 14 },
  english: { ...type.strong, color: colors.inkSoft },
  facts: { flexDirection: 'row', flexWrap: 'wrap', columnGap: 32, rowGap: 8 },
  fact: { ...type.strong, fontSize: 18 },
  section: { gap: 14 },
})
