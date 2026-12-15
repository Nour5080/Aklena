/** An ingredient name; English names keep their own direction inside the Arabic page. */
export function IngredientLabel({ name, isArabic }: { name: string; isArabic: boolean }) {
  return isArabic ? <>{name}</> : <bdi lang="en" dir="ltr">{name}</bdi>
}
