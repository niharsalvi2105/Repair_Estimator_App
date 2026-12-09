import test from 'node:test'
import assert from 'node:assert/strict'
import { createEstimatePdf, estimatePdfFilename } from '../src/data/estimatePdf.ts'

const draft = {
  id: '98f8b96d-e865-4622-9fb0-8510234d52d0',
  number: 'REQ/123',
  status: 126110000,
  version: '7',
  title: 'Pump repair',
  branchId: 'branch-id',
  stateId: 'region-id',
  equipmentTypeId: 'equipment-type',
  jobTypeId: 'job-type',
  building: 'Main building',
  customer: 'Example customer',
  email: 'customer@example.com',
  phone: '555-1234',
  market: 126110000,
  fields: [
    { key: 're_additionalscope', value: 'Replace the pump' },
    { key: 're_proposallanguage', value: '126110001' },
  ],
  equipment: [{ id: 'equipment-id', number: 'E-1', name: 'Elevator', location: 'North', customer: 'Example', oem: 'KONE', matched: true }],
  packages: [{ id: 'package-id', number: 'P-1', nameEn: 'Repair', scopeEn: 'Pump replacement', hours: 2, material: 300 }],
}
const pricing = {
  versionnumber: 7,
  _transactioncurrencyid_value: 'currency-id',
  re_calculationversion: '2026.14',
  re_totaltruecost: 500,
  re_sellprice: 700,
  re_suggestedprice: 750,
  re_actualcmii: 0.2857,
}

test('creates a clearly marked PDF with saved request and pricing values', () => {
  const pdf = createEstimatePdf(draft, pricing, 'en', 'CAD', {
    re_proposallanguage: [{ value: 126110001, en: 'French', fr: 'Français' }],
  })
  const output = Buffer.from(pdf.output('arraybuffer')).toString('latin1')
  assert.ok(output.startsWith('%PDF-'))
  assert.match(output, /DRAFT/)
  assert.match(output, /Replace the pump/)
  assert.match(output, /Proposal language: French \\\(126110001\\\)/)
  assert.match(output, /Currency code: CAD/)
  assert.match(output, /Total true cost: 500/)
  assert.match(output, /Actual CMII: 28\.57%/)
  assert.equal(estimatePdfFilename(draft), 'REQ-123-draft.pdf')
})

test('submitted PDFs are marked submitted and draft export rejects unsupported statuses', () => {
  const submitted = { ...draft, status: 126110002 }
  const output = Buffer.from(createEstimatePdf(submitted, pricing, 'en', 'CAD').output('arraybuffer')).toString('latin1')
  assert.match(output, /SUBMITTED/)
  assert.equal(estimatePdfFilename(submitted), 'REQ-123-submitted.pdf')
  assert.throws(() => createEstimatePdf({ ...draft, status: 126110001 }, pricing, 'en', 'CAD'),
    /Only saved drafts and submitted estimates/)
})
