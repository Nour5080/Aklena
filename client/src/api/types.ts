// These match the DTOs the API returns.

export type Region = 'MiddleEastern' | 'Asian' | 'European' | 'African' | 'American' | 'LatinAmerican' | 'Other'
export type Effort = 'Quick' | 'Normal' | 'Feast'
export type DishStatus = 'PendingReview' | 'Published' | 'Rejected'

export type PagedResult<T> = { items: T[]; page: number; pageSize: number; totalCount: number }

export type Cuisine = { id: number; nameAr: string; nameEn: string; region: Region }

export type DishSummary = {
  id: string
  nameAr: string
  nameEn: string
  cuisineNameAr: string
  imageUrl: string | null
  prepMinutes: number | null
  effort: Effort | null
}

export type DishDetails = DishSummary & {
  descriptionAr: string | null
  descriptionEn: string | null
  instructionsAr: string | null
  instructionsEn: string | null
  cuisineId: number
  region: Region
  videoUrl: string | null
}

export type AdminDish = {
  id: string
  nameAr: string | null
  nameEn: string
  descriptionAr: string | null
  descriptionEn: string | null
  instructionsAr: string | null
  instructionsEn: string | null
  cuisineId: number
  cuisineNameAr: string
  videoUrl: string | null
  imageUrl: string | null
  prepMinutes: number | null
  effort: Effort | null
  status: DishStatus
  source: 'TheMealDb' | 'Admin'
  createdAtUtc: string
  publishedAtUtc: string | null
}

export type ImportResult = { imported: number; skipped: number; failed: number; errors: string[] }
