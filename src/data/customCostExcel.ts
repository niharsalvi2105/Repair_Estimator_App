import type { Cell, Worksheet } from 'exceljs'
import type { DraftLabor, DraftMaterial } from './draftContract'
import { validCatalogUnitAmount } from './customMaterialCosts.ts'
import { roundDecimal } from './decimalRounding.ts'

export type CustomCostKind = 'labor' | 'material'

export const SHARED_ACROSS_PACKAGE = 'Shared Across Package'

export const CUSTOM_COST_EXCEL_HEADERS: Record<CustomCostKind, readonly string[]> = {
  labor: ['Equipment Number', 'Mechanic ST', 'Mechanic DT', 'Helper ST', 'Helper DT', 'Adjuster ST', 'Adjuster DT'],
  material: ['Equipment Number', 'Material Description', 'Vendor Name', 'Part Mfg', 'Part #', 'Quantity', 'Unit Cost', 'Unit Sell Price', 'Unlisted Part'],
}
const MATERIAL_COPY_HEADERS = [
  'Equipment Number', 'Material Description', 'Description spacer 1', 'Description spacer 2',
  'Vendor Name', 'Part Mfg', 'Part #', 'Quantity', 'Unit Cost', 'Source Total Cost (not imported)', 'Unit Sell Price', 'Unlisted Part',
] as const
export const MAX_CUSTOM_COST_EXCEL_BYTES = 5 * 1024 * 1024

type Language = 'en' | 'fr'

function fail(language: Language, en: string, fr: string): never {
  throw new Error(language === 'fr' ? fr : en)
}

function cellText(cell: Cell, language: Language, row: number): string {
  const value = cell.value
  if (value == null) return ''
  if (typeof value === 'string') return value
  if (typeof value === 'number' && Number.isFinite(value)) return String(value)
  return fail(language,
    `Row ${row}: use plain text or numbers, not formulas, dates, links or errors.`,
    `Ligne ${row} : utilisez du texte ou des nombres, sans formules, dates, liens ni erreurs.`)
}

function equipmentNumber(cell: Cell, language: Language, row: number, label = 'Equipment Number'): string {
  const value = cell.value
  if (typeof value === 'string') return value
  if (typeof value !== 'number' || !Number.isSafeInteger(value) || value < 0 || String(value).length > 15)
    return fail(language,
      `Row ${row}: store ${label} as text to preserve its exact value.`,
      `Ligne ${row} : enregistrez ${label} comme texte pour préserver sa valeur exacte.`)
  if (/^0+$/.test(cell.numFmt)) return String(value).padStart(cell.numFmt.length, '0')
  return String(value)
}

function normalizeEquipmentNumber(value: string): string {
  if (value.trim().toLowerCase() === SHARED_ACROSS_PACKAGE.toLowerCase()) return ''
  return value
}

function numberValue(value: string, language: Language, row: number, label: string, max: number, required: boolean): number {
  if (!value && !required) return 0
  if (!/^\d+(?:\.\d+)?$/.test(value))
    return fail(language, `Row ${row}: ${label} must be a nonnegative number.`,
      `Ligne ${row} : ${label} doit être un nombre positif ou nul.`)
  const number = Number(value)
  const [whole, fraction = ''] = value.split('.')
  if (!Number.isFinite(number) || number < 0 || number > max ||
    (Number(whole) === max && /[1-9]/.test(fraction)))
    return fail(language, `Row ${row}: ${label} must be from 0 to ${max}.`,
      `Ligne ${row} : ${label} doit être compris entre 0 et ${max}.`)
  if (required && number === 0)
    return fail(language, `Row ${row}: ${label} must be greater than 0.`,
      `Ligne ${row} : ${label} doit être supérieur à 0.`)
  return roundDecimal(value, 2)
}

function decimalCellValue(cell: Cell, language: Language, row: number, label: string, max: number, required: boolean): number {
  const value = cellText(cell, language, row)
  if (typeof cell.value === 'number') {
    const number = cell.value
    const rounded = roundDecimal(number, 2)
    if (number < 0 || number > max)
      return fail(language, `Row ${row}: ${label} must be from 0 to ${max}.`,
        `Ligne ${row} : ${label} doit être compris entre 0 et ${max}.`)
    if (required && number === 0)
      return fail(language, `Row ${row}: ${label} must be greater than 0.`,
        `Ligne ${row} : ${label} doit être supérieur à 0.`)
    return rounded
  }
  return numberValue(value, language, row, label, max, required)
}

