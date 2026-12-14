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
    const expected = Math.round(((row.re_sellprice - row.re_totaltruecost) / row.re_sellprice) * 10000) / 10000
    if (Math.abs(expected - row.re_actualcmii) > 0.000001)
      throw new Error('The saved CMII does not match the displayed selling price and total cost. Recalculate the draft before continuing.')
  }
  const target = suggestedPriceCmii(row) ?? row.re_recommendedcmii
  if (row.re_actualcmii != null && target != null && row.re_cmiivariance != null &&
    Math.abs((row.re_actualcmii - target) - row.re_cmiivariance) > 0.000001)
    throw new Error('The saved CMII variance is inconsistent with the saved suggested price. Recalculate the draft before continuing.')
  return row as PricingRecord
}

/** CMII delivered by the suggested selling price; CMII variance is measured against this value. */
export function suggestedPriceCmii(row: Partial<PricingRecord>): number | null {
  if (row.re_suggestedprice == null || row.re_suggestedprice <= 0 || row.re_totaltruecost == null) return null
  const value = (row.re_suggestedprice - row.re_totaltruecost) / row.re_suggestedprice
  return Math.sign(value) * Math.round(Math.abs(value) * 10000) / 10000
}
