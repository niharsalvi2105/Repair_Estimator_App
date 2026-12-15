import test from 'node:test'
import assert from 'node:assert/strict'
import ExcelJS from 'exceljs'
import { roundDecimal } from '../src/data/decimalRounding.ts'
import {
  CUSTOM_COST_EXCEL_HEADERS,
  MAX_CUSTOM_COST_EXCEL_BYTES,
  customCostExcelTemplate,
  readCustomCostExcel,
} from '../src/data/customCostExcel.ts'

const equipment = ['00001234', 'UNIT-7']
const packageId = 'custom-package'

test('decimal rounding matches midpoint-away-from-zero for hours and precise amounts', () => {
  for (const [value, places, expected] of [
    [15.125, 2, 15.13], [1.005, 2, 1.01], [-1.005, 2, -1.01],
    ['1.23456789015', 10, 1.2345678902], ['-1.23456789015', 10, -1.2345678902],
    ['5e-11', 10, 0.0000000001], ['4.9e-11', 10, 0],
    ['1.5e2', 0, 150], [1e-300, 10, 0], ['1e-1000000000', 10, 0],
    ['1000000000.00000000000', 10, 1000000000],
  ]) assert.equal(roundDecimal(value, places), expected)
  for (const value of ['', ' ', '0x10'])
    assert.throws(() => roundDecimal(value, 2), TypeError)
  assert.throws(() => roundDecimal(1, -1), RangeError)
})

async function workbookBytes(sheets) {
  const workbook = new ExcelJS.Workbook()
  for (const { name, headers, rows = [], configure } of sheets) {
    const sheet = workbook.addWorksheet(name)
    sheet.addRow(headers)
    rows.forEach((row) => sheet.addRow(row))
    configure?.(sheet, workbook)
  }
  return new Uint8Array(await workbook.xlsx.writeBuffer()).buffer
}

const laborBook = (rows, configure) => workbookBytes([{
  name: 'Labor', headers: CUSTOM_COST_EXCEL_HEADERS.labor, rows, configure,
}])
const materialBook = (rows, configure) => workbookBytes([{
  name: 'Materials', headers: CUSTOM_COST_EXCEL_HEADERS.material, rows, configure,
}])

test('labor template starts with a blank import sheet and parser ignores illustrative instructions', async () => {
  const template = await customCostExcelTemplate('labor', equipment)
  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(template)
  assert.equal(workbook.worksheets[0].name, 'Labor')
  assert.deepEqual(workbook.worksheets[0].getRow(1).values.slice(1), [...CUSTOM_COST_EXCEL_HEADERS.labor])
  assert.equal(workbook.worksheets[0].getCell('A2').value, null)
  assert.equal(workbook.worksheets[1].name, 'Instructions')
  const guidance = workbook.worksheets[1].getColumn(2).values.join('\n')
  assert.match(guidance, /Shared Across Package/)
  assert.match(String(workbook.worksheets[1].getCell('A10').value), /not imported/i)

  workbook.worksheets[0].addRow(['00001234', 2, 0, 1.5, 0, 0, 0])
  const parsed = await readCustomCostExcel(
    new Uint8Array(await workbook.xlsx.writeBuffer()).buffer, 'labor', 'en', packageId, equipment, 10,
  )
  assert.deepEqual(parsed.map(({ packageId: pkg, equipmentNumber, role, time, hours }) =>
    ({ packageId: pkg, equipmentNumber, role, time, hours })), [
    { packageId, equipmentNumber: '00001234', role: 126110000, time: 126110000, hours: 2 },
    { packageId, equipmentNumber: '00001234', role: 126110001, time: 126110000, hours: 1.5 },
  ])
  assert.ok(parsed.every((line) => /^[0-9a-f-]{36}$/i.test(line.id)))
})

test('labor expands each positive role and shift without merging duplicate equipment rows', async () => {
  const bytes = await laborBook([
    ['UNIT-7', 0, 3.25, 1, 0, 0, 2],
    ['UNIT-7', 1, 0, 0, 0, 0, 0],
  ])
  const lines = await readCustomCostExcel(bytes, 'labor', 'en', packageId, equipment, 5)
  assert.deepEqual(lines.map(({ role, time, hours }) => ({ role, time, hours })), [
    { role: 126110000, time: 126110001, hours: 3.25 },
    { role: 126110001, time: 126110000, hours: 1 },
    { role: 126110002, time: 126110001, hours: 2 },
    { role: 126110000, time: 126110000, hours: 1 },
  ])
  assert.deepEqual(lines.map((line) => line.equipmentNumber), Array(4).fill('UNIT-7'))
})

