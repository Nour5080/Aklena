// Copied from client/src/labels.ts: change both.
import type { DishStatus, Effort, MealLogSource, MealTime, MethodStatus, Region } from './types'

export const regionLabels: Record<Region, string> = {
  MiddleEastern: 'شرق أوسطي',
  African: 'أفريقي',
  Asian: 'آسيوي',
  European: 'أوروبي',
  American: 'أمريكي',
  LatinAmerican: 'لاتيني',
  Other: 'مناطق تانية',
}

export const mealLabels: Record<MealTime, string> = {
  Breakfast: 'فطار',
  Lunch: 'غدا',
  Dinner: 'عشا',
}

export const effortLabels: Record<Effort, string> = {
  Quick: 'سريعة',
  Normal: 'عادية',
  Feast: 'عزومة',
}

export const statusLabels: Record<DishStatus, string> = {
  PendingReview: 'مستني مراجعة',
  Published: 'منشور',
  Rejected: 'مرفوض',
}

export const methodStatusLabels: Record<MethodStatus, string> = {
  PendingReview: 'مستنية مراجعة',
  Published: 'منشورة',
  Rejected: 'مرفوضة',
}

export const mealSourceLabels: Record<MealLogSource, string> = {
  Cart: 'من السلة',
  Party: 'من اللمّة',
}

/** Date and time in Arabic digits, in the browser's time zone. */
export const dateTimeLabel = (utc: string) =>
  new Intl.DateTimeFormat('ar-EG', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(utc))

/** Arabic counts: 1 and 2 have their own words, 3 to 10 take the plural, 11 and up the singular again. */
function count(n: number, one: string, two: string, few: string, many: string): string {
  if (n === 1) return one
  if (n === 2) return two
  return n >= 3 && n <= 10 ? `${n} ${few}` : `${n} ${many}`
}

export const minutesLabel = (n: number) => count(n, 'دقيقة', 'دقيقتين', 'دقايق', 'دقيقة')
const daysLabel = (n: number) => count(n, 'يوم', 'يومين', 'أيام', 'يوم')
const ingredientsLabel = (n: number) => count(n, 'مكوّن واحد', 'مكوّنين', 'مكونات', 'مكوّن')

/** "مصر، 60 دقيقة، عادية": only the parts we know. */
export function factsLine(dish: { cuisineNameAr: string; prepMinutes: number | null; effort: Effort | null }): string {
  return [dish.cuisineNameAr, dish.prepMinutes && minutesLabel(dish.prepMinutes), dish.effort && effortLabels[dish.effort]]
    .filter(Boolean)
    .join('، ')
}

/** "عندك 5 من 8 مكونات". With an empty fridge there is nothing to compare, so only the number. */
export function needsLine(needs: { have: boolean }[], fridgeIsEmpty: boolean): string {
  const have = needs.filter((n) => n.have).length
  if (fridgeIsEmpty) return `محتاج ${ingredientsLabel(needs.length)}`
  if (have === needs.length) return 'عندك كل المكونات'
  return `عندك ${have} من ${ingredientsLabel(needs.length)}`
}

/** "بتحبه، وآخر مرة أكلته من 9 أيام.": only what the user told us. Null when they told us nothing. */
export function tasteLine(liked: boolean | null, lastEatenUtc: string | undefined): string | null {
  const opinion = liked === null ? null : liked ? 'بتحبه' : 'مش بتحبه'
  const eaten = lastEatenUtc && `آخر مرة أكلته ${daysAgo(new Date(lastEatenUtc))}`
  if (!opinion && !eaten) return null
  return `${[opinion, eaten].filter(Boolean).join('، و')}.`
}

function daysAgo(date: Date): string {
  const midnight = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime()
  const days = Math.round((midnight(new Date()) - midnight(date)) / 86_400_000)
  if (days <= 0) return 'النهارده'
  return days === 1 ? 'إمبارح' : `من ${daysLabel(days)}`
}
