# Fridge improvements — short design

**Status:** Approved (2026-12-15) · **Decisions:** D-66, D-67, D-68 · **Tasks:** "Improvements" in `02-checklist.md`

## 1. Why
The fridge filter (FR-15) works, but its answers look wrong. Checked on the dev DB on 2026-12-15:

| What | Today |
|---|---|
| 187 ingredients | 0 with an Arabic name, 0 staples, 0 "counts as" |
| Searching "بصل" in the fridge | no results |
| One garlic in the fridge | Tamiya 11 %: flour, oil and cumin count as missing |
| Dish card | says "عندك 11٪", not what is missing |

**Goal:** search in Arabic, believable percentages, and cards that say what to buy.
**Non-goals:** quantities ("2 cups"), expiry dates, a pantry saved on the server (D-49 stays), a new order (still by %, D-49), changes to how ingredients are picked (search as you type, filter that turns itself on: later, if still needed).
**Must not happen:** the admin's own edits overwritten; a dish promised as 100 % while a real ingredient is missing.

## 2. Approaches
| Approach | For | Against |
|---|---|---|
| Admin fills ingredients by hand | no code | 187 rows saved one by one, again after each import |
| **A known list in the code + an admin button** (picked by Nour) | one click, repeatable, reviewed in git | the list needs care when new cuisines are imported |
| Automatic translation service | covers any name | cost, keys, and it cannot decide staples or "counts as" |

## 3. What changes
### 3.1 Known ingredients (D-66)
- A C# list `KnownIngredients`: English name, Arabic name, staple or not, and the main ingredient it counts as. It covers the 187 names in the DB today.
- Admin ingredients page: section "املّي المكونات المعروفة" with the button "املّي المعروف" → `POST /api/admin/ingredients/known` → "اتملّى: N · لسه من غير عربي: M".
- Only **untouched** ingredients are filled: no Arabic name, not a staple, no "counts as". Anything the admin edited is skipped.
- If the main ingredient is not in the DB (only "Garlic Clove" was imported, not "Garlic"), it is created. If the admin made that main count as something else, the link is skipped and the rest is filled.
- Pressing it twice changes nothing the second time. After a new import, press it again.

### 3.2 Two matching fixes (D-67)
- **Staple through its main:** "Kosher Salt" counts as "Salt" (staple) → it is a staple in the fridge % and on the dish page too. Today only the shopping list does this.
- **Saved ids that moved:** you saved "Red Onions", then the admin made it count as "Onion" → the server reads the saved id as "Onion" in the list, in pick and in the shopping list. Today it silently stops matching.
- Known limit: the dish page marks "عندي ✓" in the browser, so an old saved id is marked there only on that same ingredient.

### 3.3 What is missing (D-68)
With the fridge filter on, each card shows the missing ingredients by main name, staples never, in the dish's order:

```
طعميه
مصر
عندك 50٪
ناقصك: فول، بيكنج بودر، دقيق
```
- Up to 3 names, then "و5 كمان". Nothing missing → "عندك كل المكونات ✓".
- API: `DishSummaryDto` gets `Missing` (up to 3 names) and `MissingCount`; both null without `have`.

### 3.4 Filters on wide screens
`.filters` near the end of `styles.css` overrides the wide-screen rule, so the four filters stack in one column beside an empty area. They go in one full-width row:

```
هناكل إيه النهارده؟
[ دوّر على طبق…                              ] [دوّر]
[المنطقة ▾] [البلد ▾] [الوقت ▾] [المجهود ▾]
[🧊 عندي إيه في التلاجة؟ (3)                        ]
[✓] وريني اللي أقدر أعمله باللي عندي      [🎲 اختارلي]
```

## 4. The list to review
Arabic names are reviewed in the code before the button is pressed on the dev DB. These two are judgment calls, so they need an answer now.

**Staples (11, always "at home"):** Salt, Black Pepper, Water, Oil, Olive Oil, Sugar, Vinegar, Cumin, Ground Coriander, Paprika, Chilli Powder (شطة).

**Deliberately not staples:**
- Flour: it is most of a feteer, so calling it "at home" would promise too much.
- Coriander: the source uses one name for the fresh herb and the dry spice.

**Counts as (55):**

| Main | Counts as it |
|---|---|
| Salt | Kosher Salt |
| Black Pepper | Pepper |
| Water | Boiling Water |
| Oil | Vegetable Oil, Sunflower Oil, Canola Oil, High Heat Cooking Oil, Peanut Oil |
| Olive Oil | Extra Virgin Olive Oil |
| Sugar | Caster Sugar |
| Vinegar | White Vinegar |
| Cumin | Ground Cumin |
| Paprika | Smoked Paprika |
| Chilli Powder | Cayenne Pepper, Chilli Flakes, Red Chilli Flakes |
| Egg | Eggs, Egg White |
| Garlic | Garlic Clove, Minced Garlic |
| Garlic Powder | Garlic Granules |
| Onion | Red Onions |
| Spring Onions | Scallions |
| Tomato | Tomatoes, Cherry Tomatoes, Plum Tomatoes |
| Tomato Puree | Tomato Sauce |
| Lemons | Lemon Juice |
| Chicken | Chicken Thighs, Chicken Breast |
| Beef | Chuck Roast, Sirloin steak |
| Minced Beef | Mincemeat (the only dish using it, Mutabbaq, means minced meat) |
| Pork | Ground Pork |
| Rice | Jasmine Rice |
| Butter | Unsalted Butter, Melted Butter |
| Flour | Plain Flour, All purpose flour |
| Cornstarch | Starch, Corn Flour |
| Chicken Stock | Chicken Stock Cube, Chicken Bouillon Powder |
| Beef Stock | Unsalted Beef Stock |
| Chilli | Red Chilli |
| Cardamom | Ground Cardomom (spelled this way in the source) |
| Cilantro | Cilantro Leaves |
| Shrimp | Prawns |
| Tofu | Silken Tofu |
| Bean Sprouts | Mung Bean Sprouts |
| Rice Stick Noodles | Vermicelli Rice Noodles |
| Rice Vinegar | Seasoned Rice Vinegar |
| Cooking wine | Shaoxing Wine, Dry sherry |
| Chilli Bean Paste | Doubanjiang |

**Estimate with this exact list** (computed from the dev DB without changing it; the fridge has onion, tomato, egg, garlic, chicken, rice, lemon, beef, butter, spring onions, parsley, Greek yogurt and pita bread):

| Dish | Before | After | Missing |
|---|---|---|---|
| Shawarma | 23 % | 66 % | coriander, cardamom, lettuce |
| Tamiya | 22 % | 50 % | broad beans, baking powder, flour |
| Feteer Meshaltet | 0 % | 50 % | flour |
| Kung Pao Chicken | 15 % | 27 % | 8 ingredients |
| Shakshouka (pending) | 33 % | 100 % | nothing |
| Mulukhiyah (pending) | 28 % | 75 % | mulukhiyah |
| Ful Medames (pending) | 33 % | 75 % | broad beans |
| Koshari (pending) | 25 % | 33 % | lentils, coriander, macaroni, chickpeas |

## 5. Data and security
- No migration: no table or column changes.
- The button changes rows in the dev DB, so **Nour presses it**, after reviewing the Arabic names.
- The new endpoint is admin only, like the rest of `/api/admin/ingredients`.
- Only 4 dishes are published and 43 wait for review: the filter stays thin until more are published (Nour, admin page).