test('labor and material accept Shared Across Package as a package-wide equipment value', async () => {
  const labor = await readCustomCostExcel(
    await laborBook([['Shared Across Package', 2, 0, 1.5, 0, 0, 0]]),
    'labor', 'en', packageId, equipment, 10,
  )
  assert.equal(labor.length, 2)
  assert.deepEqual(labor.map((line) => line.equipmentNumber), ['', ''])

  const materials = await readCustomCostExcel(
    await materialBook([['Shared Across Package', 'Bearing', 'Supplier', 'Non-KONE', 'P-1', 3, 12.35]]),
    'material', 'en', packageId, equipment, 10,
  )
  assert.equal(materials.length, 1)
  assert.equal(materials[0].equipmentNumber, '')
})

test('labor validates expanded line budgets, equipment text, and numeric identifier formatting', async () => {
  await assert.rejects(async () => readCustomCostExcel(
    await laborBook([['UNIT-7', 1, 1, 1, 0, 0, 0]]), 'labor', 'en', packageId, equipment, 2,
  ), /line limit/)
  await assert.rejects(async () => readCustomCostExcel(
    await laborBook([['UNKNOWN', 1, 0, 0, 0, 0, 0]]), 'labor', 'en', packageId, equipment, 10,
  ), /not in the selected package/)
  await assert.rejects(async () => readCustomCostExcel(
    await laborBook([[' 00001234 ', 1, 0, 0, 0, 0, 0]]), 'labor', 'en', packageId, equipment, 10,
  ), /no whitespace/)
  const formatted = await laborBook([[1234, 2, 0, 0, 0, 0, 0]], (sheet) => { sheet.getCell('A2').numFmt = '00000000' })
  assert.equal((await readCustomCostExcel(formatted, 'labor', 'en', packageId, equipment, 10))[0].equipmentNumber, '00001234')
})

test('material template roundtrips manual rows and leaves KONE pricing to catalog resolution', async () => {
  const template = await customCostExcelTemplate('material', equipment)
  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(template)
  assert.equal(workbook.worksheets[0].name, 'Materials')
  assert.deepEqual(workbook.worksheets[0].getRow(1).values.slice(1), [
    'Equipment Number', 'Material Description', 'Description spacer 1', 'Description spacer 2',
    'Vendor Name', 'Part Mfg', 'Part #', 'Quantity', 'Unit Cost', 'Source Total Cost (not imported)', 'Unit Sell Price', 'Unlisted Part',
  ])
  assert.equal(workbook.worksheets[0].getCell('K1').value, 'Unit Sell Price')
  assert.equal(workbook.worksheets[0].getCell('A2').value, null)
  const exampleRows = workbook.worksheets[1].getColumn(1).values
  assert.equal(exampleRows.find((value) => value === 'EXAMPLE-ONLY-001'), 'EXAMPLE-ONLY-001')
  workbook.worksheets[0].addRow(['00001234', 'Pump', '', '', 'Acme', 'Non-KONE', 'PN-01', 2, 12.35, 24.7, 18])
  workbook.worksheets[0].addRow(['UNIT-7', '', '', '', '', 'kOnE', '00042', 1])
  const materialGuidance = workbook.worksheets[1].getColumn(2).values.join('\n')
  assert.match(materialGuidance, /MD04 Unit Cost and VK13 Unit Price.*not template columns/)
  const lines = await readCustomCostExcel(
    new Uint8Array(await workbook.xlsx.writeBuffer()).buffer, 'material', 'en', packageId, equipment, 2,
  )
  assert.deepEqual(lines.map((line) => ({
    packageId: line.packageId, equipmentNumber: line.equipmentNumber, description: line.description,
    vendor: line.vendor, part: line.part, quantity: line.quantity, unitCost: line.unitCost,
    partType: line.partType, pricingSource: line.pricingSource, catalogPartId: line.catalogPartId,
    refreshPart: line.refreshPart,
  })), [
    { packageId, equipmentNumber: '00001234', description: 'Pump', vendor: 'Acme', part: 'PN-01',
      quantity: 2, unitCost: 12.35, partType: 'non-kone', pricingSource: 'manual', catalogPartId: undefined, refreshPart: undefined },
    { packageId, equipmentNumber: 'UNIT-7', description: '', vendor: '', part: '00042',
      quantity: 1, unitCost: 0, partType: 'kone', pricingSource: undefined, catalogPartId: undefined, refreshPart: undefined },
  ])
  assert.equal(lines[0].sellingPrice, 18)
})

