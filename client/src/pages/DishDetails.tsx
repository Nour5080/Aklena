import { Link, useParams } from 'react-router-dom'
import { ApiError, errorMessage } from '../api/client'
import type { DishDetails as Dish } from '../api/types'
import { useApi } from '../api/useApi'
import { useAuth } from '../auth/AuthContext'
import { DishImage } from '../components/DishImage'
import { EmptyState } from '../components/EmptyState'
import { Garnish } from '../components/Garnish'
import { IngredientLabel } from '../components/IngredientLabel'
import { IngredientRing } from '../components/IngredientRing'
import { ErrorMessage, Loading } from '../components/Message'
import { MoreDishes } from '../components/MoreDishes'
import { PartyPickButton } from '../components/PartyPickButton'
import { PreparationMethods } from '../components/PreparationMethods'
import { Steps } from '../components/Steps'
import { TasteButtons } from '../components/TasteButtons'
import { TasteLine } from '../components/TasteLine'
import { Video } from '../components/Video'
import { nameFit } from '../fit'
import { needsOf } from '../fridge'
import { useFridge } from '../fridgeContext'
import { effortLabels, minutesLabel, needsLine } from '../labels'
import { usePartyPick } from '../partyPick'

export function DishDetails() {
  const { id = '' } = useParams()
  const party = usePartyPick()
  const base = party ? `/party/${party.code}/dishes` : '/dishes'
  const { data: dish, error, loading, reload } = useApi<Dish>(`/api/dishes/${id}`)

  if (loading) return <div className="dish-hero dish-hero-empty"><Loading /></div>
  if (!dish) {
    const notFound = error instanceof ApiError && error.status === 404
    return (
      <div className="dish-hero dish-hero-empty">
        {notFound ? (
          <EmptyState title="الطبق ده مش موجود أو مابقاش منشور.">
            <Link to={base} className="button primary">ارجع للأطباق</Link>
          </EmptyState>
        ) : <div className="wrap"><ErrorMessage onRetry={reload}>{errorMessage(error)}</ErrorMessage></div>}
      </div>
    )
  }

  // key: each dish is a new page, so nothing clicked or typed stays from the previous one.
  return <DishPage key={dish.id} dish={dish} />
}

function DishPage({ dish }: { dish: Dish }) {
  const { role } = useAuth()
  const party = usePartyPick() // null outside a party
  const base = party ? `/party/${party.code}/dishes` : '/dishes'
  const guestInParty = party !== null && role === null // no account buttons, and no lines asking to log in
  const { ids: fridge } = useFridge() // empty until it is loaded, so nothing is marked as missing
  const fridgeIsEmpty = fridge.length === 0
  const needs = needsOf(dish.ingredients, fridge)

  return (
    <article className="dish">
      <section className="dish-hero">
        <h1 className="dish-name" style={nameFit(dish.nameAr)}><span>{dish.nameAr}</span></h1>
        <div className="dish-plate">
          <Garnish ingredients={dish.ingredients} />
          <DishImage url={dish.imageUrl} name={dish.nameAr} first />
        </div>
        <div className="dish-about">
          <p className="dish-name-en" lang="en" dir="ltr">{dish.nameEn}</p>
          {!guestInParty && <TasteLine dishId={dish.id} liked={dish.myLiked} />}
          <dl className="facts">
            <div>
              <dt>المطبخ</dt>
              <dd><Link to={`${base}?cuisineId=${dish.cuisineId}`}>{dish.cuisineNameAr}</Link></dd>
            </div>
            {dish.prepMinutes && <div><dt>الوقت</dt><dd>{minutesLabel(dish.prepMinutes)}</dd></div>}
            {dish.effort && <div><dt>المجهود</dt><dd>{effortLabels[dish.effort]}</dd></div>}
          </dl>
          {!guestInParty && <TasteButtons dishId={dish.id} myLiked={dish.myLiked} inCart={dish.inCart} />}
          <PartyPickButton dishId={dish.id} nameAr={dish.nameAr} className="party-pick" addClass="hot" />
          {dish.photoCredit && (
            <p className="photo-credit">
              الصورة: <a href={dish.photoCredit.sourceUrl} target="_blank" rel="noreferrer"><bdi>{dish.photoCredit.creator}</bdi></a>،{' '}
              <a href={dish.photoCredit.licenseUrl} target="_blank" rel="noreferrer"><bdi>{dish.photoCredit.license}</bdi></a> (مقصوصة)
            </p>
          )}
        </div>
      </section>

      <div className="wrap dish-body">
        {dish.ingredients.length > 0 && (
          <section className="dish-needs">
            <h2>{needs.length > 0 ? needsLine(needs, fridgeIsEmpty) : 'المكونات'}</h2>
            {/* With an empty fridge nothing is marked as missing. */}
            <IngredientRing
              needs={needs.map((n) => ({ ...n, have: n.have || fridgeIsEmpty }))}
              url={dish.imageUrl} name={dish.nameAr}
            />
            <ul className="ingredient-list">
              {/* By position: the same ingredient may be listed twice. */}
              {dish.ingredients.map((i, index) => {
                const have = fridge.includes(i.mainId) || fridge.includes(i.id)
                const missing = !fridgeIsEmpty && !i.isStaple && !have
                return (
                  <li key={index} className={missing ? 'is-missing' : undefined}>
                    <strong><IngredientLabel name={i.name} isArabic={i.nameIsArabic} /></strong>
                    <span className="hint">
                      {i.quantity && <bdi>{i.quantity}</bdi>}
                      {i.isStaple && <span className="badge">أساسي</span>}
                      {have && <span className="badge badge-have">عندي ✓</span>}
                      {missing && <span className="badge badge-missing">ناقصك</span>}
                    </span>
                  </li>
                )
              })}
            </ul>
          </section>
        )}

        <div className="dish-how">
          <BilingualText ar={dish.descriptionAr} en={dish.descriptionEn} />
          {(dish.instructionsAr ?? dish.instructionsEn) && (
            <section>
              <h2>طريقة العمل</h2>
              <Steps ar={dish.instructionsAr} en={dish.instructionsEn} />
            </section>
          )}
          {dish.videoUrl && (
            <section>
              <h2>الفيديو</h2>
              <Video url={dish.videoUrl} imageUrl={dish.imageUrl} dishName={dish.nameAr} />
            </section>
          )}
          <PreparationMethods dishId={dish.id} />
        </div>
      </div>

      <MoreDishes exceptId={dish.id} />
    </article>
  )
}

/** Arabic when we have it, otherwise the English text in its own direction. */
function BilingualText({ ar, en }: { ar: string | null; en: string | null }) {
  if (ar) return <p className="long-text">{ar}</p>
  if (en) return <p className="long-text" lang="en" dir="ltr">{en}</p>
  return null
}