function quantityValue(cell: Cell, language: Language, row: number): number {
  const value = cellText(cell, language, row)
  if (!/^\d+$/.test(value))
    return fail(language, `Row ${row}: Quantity must be a whole number from 1 to 100000.`,
      `Ligne ${row} : Quantity doit être un entier de 1 à 100000.`)
  const quantity = Number(value)
  if (!Number.isSafeInteger(quantity) || quantity < 1 || quantity > 100000)
    return fail(language, `Row ${row}: Quantity must be a whole number from 1 to 100000.`,
      `Ligne ${row} : Quantity doit être un entier de 1 à 100000.`)
  return quantity
}

function importedAmount(cell: Cell, language: Language, row: number, required: boolean, legacyZero = false, label = 'Unit Cost'): number | undefined {
  const text = cellText(cell, language, row).trim()
  if (!text || (legacyZero && /^0+(?:\.0+)?$/.test(text))) {
    if (!required) return undefined
    return fail(language, `Row ${row}: ${label} is required.`, `Ligne ${row} : ${label} est requis.`)
  }
  if (typeof cell.value !== 'number' && !/^\d+(?:\.\d+)?$/.test(text))
    return fail(language, `Row ${row}: ${label} must be a positive number.`, `Ligne ${row} : ${label} doit être un nombre positif.`)
  const amount = Number(text)
  if (!Number.isFinite(amount) || amount <= 0 || amount > 1000000000)
    return fail(language, `Row ${row}: ${label} must be positive and no greater than 1000000000.`,
      `Ligne ${row} : ${label} doit être positif et inférieur ou égal à 1000000000.`)
  const [whole, fraction = ''] = text.split('.')
  const exceedsTextLimit = typeof cell.value === 'string' && (BigInt(whole) > 1000000000n ||
    (BigInt(whole) === 1000000000n && /[1-9]/.test(fraction)))
  if (exceedsTextLimit)
    return fail(language, `Row ${row}: ${label} must be positive and no greater than 1000000000.`,
      `Ligne ${row} : ${label} doit être positif et inférieur ou égal à 1000000000.`)
  const rounded = roundDecimal(text, 10)
  if (!validCatalogUnitAmount(rounded))
    return fail(language, `Row ${row}: ${label} rounds to zero at ten decimal places.`,
      `Ligne ${row} : ${label} s’arrondit à zéro à dix décimales.`)
  return rounded
}

function getHeaderPositions(sheet: Worksheet, kind: CustomCostKind, language: Language): Map<string, number> {
  const positions = new Map<string, number>()
  sheet.getRow(1).eachCell((cell, column) => {
    const header = cellText(cell, language, 1).trim().toLowerCase()
    if (positions.has(header))
      fail(language, `Duplicate column: ${header || '(blank)'}.`, `Colonne en double : ${header || '(vide)'}.`)
    positions.set(header, column)
  })
  const expected = CUSTOM_COST_EXCEL_HEADERS[kind]
  for (const header of expected) {
    if (header === 'Unit Sell Price' || header === 'Unlisted Part') continue
    if (!positions.has(header.toLowerCase()))
      fail(language,
        `Missing column "${header}". Use the ${kind} template.`,
        `Colonne "${header}" manquante. Utilisez le modèle ${kind === 'labor' ? 'de main-d’œuvre' : 'de matériaux'}.`)
  }
  const allowed = new Set((kind === 'material' ? MATERIAL_COPY_HEADERS : expected).map((header) => header.toLowerCase()))
  for (const header of positions.keys()) {
    if (!allowed.has(header))
      fail(language, `Unexpected column: ${header || '(blank)'}.`,
        `Colonne inattendue : ${header || '(vide)'}.`)
  }
  return positions
}

function validateDataColumns(sheet: Worksheet, positions: Map<string, number>, language: Language): void {
  const knownColumns = new Set(positions.values())
  sheet.eachRow((row, rowNumber) => {
    if (rowNumber === 1) return
    row.eachCell((cell, column) => {
      cellText(cell, language, rowNumber)
      if ([positions.get('description spacer 1'), positions.get('description spacer 2')].includes(column) &&
          cell.value != null && cellText(cell, language, rowNumber).trim())
        fail(language, `Row ${rowNumber}: description spacer columns must be blank.`,
          `Ligne ${rowNumber} : les colonnes d’espacement de description doivent être vides.`)
      if (!knownColumns.has(column) && cell.value != null)
        fail(language, `Row ${rowNumber}: data appears under a blank column heading.`,
          `Ligne ${rowNumber} : des données apparaissent sous un en-tête de colonne vide.`)
    })
  })
}

