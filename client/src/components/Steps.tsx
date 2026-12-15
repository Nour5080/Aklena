// "1.", "2)", "STEP 3" or "خطوة 4:" at the start of a line: the list draws its own numbers.
const number = /^\s*(?:(?:step|خطوة)\s*\d+\s*[.:)-]?|\d+\s*[.:)-](?=\s|$))\s*/i

/** Cooking steps. Each line of the text is a step; a text in one piece stays a paragraph. */
export function Steps({ ar, en }: { ar: string | null; en: string | null }) {
  const text = ar ?? en ?? ''
  const direction = ar ? {} : { lang: 'en', dir: 'ltr' as const }
  const lines = text.split(/\r?\n/).map((line) => line.replace(number, '').trim()).filter(Boolean)

  if (lines.length < 2) return <p className="long-text" {...direction}>{text}</p>
  return (
    <ol className="steps" {...direction}>
      {lines.map((line, index) => <li key={index}><p>{line}</p></li>)}
    </ol>
  )
}
