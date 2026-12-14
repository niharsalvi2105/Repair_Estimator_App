import test from 'node:test'
import assert from 'node:assert/strict'
import { cmiiVarianceBasis, parsePricing, suggestedPriceCmii } from '../src/data/pricingContract.ts'

const fixture = () => ({
  versionnumber: 42, _transactioncurrencyid_value: 'currency-id',
  re_calculationversion: '2026.1', re_calculatedon: '2026-10-26T11:15:58Z',
  re_totaltruecost: 16282.04, re_sellprice: 25, re_suggestedprice: 31807.21,
  re_recommendedcmii: 0.4881022722, re_actualcmii: -650.2816, re_amincentive: 0, re_bdincentive: 0,
})

test('saved pricing preserves negative margins and explicit zero incentives', () => {
  const row = parsePricing(fixture(), '42')
  assert.equal(row.re_actualcmii, -650.2816)
  assert.equal(row.re_amincentive, 0)
})

test('pricing must belong to the exact saved draft version', () => {
  assert.throws(() => parsePricing(fixture(), '41'), /different saved version/)
  assert.throws(() => parsePricing({ ...fixture(), versionnumber: Number.MAX_SAFE_INTEGER + 1 }, '42'))
})

test('saved CMII must agree with selling price, total cost and recommendation', () => {
  assert.throws(() => parsePricing({ ...fixture(), re_sellprice: 420000 }, '42'),
    /does not match the displayed selling price/)
  assert.throws(() => parsePricing({ ...fixture(), re_cmiivariance: -14.12 }, '42'),
    /variance is inconsistent/)
})

test('CMII variance is measured against the suggested price margin', () => {
  const row = { ...fixture(), re_calculationversion: '2026.16', re_totaltruecost: 213802.14, re_suggestedprice: 322569.81,
    re_recommendedcmii: 0.6321, re_sellprice: 420000, re_actualcmii: 0.4909 }
  assert.equal(suggestedPriceCmii(row), 0.3372)
  assert.equal(cmiiVarianceBasis(row), 'suggested')
  assert.equal(parsePricing({ ...row, re_cmiivariance: 0.1537 }, '42').re_cmiivariance, 0.1537)
  assert.throws(() => parsePricing({ ...row, re_cmiivariance: -0.1412 }, '42'), /variance is inconsistent/)
})

test('historical calculations keep their Actual minus Recommended variance', () => {
  const row = { ...fixture(), re_calculationversion: '2026.15', re_totaltruecost: 213802.14, re_suggestedprice: 322569.81,
    re_recommendedcmii: 0.6321, re_sellprice: 420000, re_actualcmii: 0.4909 }
  assert.equal(cmiiVarianceBasis(row), 'recommended')
  assert.equal(parsePricing({ ...row, re_cmiivariance: -0.1412 }, '42').re_cmiivariance, -0.1412)
  assert.throws(() => parsePricing({ ...row, re_cmiivariance: 0.1537 }, '42'), /variance is inconsistent/)
  assert.equal(cmiiVarianceBasis({ ...row, re_calculationversion: '2026.17' }), 'suggested')
  assert.equal(cmiiVarianceBasis({ ...row, re_calculationversion: '2026.16', re_suggestedprice: null }), 'recommended')
})

test('negative midpoint margins accept the server rounding away from zero', () => {
  const row = { ...fixture(), re_calculationversion: '2026.16', re_sellprice: 320, re_totaltruecost: 330,
    re_suggestedprice: 471.43, re_recommendedcmii: 0.3, re_actualcmii: -0.0313 }
  assert.equal(parsePricing(row, '42').re_actualcmii, -0.0313)
  assert.throws(() => parsePricing({ ...row, re_actualcmii: -0.0315 }, '42'), /does not match/)
})

test('missing calculations are distinct from invalid or incomplete completed results', () => {
  for (const re_calculationversion of [null, undefined, 'unavailable'])
    assert.equal(parsePricing({ versionnumber: 42, _transactioncurrencyid_value: 'currency-id',
      re_calculationversion }, '42').re_calculationversion, re_calculationversion)
  for (const change of [
    { re_totaltruecost: null }, { re_suggestedprice: null }, { re_recommendedcmii: null },
    { re_calculatedon: 'invalid' }, { re_actualcmii: NaN }, { re_sellprice: '25' },
    { _transactioncurrencyid_value: null },
  ]) assert.throws(() => parsePricing({ ...fixture(), ...change }, '42'))
})