function laborRows(sheet: Worksheet, positions: Map<string, number>, language: Language, packageId: string,
  allowedEquipment: string[], maxLines: number): DraftLabor[] {
  const entries: DraftLabor[] = []
  const equipmentColumn = positions.get('equipment number')!
  const roles = [
    { header: 'mechanic st', role: 126110000, time: 126110000 },
    { header: 'mechanic dt', role: 126110000, time: 126110001 },
    { header: 'helper st', role: 126110001, time: 126110000 },
    { header: 'helper dt', role: 126110001, time: 126110001 },
    { header: 'adjuster st', role: 126110002, time: 126110000 },
    { header: 'adjuster dt', role: 126110002, time: 126110001 },
  ]
  sheet.eachRow((row, rowNumber) => {
    if (rowNumber === 1) return
    const values = roles.map(({ header }) => cellText(row.getCell(positions.get(header)!), language, rowNumber))
    if (values.every((value) => !value || value === '0')) return
    const number = normalizeEquipmentNumber(equipmentNumber(row.getCell(equipmentColumn), language, rowNumber))
    if (number !== '' && (!number || /\s/.test(number) || number.length > 20))
      fail(language, `Row ${rowNumber}: Equipment Number is required, must contain no whitespace and allow at most 20 characters.`,
        `Ligne ${rowNumber} : Equipment Number est requis, sans espace et avec 20 caractères maximum.`)
    else if (number !== '' && !allowedEquipment.includes(number))
      fail(language, `Row ${rowNumber}: Equipment Number "${number}" is not in the selected package.`,
        `Ligne ${rowNumber} : Equipment Number "${number}" ne fait pas partie du forfait sélectionné.`)
    values.forEach((_, index) => {
      const hours = decimalCellValue(row.getCell(positions.get(roles[index].header)!), language, rowNumber,
        roles[index].header, 100000, false)
      if (hours === 0 && /[1-9]/.test(values[index]))
        fail(language, `Row ${rowNumber}: ${roles[index].header} rounds to zero at two decimal places.`,
          `Ligne ${rowNumber} : ${roles[index].header} s’arrondit à zéro à deux décimales.`)
      if (hours > 0) {
        entries.push({
          id: globalThis.crypto.randomUUID(),
          packageId,
          equipmentNumber: number,
          role: roles[index].role,
          time: roles[index].time,
          hours,
        })
        if (entries.length > maxLines)
          fail(language, `The workbook exceeds the remaining line limit (${maxLines}).`,
            `Le classeur dépasse la limite de lignes restante (${maxLines}).`)
      }
    })
  })
  if (!entries.length) fail(language, 'The labor worksheet contains no positive hours.', 'La feuille de main-d’œuvre ne contient aucune heure positive.')
  return entries
}

