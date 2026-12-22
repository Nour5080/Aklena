/** For text written by users: its first letter decides, as `dir="auto"` does on the web. */
export const startsArabic = (text: string): boolean => !/^[^\p{L}]*\p{Script=Latin}/u.test(text)
