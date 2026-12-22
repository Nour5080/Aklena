/** A token as the server makes it, without a real signature: only the server checks that. */
export function fakeToken({ sub = 'user-1', role = 'User', ageHours = 0, lifeHours = 7 * 24 } = {}): string {
  const iat = Math.floor(Date.now() / 1000) - ageHours * 3600
  const claims = btoa(JSON.stringify({ sub, role, iat, exp: iat + lifeHours * 3600 }))
  return `header.${claims.replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '')}.${sub}-${ageHours}-${lifeHours}`
}