function materialRows(sheet: Worksheet, positions: Map<string, number>, language: Language, packageId: string,
  allowedEquipment: string[], maxLines: number): DraftMaterial[] {
  const entries: DraftMaterial[] = []
  const column = (header: string) => positions.get(header.toLowerCase())!
  const sellPriceColumn = positions.get('unit sell price')
  const unlistedColumn = positions.get('unlisted part')
  sheet.eachRow((row, rowNumber) => {
    if (rowNumber === 1) return
    const fields = ['material description', 'vendor name', 'part mfg', 'part #', 'quantity', 'unit cost']
    const values = fields.map((header) => cellText(row.getCell(column(header)), language, rowNumber))
    const sellPriceCell = sellPriceColumn === undefined ? undefined : row.getCell(sellPriceColumn)
    const hasSellPrice = sellPriceCell && cellText(sellPriceCell, language, rowNumber).trim() !== ''
    const unlistedText = unlistedColumn === undefined ? '' : cellText(row.getCell(unlistedColumn), language, rowNumber).trim().toLowerCase()
    if (!hasSellPrice && !unlistedText && values.every((value) => !value.trim())) return
    if (unlistedText && unlistedText !== 'yes' && unlistedText !== 'no')
      fail(language, `Row ${rowNumber}: Unlisted Part must be Yes, No or blank.`,
        `Ligne ${rowNumber} : Unlisted Part doit être Yes, No ou vide.`)
    const unlisted = unlistedText === 'yes'
    const number = normalizeEquipmentNumber(equipmentNumber(row.getCell(column('equipment number')), language, rowNumber))
    if (number !== '' && (!number || /\s/.test(number) || number.length > 20))
      fail(language, `Row ${rowNumber}: Equipment Number is required, must contain no whitespace and allow at most 20 characters.`,
        `Ligne ${rowNumber} : Equipment Number est requis, sans espace et avec 20 caractères maximum.`)
    if (number !== '' && !allowedEquipment.includes(number))
      fail(language, `Row ${rowNumber}: Equipment Number "${number}" is not in the selected package.`,
        `Ligne ${rowNumber} : Equipment Number "${number}" ne fait pas partie du forfait sélectionné.`)

    const [description, vendor, partMfg] = values.slice(0, 3).map((value) => value.trim())
    const part = equipmentNumber(row.getCell(column('part #')), language, rowNumber, 'Part #').trim()
    const manufacturer = partMfg.toLowerCase()
    if (manufacturer !== 'kone' && manufacturer !== 'non-kone')
      fail(language, `Row ${rowNumber}: Part Mfg must be KONE or Non-KONE.`,
        `Ligne ${rowNumber} : Part Mfg doit être KONE ou Non-KONE.`)
    if (!part || part.length > 100)
      fail(language, `Row ${rowNumber}: Part # is required and allows at most 100 characters.`,
        `Ligne ${rowNumber} : Part # est requis et accepte 100 caractères maximum.`)
    if (description.length > 2000 || vendor.length > 100)
      fail(language, `Row ${rowNumber}: Material Description allows 2000 characters and Vendor Name allows 100.`,
        `Ligne ${rowNumber} : Material Description accepte 2000 caractères et Vendor Name 100.`)

    const quantity = quantityValue(row.getCell(column('quantity')), language, rowNumber)
    const isKone = manufacturer === 'kone'
    if (!isKone && unlistedText === 'no')
      fail(language, `Row ${rowNumber}: Non-KONE materials are always entered manually. Leave Unlisted Part blank or enter Yes.`,
        `Ligne ${rowNumber} : les matériaux Non-KONE sont toujours saisis manuellement. Laissez Unlisted Part vide ou entrez Yes.`)
    const unlistedKone = isKone && unlisted
    const costCell = row.getCell(column('unit cost'))
    const unitCost = importedAmount(costCell, language, rowNumber, !isKone || unlistedKone,
      isKone && !unlistedKone && sellPriceColumn === undefined) ?? 0
    const sellingPrice = sellPriceCell && hasSellPrice
      ? importedAmount(sellPriceCell, language, rowNumber, false, true, 'Unit Sell Price')
      : undefined
    if ((!isKone || unlistedKone) && !description)
      fail(language, `Row ${rowNumber}: ${isKone ? 'Unlisted KONE' : 'Non-KONE'} materials require Material Description.`,
        `Ligne ${rowNumber} : les matériaux ${isKone ? 'KONE non répertoriés' : 'Non-KONE'} exigent Material Description.`)

    entries.push({
      id: globalThis.crypto.randomUUID(),
      packageId,
      equipmentNumber: number,
      description,
      vendor,
      part,
      quantity,
      unitCost,
      ...(sellingPrice === undefined ? {} : { sellingPrice }),
      partType: isKone ? 'kone' : 'non-kone',
      ...(!isKone || unlistedKone ? { pricingSource: 'manual' as const } : {}),
      ...(unlistedKone ? { markupPercent: 10 } : {}),
    })
    if (entries.length > maxLines)
      fail(language, `The workbook exceeds the remaining line limit (${maxLines}).`,
        `Le classeur dépasse la limite de lignes restante (${maxLines}).`)
  })
  if (!entries.length) fail(language, 'The materials worksheet contains no material rows.', 'La feuille de matériaux ne contient aucune ligne de matériau.')
  return entries
}

