import { youtubeId } from '../youtube'

test.each([
  ['https://youtu.be/dQw4w9WgXcQ', 'dQw4w9WgXcQ'],
  ['https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=3', 'dQw4w9WgXcQ'],
  ['https://www.youtube.com/shorts/dQw4w9WgXcQ', 'dQw4w9WgXcQ'],
  ['https://example.com/video/dQw4w9WgXcQ', null],
  ['not a link', null],
])('%s → %s', (url, id) => expect(youtubeId(url)).toBe(id))
