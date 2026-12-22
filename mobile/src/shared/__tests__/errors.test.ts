import { ApiError, errorMessage, isHiddenNameError } from '../errors'

test.each([
  [0, 'مش قادرين نوصل للسيرفر. اتأكد إنه شغال وجرّب تاني.'],
  [401, 'لازم تسجّل دخولك الأول.'],
  [429, 'طلبات كتير ورا بعض. استنى دقيقة وجرّب تاني.'],
  [500, 'حصلت مشكلة عندنا. جرّب تاني.'],
])('errorMessage for %s', (status, text) => expect(errorMessage(new ApiError(status, 'x'))).toBe(text))

test('a page can replace the text of a status', () =>
  expect(errorMessage(new ApiError(404, 'x'), { 404: 'مفيش' })).toBe('مفيش'))

test('something that is not an API error gets the general text', () =>
  expect(errorMessage(new Error('x'))).toBe('حصلت مشكلة عندنا. جرّب تاني.'))

test('isHiddenNameError only for that refusal', () => {
  expect(isHiddenNameError(new ApiError(400, 'The name needs visible characters.'))).toBe(true)
  expect(isHiddenNameError(new ApiError(400, 'x'))).toBe(false)
})