export async function customCostExcelTemplate(kind: CustomCostKind, equipmentNumbers: string[]) {
  const { default: ExcelJS } = await import('exceljs')
  const workbook = new ExcelJS.Workbook()
  workbook.creator = 'Repair Estimator'
  workbook.subject = kind === 'labor' ? 'Labor import template' : 'Material import template'
  const sheet = workbook.addWorksheet(kind === 'labor' ? 'Labor' : 'Materials')
  const headers = kind === 'material' ? MATERIAL_COPY_HEADERS : CUSTOM_COST_EXCEL_HEADERS[kind]
  sheet.columns = headers.map((header, index) => ({
    header,
    width: index === 0 ? 23 : kind === 'labor' ? 18 : [1, 2, 3].includes(index) ? 25 : 16,
  }))
  sheet.getColumn(1).numFmt = '@'
  if (kind === 'material') sheet.getColumn(7).numFmt = '@'
  sheet.getRow(1).font = { bold: true, color: { argb: 'FFFFFFFF' }, size: 11 }
  sheet.getRow(1).fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF174A6E' } }
  sheet.getRow(1).alignment = { vertical: 'middle', wrapText: true }
  sheet.getRow(1).height = 30
  sheet.views = [{ state: 'frozen', ySplit: 1 }]
  sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: 1, column: headers.length } }
  for (let row = 2; row <= 101; row++) {
    sheet.getCell(row, 1).numFmt = '@'
    if (kind === 'labor') {
      for (let column = 2; column <= headers.length; column++) sheet.getCell(row, column).numFmt = '0.00'
    } else {
      sheet.getCell(row, 8).numFmt = '0'
      sheet.getCell(row, 9).numFmt = '0.00########'
      sheet.getCell(row, 11).numFmt = '0.00########'
      sheet.getCell(row, 6).dataValidation = { type: 'list', allowBlank: true, formulae: ['"KONE,Non-KONE"'] }
      sheet.getCell(row, 12).dataValidation = { type: 'list', allowBlank: true, formulae: ['"Yes,No"'] }
    }
  }

  const instructions = workbook.addWorksheet('Instructions')
  instructions.columns = sheet.columns.map(column => ({ width: column.width }))
  instructions.getColumn(1).numFmt = '@'
  const title = kind === 'labor' ? 'Labor import template' : 'Material import template'
  instructions.mergeCells(1, 1, 1, headers.length)
  instructions.getCell('A1').value = title
  instructions.getCell('A1').font = { bold: true, size: 16, color: { argb: 'FF174A6E' } }
  instructions.getCell('A3').value = 'How to use'
  instructions.getCell('A3').font = { bold: true, size: 12 }
  const guidance = kind === 'labor'
    ? [
      'Enter one equipment number per row, then enter hours in the matching role and shift columns.',
      'Enter "Shared Across Package" in Equipment Number to apply the labor across every equipment number in the selected package.',
      'Blank or zero hours are skipped. Hours are rounded to two decimal places; positive values that round to zero must be corrected.',
      'Each positive role/shift value imports as a separate labor line.',
      'Equipment Number must exactly match an item in the selected package; keep leading zeros.',
    ]
    : [
      'Enter one material per row and select KONE or Non-KONE in Part Mfg.',
      'Enter "Shared Across Package" in Equipment Number to apply the material across every equipment number in the selected package.',
      'Copy source columns B through J into B through J. The two description spacers must remain blank; Source Total Cost is ignored.',
      'Enter Unit Sell Price separately in column K. A positive effective selling price is required before saving; valid catalog VK13 may supply the default.',
      'Unlisted Part: enter Yes for an unlisted KONE part with description, positive cost and selling price; Non-KONE rows are manual and accept Yes or blank.',
      'Costs and prices round to ten decimals and must be positive and at most 1000000000. MD04 Unit Cost and VK13 Unit Price are read-only, not template columns.',
      'Equipment Number must exactly match an item in the selected package; keep leading zeros.',
    ]
  guidance.forEach((text, index) => {
    const row = index + 4
    instructions.getCell(row, 1).value = `${index + 1}.`
    instructions.mergeCells(row, 2, row, headers.length)
    instructions.getCell(row, 2).value = text
    instructions.getCell(row, 2).alignment = { wrapText: true, vertical: 'middle' }
    instructions.getRow(row).height = text.length > 150 ? 48 : 32
  })
  const exampleTitleRow = 4 + guidance.length + 1
  instructions.mergeCells(exampleTitleRow, 1, exampleTitleRow, headers.length)
  instructions.getCell(exampleTitleRow, 1).value = 'Illustrative example (not imported)'
  instructions.getCell(exampleTitleRow, 1).font = { bold: true, size: 12 }
  const exampleHeadersRow = exampleTitleRow + 1
  const exampleRow = exampleTitleRow + 2
  const exampleHeaders = [...headers]
  instructions.getRow(exampleHeadersRow).values = exampleHeaders
  instructions.getRow(exampleHeadersRow).font = { bold: true, color: { argb: 'FFFFFFFF' } }
  instructions.getRow(exampleHeadersRow).fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF477A96' } }
  instructions.getRow(exampleHeadersRow).alignment = { wrapText: true, vertical: 'middle' }
  instructions.getRow(exampleHeadersRow).height = 30
  instructions.getRow(exampleRow).values = kind === 'labor'
    ? ['EXAMPLE-ONLY-001', 2, 0, 1.5, 0, 0, 0]
    : ['EXAMPLE-ONLY-001', 'Illustrative bearing', '', '', 'Example Supplier', 'Non-KONE', 'EX-100', 2, 12.5, 25, 20]
  instructions.getRow(exampleRow).alignment = { wrapText: true }
  instructions.getRow(exampleRow).height = 32
  const equipmentTitleRow = exampleRow + 2
  instructions.mergeCells(equipmentTitleRow, 1, equipmentTitleRow, headers.length)
  instructions.getCell(equipmentTitleRow, 1).value = 'Equipment in the selected package'
  instructions.getCell(equipmentTitleRow, 1).font = { bold: true }
  if (equipmentNumbers.length) {
    equipmentNumbers.forEach((number, index) => { instructions.getCell(index + equipmentTitleRow + 1, 1).value = number })
  } else {
    instructions.getCell(equipmentTitleRow + 1, 1).value = '(No equipment selected)'
  }
  instructions.views = [{ state: 'frozen', ySplit: 1 }]
  return workbook.xlsx.writeBuffer()
}

