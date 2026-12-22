import { isPartyCode, partyCodeFrom, partyLink } from './link'

const code = 'Ab3_dEf-6hIjKlMnOpQrSt'
const site = 'https://aklena.example'

test('the code of this test is a real one', () => expect(code).toHaveLength(22))

test.each([
  ['our link', `${site}/party/${code}`],
  ['with spaces around it', `  ${site}/party/${code}\n`],
  ['a link to the dishes of the party', `${site}/party/${code}/dishes?page=2`],
  ['a whole message', `تعالوا ناكل سوا 😋\n${site}/party/${code}، مستنيكم`],
  ['the site in capital letters', `HTTPS://Aklena.Example/party/${code}`],
  ['a code alone', ` ${code} `],
])('%s gives the code', (_, text) => expect(partyCodeFrom(text, site)).toBe(code))

test.each([
  ['nothing', ''],
  ['another site', `https://evil.example/party/${code}`],
  ['a site that starts like ours', `${site}.evil.example/party/${code}`],
  ['http', `http://aklena.example/party/${code}`],
  ['21 characters', `${site}/party/${code.slice(1)}`],
  ['23 characters', `${site}/party/${code}x`],
  ['21 characters alone', code.slice(1)],
  ['23 characters alone', `${code}x`],
  ['a code inside a sentence', `الكود ${code}`],
  ['another page of ours', `${site}/dishes/${code}`],
])('%s gives null', (_, text) => expect(partyCodeFrom(text, site)).toBeNull())

test('the dot in our address is only a dot', () =>
  expect(partyCodeFrom(`https://aklenaxexample/party/${code}`, site)).toBeNull())

test('the link we share is one that we accept', () => expect(partyCodeFrom(partyLink(code))).toBe(code))

test('isPartyCode', () => expect([code, `${code}x`, '../../../../../admin/x', ''].map(isPartyCode)).toEqual([true, false, false, false]))
