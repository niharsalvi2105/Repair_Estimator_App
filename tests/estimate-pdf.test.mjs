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
  salesperson: 'Signed-in User',
  market: 126110000,
  fields: [
    { key: 're_leadsource', value: '126110000' },
    { key: 're_leadcontactname', value: 'Repair Requestor' },
    { key: 're_leadsourceemail', value: 'requestor@example.invalid' },
    { key: 're_additionalscope', value: 'Replace the pump' },
    { key: 're_proposallanguage', value: '126110001' },
  ],
  equipment: [{ id: 'equipment-id', number: 'E-1', name: 'Elevator', location: 'North', customer: 'Example', oem: 'KONE', matched: true }],
  packages: [{ id: 'package-id', number: 'P-1', nameEn: 'Repair', scopeEn: 'Pump replacement', hours: 2, material: 300 }],
  laborLines: [{ id: 'labor-id', packageId: 'package-id', role: 126110001, time: 126110001, hours: 3, rate: 125 }],
  materialLines: [{ id: 'material-id', packageId: 'package-id', description: 'Fastener', vendor: 'Vendor',
    part: 'ABC-1', partType: 'non-kone', quantity: 2, unitCost: 10, sellingPrice: 12 }],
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
    re_leadsource: [{ value: 126110000, en: 'Sales Lead/Rep', fr: 'Piste de vente / représentant' }],
  }, {
    branch: 'Hamilton (020)',
    region: 'Ontario',
    equipmentType: 'Passenger elevator',
    jobType: 'Equipment repair',
  })
  const output = Buffer.from(pdf.output('arraybuffer')).toString('latin1')
  assert.ok(output.startsWith('%PDF-'))
  assert.match(output, /DRAFT/)
  assert.match(output, /Replace the pump/)
  assert.match(output, /Proposal language: French/)
  assert.match(output, /Requester \\\(signed-in user\\\): Signed-in User/)
  assert.match(output, /Type of Lead Source: Sales Lead\/Rep/)
  assert.match(output, /Sales Lead\/Rep Name: Repair Requestor/)
  assert.match(output, /Repair Requestor Email: requestor@example\.invalid/)
  assert.match(output, /Sales Lead\/Rep Email: requestor@example\.invalid/)
  const currencyRow = output.indexOf('Currency code: CAD')
  const requesterRow = output.indexOf('Requester')
  const requesterEmailRow = output.indexOf('Repair Requestor Email: requestor@example.invalid')
  const leadSourceRow = output.indexOf('Type of Lead Source: Sales Lead/Rep')
  const leadNameRow = output.indexOf('Sales Lead/Rep Name: Repair Requestor')
  const leadEmailRow = output.indexOf('Sales Lead/Rep Email: requestor@example.invalid')
  const marketRow = output.indexOf('Market: MKO')
  assert.ok(currencyRow >= 0 && currencyRow < requesterRow && requesterRow < requesterEmailRow &&
    requesterEmailRow < leadSourceRow && leadSourceRow < leadNameRow &&
    leadNameRow < leadEmailRow && leadEmailRow < marketRow)
  assert.equal((output.match(/Type of Lead Source: Sales Lead\/Rep/g) ?? []).length, 1)
  assert.equal((output.match(/Sales Lead\/Rep Name:/g) ?? []).length, 1)
  assert.equal((output.match(/Repair Requestor Email:/g) ?? []).length, 1)
  assert.equal((output.match(/Sales Lead\/Rep Email:/g) ?? []).length, 1)
  assert.doesNotMatch(output, /126110001\\\)/)
  assert.match(output, /Branch: Hamilton \\\(020\\\)/)
  assert.match(output, /Province \/ state: Ontario/)
  assert.match(output, /Equipment type: Passenger elevator/)
  assert.match(output, /Job type: Equipment repair/)
  assert.doesNotMatch(output, /branch-id|region-id|equipment-type|job-type/)
  assert.match(output, /Role: Helper/)
  assert.match(output, /Time: Double time/)
  assert.match(output, /Package: P-1/)
  assert.doesNotMatch(output, /Package: package-id/)
  assert.match(output, /Part type: Non-KONE/)
  assert.match(output, /Currency code: CAD/)
  assert.match(output, /Total true cost: 500.00/)
  assert.match(output, /Actual CMII: 28\.57%/)
  assert.equal(estimatePdfFilename(draft), 'REQ-123-draft.pdf')
})

test('Request Details uses em dashes for empty lead values', () => {
  const emptyLeadFields = {
    ...draft,
    fields: draft.fields.map((field) =>
      ['re_leadsource', 're_leadcontactname', 're_leadsourceemail'].includes(field.key)
        ? { ...field, value: '' }
        : field),
  }
  const output = Buffer.from(createEstimatePdf(emptyLeadFields, pricing, 'en', 'CAD')
    .output('arraybuffer')).toString('latin1')

  assert.match(output, /Sales Lead\/Rep Name: \x97/)
  assert.match(output, /Repair Requestor Email: \x97/)
  assert.match(output, /Type of Lead Source: \x97/)
  assert.match(output, /Sales Lead\/Rep Email: \x97/)
})

test('submitted PDFs are marked submitted and draft export rejects unsupported statuses', () => {
  const submitted = { ...draft, status: 126110002 }
  const output = Buffer.from(createEstimatePdf(submitted, pricing, 'en', 'CAD').output('arraybuffer')).toString('latin1')
  assert.match(output, /SUBMITTED/)
  assert.equal(estimatePdfFilename(submitted), 'REQ-123-submitted.pdf')
  assert.throws(() => createEstimatePdf({ ...draft, status: 126110001 }, pricing, 'en', 'CAD'),
    /Only saved drafts and submitted estimates/)
})
