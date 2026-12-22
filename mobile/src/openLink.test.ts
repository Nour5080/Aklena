import { Linking, ToastAndroid } from 'react-native'
import { openLink, videoLink } from './openLink'

jest.mock('react-native/Libraries/Components/ToastAndroid/ToastAndroid', () => ({
  __esModule: true, default: { show: jest.fn(), LONG: 1 },
}))

const open = jest.spyOn(Linking, 'openURL')
const toast = jest.mocked(ToastAndroid.show)
beforeEach(() => { open.mockReset().mockResolvedValue(undefined); toast.mockClear() })

test('openLink opens an https link', async () => {
  await openLink('https://www.flickr.com/photos/1')
  expect(open).toHaveBeenCalledWith('https://www.flickr.com/photos/1')
})

test.each(['http://example.com', 'javascript:alert(1)', 'intent://x#Intent;end', 'tel:123', 'file:///data', ' https://x.com', ''])(
  'openLink does not open %p', async (url) => {
    await openLink(url)
    expect(open).not.toHaveBeenCalled()
  })

test('openLink says so when nothing on the phone can open it', async () => {
  open.mockRejectedValue(new Error('no app'))
  await openLink('https://example.com')
  expect(toast).toHaveBeenCalledTimes(1)
})

test('videoLink is made from the id only', () =>
  expect(videoLink('https://youtu.be/abcdefghijk?si=track')).toBe('https://www.youtube.com/watch?v=abcdefghijk'))

test('videoLink is null when there is no id', () => expect(videoLink('https://vimeo.com/1')).toBeNull())
