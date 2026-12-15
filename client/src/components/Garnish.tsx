import type { DishIngredient } from '../api/types'

// Arabic ingredient name → its picture on TheMealDB. Only ingredients that look good lying next to a plate.
const pictures: Record<string, string> = {
  'بصل': 'Onion',
  'ثوم': 'Garlic',
  'توم': 'Garlic',
  'فص ثوم': 'Garlic',
  'طماطم': 'Tomatoes',
  'ليمون': 'Lemon',
  'بقدونس': 'Parsley',
  'كزبرة': 'Coriander',
  'كزبرة خضرا': 'Coriander',
  'خيار': 'Cucumber',
  'فلفل حار': 'Chilli',
  'باذنجان': 'Aubergine',
  'جزر': 'Carrots',
  'بطاطس': 'Potatoes',
  'فلفل أحمر': 'Red%20Pepper',
}

/** Up to four of the dish's own ingredients around the plate. Decoration: the page lists them in text too. */
export function Garnish({ ingredients }: { ingredients: DishIngredient[] }) {
  const files = [...new Set(ingredients.map((i) => pictures[i.name]).filter(Boolean))].slice(0, 4)

  return (
    <div className="garnish" aria-hidden="true">
      {files.map((file) => (
        <img
          key={file} alt="" src={`https://www.themealdb.com/images/ingredients/${file}-medium.png`}
          onError={(e) => { e.currentTarget.hidden = true }}
        />
      ))}
    </div>
  )
}
