import { cardPhoto, fullPhoto } from '../photoSize'

const commons = 'wikimedia.org/wikipedia/commons'

describe('cardPhoto', () => {
  test.each([
    ['Flickr', 'https://live.staticflickr.com/1054/4611350135_ec51d1d914_b.jpg', 'https://live.staticflickr.com/1054/4611350135_ec51d1d914_w.jpg'],
    ['a Wikimedia thumb', `https://upload.${commons}/thumb/a/ab/Koshari.jpg/960px-Koshari.jpg`, `https://upload.${commons}/thumb/a/ab/Koshari.jpg/330px-Koshari.jpg`],
    ['a thumb on the host that does not answer (D-105)', `https://thumb.${commons}/thumb/a/ab/Koshari.jpg/960px-Koshari.jpg`, `https://upload.${commons}/thumb/a/ab/Koshari.jpg/330px-Koshari.jpg`],
    ['a small thumb there', `https://thumb.${commons}/thumb/a/ab/Koshari.jpg/250px-Koshari.jpg`, `https://upload.${commons}/thumb/a/ab/Koshari.jpg/250px-Koshari.jpg`],
    ['a Wikimedia original', `https://upload.${commons}/1/15/Mahshi.jpg`, `https://upload.${commons}/thumb/1/15/Mahshi.jpg/330px-Mahshi.jpg`],
    ['TheMealDB', 'https://www.themealdb.com/images/media/meals/llcbn01574260722.jpg', 'https://www.themealdb.com/images/media/meals/llcbn01574260722.jpg/medium'],
  ])('%s: a smaller copy', (_, url, small) => expect(cardPhoto(url)).toBe(small))

  test.each(['https://example.com/a_b.jpg', 'not a link'])('%s: unchanged', (url) => expect(cardPhoto(url)).toBe(url))
})

describe('fullPhoto', () => {
  test('the host that does not answer is replaced, the size stays (D-105)', () =>
    expect(fullPhoto(`https://thumb.${commons}/thumb/a/ab/Koshari.jpg/960px-Koshari.jpg`))
      .toBe(`https://upload.${commons}/thumb/a/ab/Koshari.jpg/960px-Koshari.jpg`))

  test.each(['https://live.staticflickr.com/1/2_3_b.jpg', 'https://example.com/?from=https://thumb.wikimedia.org/', 'not a link'])(
    '%s: unchanged', (url) => expect(fullPhoto(url)).toBe(url))
})