test('pasted source columns retain vendor and manufacturer, ignore total and round cost', async () => {
  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(await customCostExcelTemplate('material', equipment))
  const sheet = workbook.worksheets[0]
  sheet.addRow(['UNIT-7', 'Bearing', '', '', 'Supplier', 'Non-KONE', 'P-1', 3, 166.66666666666666, 500])
  const parse = async () => readCustomCostExcel(new Uint8Array(await workbook.xlsx.writeBuffer()).buffer,
    'material', 'en', packageId, equipment, 10)
  const [line] = await parse()
  assert.equal(line.vendor, 'Supplier')
  assert.equal(line.partType, 'non-kone')
  assert.equal(line.unitCost, 166.6666666667)
  assert.equal(line.sellingPrice, undefined)
  sheet.getCell('C2').value = 'unexpected'
  await assert.rejects(parse, /spacer columns must be blank/)
})

test('imported costs reject values outside bounds even when decimal text rounds to the limit', async () => {
  for (const cost of ['1000000000.00000000001', '0.00000000001', 'not-a-number']) {
    await assert.rejects(async () => readCustomCostExcel(
      await materialBook([['UNIT-7', 'Bearing', '', 'Non-KONE', 'P-1', 1, cost]]),
      'material', 'en', packageId, equipment, 10), /Unit Cost/)
  }
  const [midpoint] = await readCustomCostExcel(
    await materialBook([['UNIT-7', 'Bearing', '', 'Non-KONE', 'P-1', 1, '1.23456789015']]),
    'material', 'en', packageId, equipment, 10)
  assert.equal(midpoint.unitCost, 1.2345678902)
})

test('KONE workbook amounts are optional independent overrides and old workbooks still accept zero cost', async () => {
  const kone = ['UNIT-7', '', '', 'KONE', '00042', 1]
  const bytes = await materialBook([
    [...kone, 0.0000000001, '12.1234567890'],
    [...kone, '', 1000000000],
    [...kone, '3.56789', ''],
  ])
  const parse = (file) => readCustomCostExcel(file, 'material', 'en', packageId, equipment, 10)
  const amounts = (rows) => rows.map(({ unitCost, sellingPrice }) => [unitCost, sellingPrice])
  assert.deepEqual(amounts(await parse(bytes)), [[1e-10, 12.123456789], [0, 1000000000], [3.56789, undefined]])

  const legacy = await workbookBytes([{ name: 'Materials', headers: CUSTOM_COST_EXCEL_HEADERS.material.slice(0, -2),
    rows: [[...kone, 0], [...kone, '0.00'], kone] }])
  assert.deepEqual(amounts(await parse(legacy)), [[0, undefined], [0, undefined], [0, undefined]])
})

test('materials require correct manufacturer, complete manual details and safe numeric values', async () => {
  const badRows = [
    ['UNIT-7', 'Description', 'Vendor', 'Other', 'P-1', 1, 2],
    ['UNIT-7', 'Description', 'Vendor', 'Non-KONE', '', 1, 2],
    ['UNIT-7', '', 'Vendor', 'Non-KONE', 'P-1', 1, 2],
    ['UNIT-7', 'Description', 'Vendor', 'Non-KONE', 'P-1', 1.5, 2],
    ['UNIT-7', 'Description', 'Vendor', 'Non-KONE', 'P-1', 100001, 2],
    ['UNIT-7', 'Description', 'Vendor', 'Non-KONE', 'P-1', 1, 0],
    ['UNIT-7', 'Description', 'Vendor', 'Non-KONE', 'P-1', 1, '0'],
    ['UNIT-7', '', '', 'KONE', 'P-1', 1, 0],
    ['UNIT-7', '', '', 'KONE', 'P-1', 1, 0.00000000001],
    ['UNIT-7', '', '', 'KONE', 'P-1', 0, 0],
  ]
  for (const row of badRows) {
    await assert.rejects(
      async () => readCustomCostExcel(await materialBook([row]), 'material', 'en', packageId, equipment, 10),
      /Row 2/,
    )
  }
  const optionalVendor = await readCustomCostExcel(
    await materialBook([['UNIT-7', 'Description', '', 'Non-KONE', 'P-1', 1, 2]]),
    'material', 'en', packageId, equipment, 1)
  assert.equal(optionalVendor[0].vendor, '')
  const formattedPart = await readCustomCostExcel(
    await materialBook([['UNIT-7', 'Description', '', 'Non-KONE', 42, 1, 1.15]],
      sheet => { sheet.getCell('E2').numFmt = '000000' }),
    'material', 'en', packageId, equipment, 1)
  assert.equal(formattedPart[0].part, '000042')
  assert.equal(formattedPart[0].unitCost, 1.15)
})

