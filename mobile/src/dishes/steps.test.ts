import { stepsOf } from './steps'

test('each line is a step, without its own number', () =>
  expect(stepsOf('1. اغسل الرز\n2) سخّن الزيت\r\n\nSTEP 3 Fry\nخطوة 4: قدّم')).toEqual(['اغسل الرز', 'سخّن الزيت', 'Fry', 'قدّم']))

test('a number that belongs to the text stays', () =>
  expect(stepsOf('2 كوب رز\n1.5 لتر مية')).toEqual(['2 كوب رز', '1.5 لتر مية']))

test('a text in one piece is one step', () => expect(stepsOf('Mix everything.')).toEqual(['Mix everything.']))
