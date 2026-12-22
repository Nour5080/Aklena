// The phone's encrypted storage does not exist in a test, so a plain list stands in for it.
const items = new Map<string, string>()

export const getItem = (key: string) => items.get(key) ?? null
export const setItem = (key: string, value: string) => { items.set(key, value) }