export function readCustomCostExcel(
  data: ArrayBuffer, kind: 'labor', language: Language, packageId: string, allowedEquipment: string[], maxLines: number,
): Promise<DraftLabor[]>
export function readCustomCostExcel(
  data: ArrayBuffer, kind: 'material', language: Language, packageId: string, allowedEquipment: string[], maxLines: number,
): Promise<DraftMaterial[]>
export function readCustomCostExcel(
  data: ArrayBuffer, kind: CustomCostKind, language: Language, packageId: string, allowedEquipment: string[], maxLines: number,
): Promise<DraftLabor[] | DraftMaterial[]>
export async function readCustomCostExcel(
  data: ArrayBuffer, kind: CustomCostKind, language: Language, packageId: string, allowedEquipment: string[], maxLines: number,
): Promise<DraftLabor[] | DraftMaterial[]> {
  if (data.byteLength > MAX_CUSTOM_COST_EXCEL_BYTES)
    fail(language, 'The Excel file must be no larger than 5 MB.', 'Le fichier Excel ne doit pas dépasser 5 Mo.')
  if (!Number.isSafeInteger(maxLines) || maxLines < 0)
    fail(language, 'The remaining line limit is invalid.', 'La limite de lignes restante est invalide.')
  const { default: ExcelJS } = await import('exceljs')
  const workbook = new ExcelJS.Workbook()
  try {
    await workbook.xlsx.load(data)
  } catch {
    fail(language, 'Cannot read this workbook. Upload a valid, unprotected .xlsx file.',
      'Impossible de lire ce classeur. Téléversez un fichier .xlsx valide et non protégé.')
  }
  const dataSheets = workbook.worksheets.filter((sheet) => sheet.name !== 'Instructions')
  if (dataSheets.length !== 1)
    fail(language, 'Use one data worksheet and an optional sheet named Instructions.',
      'Utilisez une seule feuille de données et, au besoin, une feuille nommée Instructions.')
  const sheet = dataSheets[0]
  if (!sheet || sheet.actualRowCount === 0)
    fail(language, 'The worksheet is empty.', 'La feuille est vide.')
  const positions = getHeaderPositions(sheet, kind, language)
  validateDataColumns(sheet, positions, language)
  return kind === 'labor'
    ? laborRows(sheet, positions, language, packageId, allowedEquipment, maxLines)
    : materialRows(sheet, positions, language, packageId, allowedEquipment, maxLines)
}
