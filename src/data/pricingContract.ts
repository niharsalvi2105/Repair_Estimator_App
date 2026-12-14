export const pricingAmounts = [
  're_totaltruecost', 're_sellprice', 're_suggestedprice', 're_amincentive', 're_bdincentive',
  're_basetargetcmii', 're_recommendedcmii', 're_actualcmii', 're_cmiivariance',
  're_packageestimatedcost', 're_customlaborcost', 're_custommaterialcost',
  're_totaladditionalcost', 're_usetaxamount', 're_freightamount', 're_suggestedpricewithkonematerial',
] as const

export type PricingRecord = {
  versionnumber: number
  re_calculationversion?: string | null
  re_calculatedon?: string | null
  _transactioncurrencyid_value: string
} & Partial<Record<typeof pricingAmounts[number], number | null>>

const ROUNDED_MARGIN_TOLERANCE = 0.00005 + 0.000001

/** First calculation version whose CMII variance is measured against the suggested price margin. */
const SUGGESTED_PRICE_VARIANCE_VERSION = [2026, 16] as const

export function parsePricing(value: unknown, version: string): PricingRecord {
  if (!value || typeof value !== 'object') throw new Error('Invalid pricing response.')
  const row = value as Partial<PricingRecord>
  if (!Number.isSafeInteger(row.versionnumber) || String(row.versionnumber) !== version)
    throw new Error('Pricing belongs to a different saved version. Reload the draft before reviewing pricing.')
  if (typeof row._transactioncurrencyid_value !== 'string' || !row._transactioncurrencyid_value
    || (row.re_calculationversion != null && typeof row.re_calculationversion !== 'string')
    || (row.re_calculatedon != null && (typeof row.re_calculatedon !== 'string'
      || !Number.isFinite(Date.parse(row.re_calculatedon))))
    || pricingAmounts.some((key) => row[key] != null && (typeof row[key] !== 'number' || !Number.isFinite(row[key]))))
    throw new Error('The pricing service returned incomplete or invalid values.')
  if (row.re_calculationversion && row.re_calculationversion !== 'unavailable'
    && (!row.re_calculatedon || row.re_totaltruecost == null || row.re_suggestedprice == null
      || row.re_recommendedcmii == null))
    throw new Error('The saved pricing calculation is incomplete. Reload or contact your administrator.')
  if (row.re_sellprice != null && row.re_sellprice > 0 && row.re_totaltruecost != null &&
    row.re_actualcmii != null) {
    // The server rounds to four decimals away from zero; compare the unrounded ratio within that rounding.
    const ratio = (row.re_sellprice - row.re_totaltruecost) / row.re_sellprice
    if (Math.abs(ratio - row.re_actualcmii) > ROUNDED_MARGIN_TOLERANCE)
      throw new Error('The saved CMII does not match the displayed selling price and total cost. Recalculate the draft before continuing.')
  }
  if (row.re_actualcmii != null && row.re_cmiivariance != null) {
    const basis = cmiiVarianceBasis(row)
    const target = basis === 'suggested' ? suggestedPriceRatio(row) : row.re_recommendedcmii
    const tolerance = basis === 'suggested' ? ROUNDED_MARGIN_TOLERANCE : 0.000001
    if (target != null && Math.abs((row.re_actualcmii - target) - row.re_cmiivariance) > tolerance)
      throw new Error('The saved CMII variance is inconsistent with its saved CMII target. Recalculate the draft before continuing.')
  }
  return row as PricingRecord
}

function suggestedPriceRatio(row: Partial<PricingRecord>): number | null {
  if (row.re_suggestedprice == null || row.re_suggestedprice <= 0 || row.re_totaltruecost == null) return null
  return (row.re_suggestedprice - row.re_totaltruecost) / row.re_suggestedprice
}

/** CMII delivered by the suggested selling price. */
export function suggestedPriceCmii(row: Partial<PricingRecord>): number | null {
  const value = suggestedPriceRatio(row)
  return value == null ? null : Math.sign(value) * Math.round(Math.abs(value) * 10000) / 10000
}

/**
 * Target used by the saved CMII variance. Calculations before 2026.16 stored Actual minus Recommended CMII;
 * later calculations store Actual minus the suggested price CMII, falling back to Recommended without a suggested price.
 */
export function cmiiVarianceBasis(row: Partial<PricingRecord>): 'suggested' | 'recommended' {
  const match = /^(\d+)\.(\d+)$/.exec(row.re_calculationversion ?? '')
  const [year, minor] = SUGGESTED_PRICE_VARIANCE_VERSION
  if (match && (Number(match[1]) < year || (Number(match[1]) === year && Number(match[2]) < minor))) return 'recommended'
  return suggestedPriceRatio(row) == null ? 'recommended' : 'suggested'
}
