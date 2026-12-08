export function roundDecimal(value: number | string, places: number): number {
  if (!Number.isInteger(places) || places < 0 || places > 10)
    throw new RangeError('Decimal places must be an integer from 0 to 10.')
  const number = Number(value)
  if (!Number.isFinite(number)) return number
  if (!/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:e[+-]?\d+)?$/i.test(String(value).trim()))
    throw new TypeError('Expected a decimal number.')
  if (number === 0) return number
  const negative = number < 0
  const text = String(value).trim().replace(/^[+-]/, '').toLowerCase()
  const [mantissa, exponent = '0'] = text.split('e')
  const [integer, fractional = ''] = mantissa.split('.')
  const digits = integer + fractional
  const point = integer.length + Number(exponent)
  const decimal = point <= 0 ? `0.${'0'.repeat(-point)}${digits}`
    : point >= digits.length ? digits + '0'.repeat(point - digits.length)
      : `${digits.slice(0, point)}.${digits.slice(point)}`
  const [whole, fraction = ''] = decimal.split('.')
  const scale = 10n ** BigInt(places)
  const scaled = BigInt(whole || '0') * scale + BigInt(fraction.slice(0, places).padEnd(places, '0') || '0') +
    (fraction.length > places && fraction[places] >= '5' ? 1n : 0n)
  const rounded = Number(`${scaled / scale}.${String(scaled % scale).padStart(places, '0')}`)
  return negative ? -rounded : rounded
}
