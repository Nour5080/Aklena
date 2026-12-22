import { startsArabic } from './direction'

test.each([['كشري pasta', true], ['1. رز', true], ['Pasta مصري', false], ['2) Boil', false], ['123', true], ['', true]])(
  '%p', (text, wanted) => expect(startsArabic(text)).toBe(wanted))
