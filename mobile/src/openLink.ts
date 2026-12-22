import { Linking, ToastAndroid } from 'react-native'
import { youtubeId } from '@/shared/youtube'

/**
 * Opens a link outside the app. Only `https`: other kinds can start other apps or a phone call, and these links
 * come from data.
 */
export async function openLink(url: string): Promise<void> {
  if (!url.startsWith('https://')) return
  try {
    await Linking.openURL(url)
  } catch {
    ToastAndroid.show('مفيش برنامج على الموبايل يفتح اللينك ده.', ToastAndroid.LONG)
  }
}

/** The video's address on YouTube, made from its id only. Null when the link is not a YouTube video. */
export function videoLink(url: string): string | null {
  const id = youtubeId(url)
  return id && `https://www.youtube.com/watch?v=${id}`
}
