import { Link, useParams } from 'react-router-dom'
import { errorMessage } from '../api/client'
import type { DishDetails as Dish } from '../api/types'
import { useApi } from '../api/useApi'
import { DishImage } from '../components/DishImage'
import { IngredientLabel } from '../components/FridgePicker'
import { ErrorMessage, Loading } from '../components/Message'
import { PreparationMethods } from '../components/PreparationMethods'
import { TasteButtons } from '../components/TasteButtons'
import { loadFridge } from '../fridge'
import { effortLabels, minutesLabel } from '../labels'
import { youtubeId } from '../youtube'

export function DishDetails() {
  const { id } = useParams()
  const { data: dish, error, loading, reload } = useApi<Dish>(`/api/dishes/${id}`)

  if (loading) return <Loading />
  if (!dish) {
    return (
      <ErrorMessage onRetry={reload}>
        {errorMessage(error, { 404: 'الطبق ده مش موجود أو مابقاش منشور.' })}
      </ErrorMessage>
    )
  }

  const fridge = loadFridge() // small, so reading it on each render is fine
  const videoId = dish.videoUrl && youtubeId(dish.videoUrl)

  return (
    <article className="dish">
      <header className="dish-head">
        <DishImage url={dish.imageUrl} name={dish.nameAr} />
        <div>
          <h1>{dish.nameAr}</h1>
          <p className="dish-name-en" lang="en" dir="ltr">{dish.nameEn}</p>
          <dl className="facts">
            <div>
              <dt>المطبخ</dt>
              <dd><Link to={`/?cuisineId=${dish.cuisineId}`}>{dish.cuisineNameAr}</Link></dd>
            </div>
            {dish.prepMinutes && <div><dt>الوقت</dt><dd>{minutesLabel(dish.prepMinutes)}</dd></div>}
            {dish.effort && <div><dt>المجهود</dt><dd>{effortLabels[dish.effort]}</dd></div>}
          </dl>
          <BilingualText ar={dish.descriptionAr} en={dish.descriptionEn} />
          <TasteButtons dishId={dish.id} myLiked={dish.myLiked} inCart={dish.inCart} />
        </div>
      </header>

      {dish.ingredients.length > 0 && (
        <section>
          <h2>المكونات</h2>
          <ul className="ingredient-list">
            {/* By position: the same ingredient may be listed twice. */}
            {dish.ingredients.map((i, index) => (
              <li key={index}>
                <IngredientLabel name={i.name} isArabic={i.nameIsArabic} />
                {i.quantity && <span className="item-meta">{i.quantity}</span>}
                {(fridge.includes(i.mainId) || fridge.includes(i.id)) && <span className="badge badge-have">عندي ✓</span>}
                {i.isStaple && <span className="badge">أساسي</span>}
              </li>
            ))}
          </ul>
        </section>
      )}

      {(dish.instructionsAr ?? dish.instructionsEn) && (
        <section>
          <h2>طريقة العمل</h2>
          <BilingualText ar={dish.instructionsAr} en={dish.instructionsEn} />
        </section>
      )}

      {dish.videoUrl && (
        <section>
          <h2>الفيديو</h2>
          {videoId ? (
            <iframe
              className="video"
              src={`https://www.youtube-nocookie.com/embed/${videoId}`}
              title={`فيديو تحضير ${dish.nameAr}`}
              loading="lazy"
              referrerPolicy="strict-origin-when-cross-origin"
              allowFullScreen
            />
          ) : (
            <a href={dish.videoUrl} target="_blank" rel="noreferrer">افتح الفيديو على YouTube</a>
          )}
        </section>
      )}

      <PreparationMethods dishId={dish.id} />
    </article>
  )
}

/** Arabic when we have it, otherwise the English text in its own direction. */
function BilingualText({ ar, en }: { ar: string | null; en: string | null }) {
  if (ar) return <p className="long-text">{ar}</p>
  if (en) return <p className="long-text" lang="en" dir="ltr">{en}</p>
  return null
}