test('Unlisted Part imports unlisted KONE and Non-KONE rows and rejects incomplete or ambiguous ones', async () => {
  const parse = async (rows, headers) => readCustomCostExcel(
    headers ? await workbookBytes([{ name: 'Materials', headers, rows }]) : await materialBook(rows),
    'material', 'en', packageId, equipment, 10)
  const [kone, nonKone] = await parse([
    ['UNIT-7', 'Special gear', '', 'KONE', 'NOT-IN-CATALOG', 2, '12.5', '30', 'Yes'],
    ['UNIT-7', 'Pump', '', 'Non-KONE', 'P-1', 1, 5, '', 'Yes'],
  ])
  assert.deepEqual([kone.partType, kone.pricingSource, kone.markupPercent, kone.unitCost, kone.sellingPrice, kone.catalogPartId],
    ['kone', 'manual', 10, 12.5, 30, undefined])
  assert.deepEqual([nonKone.partType, nonKone.pricingSource, nonKone.markupPercent], ['non-kone', 'manual', undefined])
  const [listed] = await parse([['UNIT-7', '', '', 'KONE', '00042', 1, '', '', 'No']])
  assert.equal(listed.pricingSource, undefined)
  const [blank] = await parse([['UNIT-7', '', '', 'KONE', '00042', 1]])
  assert.equal(blank.pricingSource, undefined)
  const [unpricedKone] = await parse([
    ['UNIT-7', 'Gear', '', 'KONE', 'P-1', 1, 12, 0, 'Yes'],
  ])
  assert.equal(unpricedKone.sellingPrice, undefined)
  const eightColumns = CUSTOM_COST_EXCEL_HEADERS.material.slice(0, -1)
  assert.equal((await parse([['UNIT-7', 'Pump', '', 'Non-KONE', 'P-1', 1, 5]], eightColumns)).length, 1)

  for (const [row, message] of [
    [['UNIT-7', '', '', 'KONE', 'P-1', 1, 12, 30, 'Yes'], /Material Description/],
    [['UNIT-7', 'Gear', '', 'KONE', 'P-1', 1, '', 30, 'Yes'], /Unit Cost is required/],

    [['UNIT-7', 'Pump', '', 'Non-KONE', 'P-1', 1, 5, '', 'No'], /always entered manually/],
    [['UNIT-7', 'Pump', '', 'Non-KONE', 'P-1', 1, 5, '', 'Maybe'], /Yes, No or blank/],
  ]) await assert.rejects(() => parse([row]), message)
  const [manualWithPrice] = await parse([['UNIT-7', 'Pump', '', 'Non-KONE', 'P-1', 1, 5, 6, 'Yes']])
  assert.equal(manualWithPrice.sellingPrice, 6)
})

test('rejects invalid sell prices and untrusted catalog columns while accepting manual Non-KONE price', async () => {
  for (const price of [-1, 1000000001, 0.00000000001, { formula: '1+1', result: 2 }]) {
    const bytes = await materialBook([['UNIT-7', '', '', 'KONE', 'P-1', 1, '', price]])
    await assert.rejects(() => readCustomCostExcel(bytes, 'material', 'fr', packageId, equipment, 10), /Ligne 2/)
  }
  const manual = await materialBook([['UNIT-7', 'Bearing', '', 'Non-KONE', 'P-1', 1, 2, 3]])
  assert.equal((await readCustomCostExcel(manual, 'material', 'en', packageId, equipment, 10))[0].sellingPrice, 3)
  for (const header of ['MD04 Unit Cost', 'VK13 Unit Price']) {
    const bytes = await workbookBytes([{ name: 'Materials', headers: [...CUSTOM_COST_EXCEL_HEADERS.material, header] }])
    await assert.rejects(() => readCustomCostExcel(bytes, 'material', 'en', packageId, equipment, 10), /Unexpected column/)
  }
})

