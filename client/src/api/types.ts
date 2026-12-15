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
  /** Only with the fridge filter: % of the dish's non-staple ingredients you have. */
  matchPercent?: number | null
  /** Only with the fridge filter: up to 3 missing ingredients, and how many are missing in all. */
  missing?: IngredientOption[] | null
  missingCount?: number | null
}

export type DishDetails = DishSummary & {
  descriptionAr: string | null
  descriptionEn: string | null
  instructionsAr: string | null
  instructionsEn: string | null
  cuisineId: number
  region: Region
  videoUrl: string | null
  /** The logged-in user's reaction: true = like, false = dislike, null = none (always null for visitors). */
  myLiked: boolean | null
  inCart: boolean
  /** In the dish's order; empty when the admin has not added any yet. */
  ingredients: DishIngredient[]
  /** Who took the photo, when its license asks for the name. */
  photoCredit: PhotoCredit | null
}

export type PhotoCredit = { creator: string; sourceUrl: string; license: string; licenseUrl: string }

/** An ingredient line on the dish page: Arabic name and quantity when translated, else English. */
export type DishIngredient = {
  id: number
  /** The id the fridge uses (an ingredient can count as a main one). */
  mainId: number
  name: string
  nameIsArabic: boolean
  quantity: string | null
  isStaple: boolean
}

/** An ingredient in the fridge picker (always a main ingredient). */
export type IngredientOption = { id: number; name: string; nameIsArabic: boolean }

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

export type CartItem = { dishId: string; nameAr: string; imageUrl: string | null; addedAtUtc: string }

/** `undoUntilUtc` is server time. */
export type EatResult = { mealLogId: string; undoUntilUtc: string }

export type MealLogSource = 'Cart' | 'Party'
export type MealLog = { id: string; dishId: string; dishNameAr: string; imageUrl: string | null; eatenAtUtc: string; source: MealLogSource }

export type Settings = { cooldownDays: number }

export type ImportResult = { imported: number; skipped: number; failed: number; errors: string[] }

export type FillKnownResult = { filled: number; untranslated: number }

export type AddHomeDishesResult = { added: number; alreadyThere: number; photosFilled: number }

export type FillIngredientsResult = { filled: number; failed: number; errors: string[] }

export type AdminIngredient = {
  id: number
  nameAr: string | null
  nameEn: string | null
  isStaple: boolean
  /** The ingredient this one counts as, e.g. Red Onions → Onion. */
  mainIngredientId: number | null
  mainIngredientName: string | null
  /** How many dishes use it: translate the common ones first. */
  dishCount: number
}

export type AdminDishIngredient = {
  position: number
  ingredientId: number
  nameAr: string | null
  nameEn: string | null
  quantityEn: string | null
  quantityAr: string | null
}

export type ShoppingUse = { dishId: string; dishNameAr: string; ingredientName: string; quantity: string | null }

/** One line per main ingredient across the cart. `have` is always true for staples. */
export type ShoppingItem = {
  ingredientId: number
  name: string
  nameIsArabic: boolean
  isStaple: boolean
  have: boolean
  uses: ShoppingUse[]
}

export type MethodStatus = 'PendingReview' | 'Published' | 'Rejected'

/** A user's preparation method on the dish page. Only the author sees their own unpublished ones. */
export type PreparationMethod = {
  id: string
  title: string
  instructions: string
  authorName: string
  status: MethodStatus
  isMine: boolean
  createdAtUtc: string
}

export type AdminMethod = {
  id: string
  dishId: string
  dishNameAr: string
  title: string
  instructions: string
  authorId: string
  authorName: string
  status: MethodStatus
  createdAtUtc: string
  reviewedAtUtc: string | null
}

export type PartyStatus = 'Open' | 'Decided' | 'Ended'

export type PartyPreview = { hostName: string; status: PartyStatus; participantCount: number; joinLocked: boolean }

/** The guest token is null when a logged-in user joins. */
export type JoinResult = { participantId: string; guestToken: string | null; guestTokenExpiresAtUtc: string | null }

export type PartyParticipant = { id: string; name: string; isGuest: boolean; isHost: boolean }

export type PartyCartItem = {
  dishId: string
  nameAr: string
  imageUrl: string | null
  count: number
  /** Participant ids. */
  addedBy: string[]
  addedByMe: boolean
}

export type Party = {
  code: string
  status: PartyStatus
  /** Nobody new can join; everyone inside stays. */
  joinLocked: boolean
  isHost: boolean
  myParticipantId: string
  participants: PartyParticipant[]
  cart: PartyCartItem[]
  decidedDish: { dishId: string; nameAr: string; imageUrl: string | null } | null
}
