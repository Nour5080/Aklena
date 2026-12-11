import type { DishStatus, Effort, Region } from './api/types'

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

export function minutesLabel(minutes: number): string {
  if (minutes === 1) return 'دقيقة'
  if (minutes === 2) return 'دقيقتين'
  return minutes <= 10 ? `${minutes} دقايق` : `${minutes} دقيقة`
}
