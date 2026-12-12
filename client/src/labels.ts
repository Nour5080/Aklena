import type { DishStatus, Effort, MealLogSource, MethodStatus, Region } from './api/types'

export const regionLabels: Record<Region, string> = {
  MiddleEastern: 'شرق أوسطي',
  African: 'أفريقي',
  Asian: 'آسيوي',
  European: 'أوروبي',
  American: 'أمريكي',
  LatinAmerican: 'لاتيني',
  Other: 'مناطق تانية',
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
  Party: 'من الحفلة',
}

/** Date and time in Arabic digits, in the browser's time zone. */
export const dateTimeLabel = (utc: string) =>
  new Intl.DateTimeFormat('ar-EG', { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(utc))

export function minutesLabel(minutes: number): string {
  if (minutes === 1) return 'دقيقة'
  if (minutes === 2) return 'دقيقتين'
  return minutes <= 10 ? `${minutes} دقايق` : `${minutes} دقيقة`
}
