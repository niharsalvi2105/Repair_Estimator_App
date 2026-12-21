import test from 'node:test'
import assert from 'node:assert/strict'
import { createEstimatePdf, estimatePdfFilename } from '../src/data/estimatePdf.ts'
import { MAX_SUBMISSION_BYTES, MAX_SUBMISSION_PDF_BASE64_CHARS, serializeDraft } from '../src/data/draftContract.ts'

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

function assertOrder(output, labels) {
  let previous = -1
  for (const label of labels) {
    const position = output.indexOf(label, previous + 1)
    assert.ok(position > previous, `Expected ${label} after previous item`)
    previous = position
  }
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
  assertOrder(output, [
    'Request ID: REQ/123', 'Status: DRAFT', 'Branch: Hamilton',
    'Salesperson: Signed-in User', "Supervisor's Name / ID:",
    'Opportunity Name: Pump repair', 'Customer: Example customer', 'Account name:', 'Account number:',
    'Prospect account number:', 'Sold-to:', 'Bill-to:', 'Payer:', 'Notes for CTT team:',
    'Customer Contact:', 'Email:', 'Phone:', 'Equipment type:', 'Job type:',
    'Requester \\(signed-in user\\): Signed-in User', 'Repair Requestor Email: requestor@example.invalid',
    'Type of Lead Source: Sales Lead/Rep', 'Sales Lead/Rep Name: Repair Requestor',
    'Sales Lead/Rep Email: requestor@example.invalid', 'Equipment 1', 'Package 1',
    'Saved request fields', 'Additional scope: Replace the pump', 'Misc Information for Estimate',
    'Proposal language: French', 'Proposal Pricing', 'Total true cost: 500.00',
    'Entered selling price: 700.00', 'Actual CMII: 28.57%',
  ])
  assert.match(output, /KONE Internal/)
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
  const operations = pdf.internal.pages.flat()
  for (const text of ['Entered selling price: 700.00', 'Actual CMII: 28.57%']) {
    const operation = operations.find(value => value.includes(`(${text}) Tj`))
    assert.match(operation, /\/F2 9 Tf/)
  }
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

test('saved lead source controls the name and email labels in both languages', () => {
  for (const [source, language, nameLabel, emailLabel] of [
    ['126110000', 'en', 'Sales Lead/Rep Name', 'Sales Lead/Rep Email'],
    ['126110001', 'en', 'Supervisor Name', 'Supervisor Email'],
    ['126110002', 'en', 'Technician Name', 'Technician Email'],
    ['126110000', 'fr', 'Nom du représentant commercial', 'Courriel du représentant commercial'],
    ['126110001', 'fr', 'Nom du superviseur', 'Courriel du superviseur'],
    ['126110002', 'fr', 'Nom du technicien', 'Courriel du technicien'],
  ]) {
    const record = { ...draft, fields: draft.fields.map(field =>
      field.key === 're_leadsource' ? { ...field, value: source } : field) }
    const output = Buffer.from(createEstimatePdf(record, pricing, language, 'CAD')
      .output('arraybuffer')).toString('latin1')
    assert.ok(output.includes(`${nameLabel}: Repair Requestor`), `${source} ${language} name`)
    assert.ok(output.includes(`${emailLabel}: requestor@example.invalid`), `${source} ${language} email`)
    assert.ok(output.indexOf(`${nameLabel}:`) < output.indexOf(`${emailLabel}:`))
  }
})

test('lead source appears once between requestor email and source contact for drafts and submissions', () => {
  const choices = { re_leadsource: [
    { value: 126110000, en: 'Sales Lead/Rep', fr: 'Piste de vente / représentant' },
    { value: 126110001, en: 'Supervisor', fr: 'Superviseur' },
    { value: 126110002, en: 'Technician', fr: 'Technicien' },
  ] }
  for (const status of [126110000, 126110002]) {
    for (const [source, label] of [['126110000', 'Sales Lead/Rep'], ['126110001', 'Supervisor'],
      ['126110002', 'Technician']]) {
      const record = { ...draft, status, fields: draft.fields.map(field =>
        field.key === 're_leadsource' ? { ...field, value: source } : field) }
      for (const availableChoices of [choices, {}]) {
        const pdf = createEstimatePdf(record, pricing, 'en', 'CAD', availableChoices)
        const rows = pdf.internal.pages.flat().filter(operation => operation.includes(' Tj'))
        const email = rows.findIndex(operation => operation.includes('Repair Requestor Email:'))
        assert.ok(rows[email - 1].includes('Requester \\(signed-in user\\):'))
        assert.ok(rows[email + 1].includes(`Type of Lead Source: ${label}`))
        assert.ok(rows[email + 2].includes(`${label} Name:`))
        assert.ok(rows[email + 3].includes(`${label} Email:`))
        assert.equal(rows.filter(operation => operation.includes('Type of Lead Source:')).length, 1)
      }
    }
  }
})

test('missing lead source appears once as an em dash in the requested position', () => {
  const record = { ...draft, fields: draft.fields.filter(field => field.key !== 're_leadsource') }
  const output = Buffer.from(createEstimatePdf(record, pricing, 'en', 'CAD')
    .output('arraybuffer')).toString('latin1')
  assertOrder(output, ['Repair Requestor Email:', 'Type of Lead Source: \x97', 'Sales Lead/Rep Name:'])
  assert.equal((output.match(/Type of Lead Source:/g) ?? []).length, 1)
})

test('French PDF retains the localized lead source and source contact labels', () => {
  const record = { ...draft, fields: draft.fields.map(field =>
    field.key === 're_leadsource' ? { ...field, value: '126110002' } : field) }
  const choices = { re_leadsource: [{ value: 126110002, en: 'Technician', fr: 'Technicien' }] }
  const rows = createEstimatePdf(record, pricing, 'fr', 'CAD', choices).internal.pages.flat()
    .filter(operation => operation.includes(' Tj'))
  const source = rows.findIndex(operation => operation.includes('Type de source de piste: Technicien'))
  assert.ok(source > 0)
  assert.ok(rows[source - 1].includes('demandeur de'))
  assert.ok(rows[source + 1].includes('Nom du technicien:'))
  assert.ok(rows[source + 2].includes('Courriel du technicien:'))
  assert.equal(rows.filter(operation => operation.includes('Type de source de piste:')).length, 1)
})

test('submitted PDFs are marked submitted and draft export rejects unsupported statuses', () => {
  const submitted = { ...draft, status: 126110002 }
  const output = Buffer.from(createEstimatePdf(submitted, pricing, 'en', 'CAD').output('arraybuffer')).toString('latin1')
  assert.match(output, /SUBMITTED/)
  assert.equal(estimatePdfFilename(submitted), 'REQ-123-submitted.pdf')
  assert.throws(() => createEstimatePdf({ ...draft, status: 126110001 }, pricing, 'en', 'CAD'),
    /Only saved drafts and submitted estimates/)
})

test('groups assigned packages and equipment-specific lines without duplicating shared lines', () => {
  const equipment = [
    { ...draft.equipment[0], number: 'E-1' },
    { ...draft.equipment[0], id: 'equipment-2', number: 'E-2' },
    { ...draft.equipment[0], id: 'equipment-3', number: 'E-3' },
  ]
  const packages = [
    { ...draft.packages[0], number: 'P-SHARED', equipmentNumbers: ['E-1', 'E-2'] },
    { ...draft.packages[0], id: 'package-2', number: 'P-ONE', equipmentNumbers: ['E-1'] },
    { ...draft.packages[0], id: 'package-3', number: 'P-ALL', equipmentNumbers: null },
  ]
  const laborLines = [
    { ...draft.laborLines[0], id: 'l1', equipmentNumber: 'E-1', hours: 31 },
    { ...draft.laborLines[0], id: 'l2', equipmentNumber: 'E-2', hours: 32 },
    { ...draft.laborLines[0], id: 'l3', equipmentNumber: null, hours: 33 },
    { ...draft.laborLines[0], id: 'l4', packageId: null, hours: 34 },
  ]
  const materialLines = [
    { ...draft.materialLines[0], id: 'm1', equipmentNumber: 'E-1', part: 'PART-E1' },
    { ...draft.materialLines[0], id: 'm2', equipmentNumber: 'E-2', part: 'PART-E2' },
    { ...draft.materialLines[0], id: 'm3', equipmentNumber: null, part: 'PART-SHARED' },
    { ...draft.materialLines[0], id: 'm4', packageId: null, part: 'PART-UNASSIGNED' },
  ]
  const output = Buffer.from(createEstimatePdf({ ...draft, equipment, packages, laborLines, materialLines },
    pricing, 'en', 'CAD').output('arraybuffer')).toString('latin1')

  assertOrder(output, [
    'Equipment 1', 'Package Number: P-SHARED', 'Hours: 31', 'Part: PART-E1',
    'Package Number: P-ONE', 'Package Number: P-ALL',
    'Equipment 2', 'Package Number: P-SHARED', 'Hours: 32', 'Part: PART-E2',
    'Package Number: P-ALL', 'Equipment 3', 'Package Number: P-ALL',
    'Shared or unassigned custom labor', 'Hours: 33', 'Hours: 34',
    'Shared or unassigned custom material', 'Part: PART-SHARED', 'Part: PART-UNASSIGNED',
    'Saved request fields',
  ])
  for (const text of ['Hours: 31', 'Hours: 32', 'Hours: 33', 'Hours: 34',
    'Part: PART-E1', 'Part: PART-E2', 'Part: PART-SHARED', 'Part: PART-UNASSIGNED'])
    assert.equal(output.split(text).length - 1, 1, text)
  assert.equal(output.split('Package Number: P-SHARED').length - 1, 2)
  assert.equal(output.split('Package Number: P-ONE').length - 1, 1)
  assert.equal(output.split('Package Number: P-ALL').length - 1, 3)
  assert.match(output, /Package hours \\\(per equipment\\\): 2/)
  assert.match(output, /Package material \\\(per equipment\\\): 300\.00/)
})

test('orders saved and miscellaneous fields independently of saved field order', () => {
  const record = {
    ...draft,
    fields: [...draft.fields,
      { key: 're_numberoftechs', value: '2' },
      { key: 're_workcenterrequest', value: '126110000' },
      { key: 're_sellprice', value: '700' },
      { key: 're_usetax', value: '' },
      { key: 're_margincomments', value: 'Approved comment' }],
  }
  const choices = { re_workcenterrequest: [{ value: 126110000, en: 'Route', fr: 'Tournée' }] }
  const output = Buffer.from(createEstimatePdf(record, pricing, 'en', 'CAD', choices)
    .output('arraybuffer')).toString('latin1')
  assertOrder(output, [
    'Saved request fields', 'Additional scope: Replace the pump',
    'Comments on booked vs recommended margin: Approved comment', 'Additional labor hours:',
    'Use tax \\(%\\):', 'Freight \\(%\\):', 'Subcontractor cost:', 'Stated rate cost:',
    'Additional material:', 'Misc/Permit/Expenses:', 'Entered selling price: 700.00',
    'KONE spares sales price \\(VK13\\):', 'Misc Information for Estimate',
    'Work-centre request: Route', 'Has it been approved?:', 'National Account:',
    'Emergency / unit shutdown:', 'Customer budgeted for repair?:', 'Paper type:',
    'Consultant involved?:', 'Competing bids:', 'Proposal language:',
    'Labor time category:', 'Billing plan:', 'Number of technicians: 2', 'Proposal Pricing',
  ])
  assert.match(output, /Use tax \\\(%\\\): \x97/)
})

test('keeps long wrapped fields inside pages with repeated headers and footers', () => {
  const longScope = `STARTMARK ${'long description '.repeat(1300)} ENDMARK`
  const record = {
    ...draft,
    packages: [{ ...draft.packages[0], scopeEn: longScope }],
    fields: [...draft.fields, { key: 're_supervisor', value: 'Legacy Supervisor' },
      { key: 'future_saved_field', value: 'Keep this value' }],
  }
  const pdf = createEstimatePdf(record, pricing, 'en', 'CAD')
  const output = Buffer.from(pdf.output('arraybuffer')).toString('latin1')
  assert.ok(pdf.getNumberOfPages() > 3)
  assert.match(output, /STARTMARK/)
  assert.match(output, /ENDMARK/)
  assert.match(output, /Supervisor's Name \/ ID: Legacy Supervisor/)
  assert.match(output, /future_saved_field: Keep this value/)
  for (let page = 1; page <= pdf.getNumberOfPages(); page++) {
    const operations = pdf.internal.pages[page]
    assert.ok(operations.some(value => value.includes('(KONE Internal) Tj')))
    assert.ok(operations.some(value => value.includes(`REQ/123 | ${page}`)))
    const body = operations.filter(value => value.includes(' Tj') &&
      !value.includes('(KONE Internal) Tj') && !value.includes('(Repair Estimate) Tj') &&
      !value.includes('(DRAFT) Tj') && !value.includes('REQ/123 | '))
    assert.doesNotMatch(body.at(-1), /\/F2 11 Tf/, `page ${page} ends with an orphaned section heading`)
    for (const operation of operations) {
      if (!operation.includes(' Tj') || operation.includes('REQ/123 | ')) continue
      const position = operation.match(/([-.\d]+) ([-.\d]+) Td/)
      assert.ok(position, 'Text operation has a position')
      const yMm = Number(position[2]) * 25.4 / 72
      assert.ok(yMm >= 24 && yMm <= 284, `page ${page}: text y=${yMm}`)
    }
  }
})

test('localizes sections and preserves unavailable saved pricing', () => {
  const output = Buffer.from(createEstimatePdf(draft, { ...pricing, re_calculationversion: 'unavailable' },
    'fr', 'CAD').output('arraybuffer')).toString('latin1')
  assert.match(output, /Tarification de la proposition/)
  assert.match(output, /tat du calcul: Indisponible/)
  assert.doesNotMatch(output, /Prix de vente sugg/)
  assert.match(output, /Renseignements divers pour le devis/)
})

test('a generated PDF fits the existing attachment and submission budgets', () => {
  const pdf = createEstimatePdf(draft, pricing, 'en', 'CAD')
  const attachmentBase64 = Buffer.from(pdf.output('arraybuffer')).toString('base64')
  assert.ok(attachmentBase64.length <= MAX_SUBMISSION_PDF_BASE64_CHARS)
  const submission = { ...draft, mode: 'submit', submissionPdf: { filename: 'test.pdf', attachmentBase64 } }
  const serialized = serializeDraft(submission, MAX_SUBMISSION_BYTES)
  assert.ok(Buffer.byteLength(serialized, 'utf8') <= MAX_SUBMISSION_BYTES)
})
