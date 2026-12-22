// "1.", "2)", "STEP 3" or "خطوة 4:" at the start of a line: the screen draws its own numbers.
const number = /^\s*(?:(?:step|خطوة)\s*\d+\s*[.:)-]?|\d+\s*[.:)-](?=\s|$))\s*/i

/** Each line of the text is a cooking step, as in client/src/components/Steps.tsx. */
export const stepsOf = (text: string): string[] =>
  text.split(/\r?\n/).map((line) => line.replace(number, '').trim()).filter(Boolean)