test('rejects duplicate, missing and unexpected headers and extra data worksheets', async () => {
  await assert.rejects(async () => readCustomCostExcel(
    await workbookBytes([{ name: 'Labor', headers: ['Equipment Number', ...CUSTOM_COST_EXCEL_HEADERS.labor.slice(1), 'Mystery'] }]),
    'labor', 'en', packageId, equipment, 10,
  ), /Unexpected column/)
  await assert.rejects(async () => readCustomCostExcel(
    await workbookBytes([{ name: 'Labor', headers: ['Equipment Number', ...CUSTOM_COST_EXCEL_HEADERS.labor.slice(1, 5), 'Mechanic ST'] }]),
    'labor', 'en', packageId, equipment, 10,
  ), /Duplicate column/)
  await assert.rejects(async () => readCustomCostExcel(
    await workbookBytes([{ name: 'Labor', headers: ['Equipment Number'] }]), 'labor', 'en', packageId, equipment, 10,
  ), /Missing column/)
  await assert.rejects(async () => readCustomCostExcel(
    await workbookBytes([
      { name: 'Labor', headers: CUSTOM_COST_EXCEL_HEADERS.labor },
      { name: 'Other', headers: ['Anything'] },
    ]), 'labor', 'en', packageId, equipment, 10,
  ), /one data worksheet/)
})

test('rejects formulas, hyperlinks, dates, errors, empty/corrupt workbooks and oversized uploads', async () => {
  for (const value of [
    { formula: '1+1', result: 2 },
    { text: 'linked', hyperlink: 'https://example.invalid' },
    new Date(),
    { error: '#N/A' },
  ]) {
    const bytes = await laborBook([['UNIT-7', value, 0, 0, 0, 0, 0]])
    await assert.rejects(() => readCustomCostExcel(bytes, 'labor', 'en', packageId, equipment, 10), /Row 2/)
  }
  await assert.rejects(() => readCustomCostExcel(new ArrayBuffer(4), 'labor', 'en', packageId, equipment, 10), /valid, unprotected/)
  await assert.rejects(async () => readCustomCostExcel(
    new ArrayBuffer(MAX_CUSTOM_COST_EXCEL_BYTES + 1), 'labor', 'en', packageId, equipment, 10,
  ), /5 MB/)
  await assert.rejects(async () => readCustomCostExcel(
    await laborBook([]), 'labor', 'en', packageId, equipment, 10,
  ), /no positive hours/)
  await assert.rejects(async () => readCustomCostExcel(
    await workbookBytes([{ name: 'Labor', headers: CUSTOM_COST_EXCEL_HEADERS.labor }]), 'labor', 'en', packageId, equipment, 10,
  ), /no positive hours/)
})

test('hours, row limits and French diagnostics are checked atomically', async () => {
  for (const invalid of [-1, 100000.01, 100001, '100000.000000000001', 'one', 0.001]) {
    await assert.rejects(async () => readCustomCostExcel(
      await laborBook([['UNIT-7', invalid, 0, 0, 0, 0, 0]]), 'labor', 'en', packageId, equipment, 10,
    ), /Row 2/)
  }
  await assert.rejects(async () => readCustomCostExcel(
    await laborBook([['UNIT-7', 1, 0, 0, 0, 0, 0], ['NOT-SELECTED', 2, 0, 0, 0, 0, 0]]),
    'labor', 'fr', packageId, equipment, 10,
  ), /Ligne 3/)
  await assert.rejects(async () => readCustomCostExcel(
    await laborBook([['UNIT-7', 1, 1, 0, 0, 0, 0]]), 'labor', 'fr', packageId, equipment, 1,
  ), /limite de lignes/)
})

test('labor import rounds supplied three-decimal hours to cents and never silently drops positive hours', async () => {
  const rows = await readCustomCostExcel(await laborBook([
    ['UNIT-7', 15.125, 25.207, '11.5', '19.167', 0, ''],
  ]), 'labor', 'en', packageId, equipment, 10)
  assert.deepEqual(rows.map(row => row.hours), [15.13, 25.21, 11.5, 19.17])
  for (const tiny of [0.001, `0.${'0'.repeat(400)}1`])
    await assert.rejects(async () => readCustomCostExcel(
      await laborBook([['UNIT-7', 2, tiny, 0, 0, 0, 0]]),
      'labor', 'en', packageId, equipment, 10), /rounds to zero/)
})

test('selling price imports round more than ten decimals with midpoint away from zero', async () => {
  const rows = await readCustomCostExcel(await materialBook([
    ['UNIT-7', 'Bearing', '', 'Non-KONE', 'P-1', 1, 2, '1.23456789015'],
    ['UNIT-7', '', '', 'KONE', 'P-2', 1, '', 166.66666666666666],
  ]), 'material', 'en', packageId, equipment, 10)
  assert.deepEqual(rows.map(row => row.sellingPrice), [1.2345678902, 166.6666666667])
})
