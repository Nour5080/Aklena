import { ApiError } from '@/shared/errors'
import { joinError } from './texts'

// The details are the ones of Party.cs, PartyService.cs and PersonName.cs in the API.
test.each([
  [409, 'The party is full (20 people).', 'اللمّة كملت (20 واحد).'],
  [409, 'The party is closed.', 'اللمّة دي خلصت.'],
  [409, 'Someone in the party already uses this name.', 'فيه حد في اللمّة باسم زي ده. اختار اسم تاني.'],
  [409, 'Something else.', 'مش هينفع تدخل اللمّة دي دلوقتي.'],
  [400, 'The name must have visible characters only.', 'الاسم فيه حروف مخفية. امسحه واكتبه بإيدك.'],
  [400, 'The name must be 1 to 30 characters.', 'الاسم لازم يكون من حرف لـ 30 حرف.'],
  [404, 'Not Found', 'اللمّة دي مش موجودة.'],
])('%i %s', (status, detail, text) => expect(joinError(new ApiError(status, detail))).toBe(text))
