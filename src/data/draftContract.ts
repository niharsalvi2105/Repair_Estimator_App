import type { RequestInputs } from '../RequestFields'
import type { Market } from './estimateQuery'
import { validPackageEquipment } from './packageEquipment.ts'
import { parseContactMasterOptions, type ContactMasterOption } from './customerMasterContract.ts'
import { parseCatalogDetails, type CatalogDetails } from './partCatalogContract.ts'
import { isUnlistedKone, validCatalogUnitAmount } from './customMaterialCosts.ts'

export type DraftEquipment = {
  id: string; number: string; name: string; location: string; customer: string
  oem: string; age?: number | null; matched: boolean
}
export type DraftPackage = {
  id: string; number: string; nameEn: string; nameFr?: string | null
  scopeEn: string; scopeFr?: string | null; hours: number; material: number
  isCustom?: boolean; isTimeMaterial?: boolean
  materialBeforeMarkup?: number | null
  equipmentNumbers?: string[] | null
  allEquipment?: boolean
}
export type DraftLabor = { id: string; packageId?: string | null; equipmentNumber?: string | null; role: number; time: number; hours: number; rate?: number }
export type DraftMaterial = {
  id: string; packageId?: string | null; equipmentNumber?: string | null; description: string; vendor: string; part: string; quantity: number; unitCost: number
  partType?: 'kone' | 'non-kone' | null; catalogPartId?: string | null; markupPercent?: number | null
  catalogDetails?: CatalogDetails | null
  unitPrice?: number | null; sellingPrice?: number | null; unitCostOverride?: number; uom?: string | null; refreshPart?: boolean
  pricingSource?: 'package' | 'manual' | null
}
export const MAX_DRAFT_BYTES = 200000
export const MAX_SUBMISSION_BYTES = 900000
export const MAX_SUBMISSION_PDF_BASE64_CHARS = 600000
export const MAX_DRAFT_CHILD_OPERATIONS = 1000
export const EXPORT_DELIVERY_STATES = ['pending', 'generating', 'generated', 'sending', 'accepted', 'completed', 'failed', 'needs-review'] as const
export type ExportDeliveryState = typeof EXPORT_DELIVERY_STATES[number]
export type ExportDelivery = { requestId: string; state: ExportDeliveryState; workbookUrl?: string | null }
export type SubmissionPdfAttachment = { filename: string; attachmentBase64: string }
export function serializeDraft(input: unknown, maxBytes = MAX_DRAFT_BYTES): string {
  const json = JSON.stringify(input)
  if (new TextEncoder().encode(json).length > maxBytes)
    throw new Error(maxBytes === MAX_SUBMISSION_BYTES
      ? 'Submission with PDF exceeds the 900000-byte request budget. / La soumission avec PDF dépasse la limite de 900000 octets.'
      : 'Draft exceeds the 200000-byte request budget. / Le brouillon dépasse la limite de 200000 octets.')
  return json
}
export type DraftRecord = {
  mode: 'save' | 'load' | 'submit'; id: string; version: string | null; number?: string | null
  status?: 126110000 | 126110001 | 126110002
  title: string; branchId: string; stateId: string; equipmentTypeId: string; jobTypeId: string
  building: string; customer: string; email: string; phone: string; market: Market
  accountId?: string | null; accountNumber?: string | null; accountName?: string | null; contactId?: string | null
  contactMaster?: ContactMasterOption | null
  salesperson?: string | null
  pricingState?: string | null
  exportDelivery?: ExportDelivery | null
  submissionPdf?: SubmissionPdfAttachment
  fields: { key: string; value: string }[]; equipment: DraftEquipment[]; packages: DraftPackage[]
  laborLines?: DraftLabor[]; materialLines?: DraftMaterial[]
}
export function parseDraft(value: unknown): DraftRecord {
  if (!value || typeof value !== 'object') throw new Error('Invalid draft response.')
  const record = value as Partial<DraftRecord>
  if (typeof record.id !== 'string' || typeof record.version !== 'string' || !record.version
    || typeof record.title !== 'string' || typeof record.branchId !== 'string'
    || typeof record.stateId !== 'string' || typeof record.equipmentTypeId !== 'string'
    || typeof record.building !== 'string' || typeof record.customer !== 'string'
    || !nullableString(record.email) || !nullableString(record.phone) || !nullableString(record.jobTypeId)
    || !nullableString(record.accountId) || !nullableString(record.accountNumber) ||
      !nullableString(record.accountName) || !nullableString(record.contactId)
    || !nullableString(record.salesperson) || !nullableString(record.number)
    || !nullableString(record.pricingState)
    || (record.status != null && ![126110000, 126110001, 126110002].includes(record.status))
    || ![126110000, 126110001, 126110002].includes(record.market ?? -1)
    || !Array.isArray(record.fields) || !Array.isArray(record.equipment) || !Array.isArray(record.packages)) {
    throw new Error('The draft service returned incomplete data. Reload before editing.')
  }
  if (record.exportDelivery != null) {
    const delivery = record.exportDelivery
    if (typeof delivery !== 'object' || typeof delivery.requestId !== 'string' ||
      !/^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(delivery.requestId) ||
      !EXPORT_DELIVERY_STATES.includes(delivery.state) || !nullableString(delivery.workbookUrl) ||
      (delivery.state === 'completed' ? record.status !== 126110002 : record.status !== 126110000))
      throw new Error('Invalid submission delivery response. Reload before editing.')
    if (delivery.workbookUrl != null) {
      const url = new URL(delivery.workbookUrl)
      if (url.protocol !== 'https:' || url.hostname !== 'kone.sharepoint.com' || url.username || url.password ||
        url.search || url.hash || !url.pathname.startsWith('/sites/Automation_Testing62/Shared%20Documents/RepairEstimator/Generated/') ||
        !url.pathname.toLowerCase().endsWith('.xlsx'))
        throw new Error('Invalid submission workbook URL.')
    }
  }
  const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
  if (record.contactMaster != null) {
    const [contact] = parseContactMasterOptions({ contacts: [record.contactMaster] })
    if (contact.id !== record.contactId) throw new Error('Invalid draft Contact details.')
  }
  if ((record.accountId && !guidPattern.test(record.accountId)) ||
    (record.contactId && !guidPattern.test(record.contactId)) ||
    (record.contactId && !record.accountId) ||
    (record.accountId && (!record.accountNumber?.trim() || record.accountNumber.length > 50 ||
      !record.accountName?.trim() || record.accountName.length > 300)))
    throw new Error('The draft service returned invalid customer master references. Reload before editing.')
  if (record.equipment.length < 1 || record.packages.length < 1 ||
    record.packages.length + record.equipment.length + (record.laborLines?.length ?? 0) +
      (record.materialLines?.length ?? 0) > MAX_DRAFT_CHILD_OPERATIONS)
    throw new Error('Invalid draft selection counts.')
  if (new Set(record.fields.map((f) => f?.key)).size !== record.fields.length) throw new Error('Duplicate draft input.')
  for (const field of record.fields) {
    if (!field || typeof field.key !== 'string' || typeof field.value !== 'string') throw new Error('Invalid draft field.')
  }
  for (const equipment of record.equipment) {
    if (!equipment || typeof equipment.number !== 'string' || typeof equipment.matched !== 'boolean'
      || typeof equipment.id !== 'string' || (equipment.matched && !equipment.id)
      || ![equipment.name, equipment.location, equipment.customer, equipment.oem].every(nullableString)
      || (equipment.age != null && (!Number.isInteger(equipment.age) || equipment.age < 0 || equipment.age > 200)))
      throw new Error('Invalid draft equipment snapshot.')
  }
  for (const item of record.packages) {
    if (!item || typeof item.id !== 'string' || typeof item.number !== 'string'
      || typeof item.nameEn !== 'string' || typeof item.scopeEn !== 'string'
      || !nullableString(item.nameFr) || !nullableString(item.scopeFr)
      || (item.isCustom != null && typeof item.isCustom !== 'boolean')
      || (item.isTimeMaterial != null && typeof item.isTimeMaterial !== 'boolean')
      || (item.allEquipment != null && typeof item.allEquipment !== 'boolean')
      || (item.allEquipment === true && item.equipmentNumbers != null)
      || !Number.isFinite(item.hours) || item.hours < 0
      || (item.materialBeforeMarkup != null && (!Number.isFinite(item.materialBeforeMarkup) || item.materialBeforeMarkup < 0))
      || !Number.isFinite(item.material) || item.material < 0 ||
      !validPackageEquipment(item, record.equipment)) throw new Error('Invalid draft package snapshot.')
  }
  if (record.laborLines != null && (!Array.isArray(record.laborLines) || record.laborLines.some((line) =>
    !line || typeof line.id !== 'string' || !nullableString(line.packageId) || !validLineEquipment(line) || ![126110000, 126110001, 126110002].includes(line.role) ||
    ![126110000, 126110001].includes(line.time) || !Number.isFinite(line.hours) || line.hours < 0 ||
    line.hours > 100000 || !Number.isFinite(line.rate) || (line.rate ?? -1) < 0)))
    throw new Error('Invalid draft labor snapshot.')
  if (record.materialLines != null) {
    if (!Array.isArray(record.materialLines)) throw new Error('Invalid draft material snapshots.')
    for (const line of record.materialLines) {
      if (line?.catalogDetails != null) {
        parseCatalogDetails(line.catalogDetails)
        if (!line.catalogPartId || line.catalogDetails.number !== line.part)
          throw new Error('Invalid draft material catalog identity.')
      }
    }
  }
  if (record.materialLines != null && (!Array.isArray(record.materialLines) || record.materialLines.some((line) =>
    !line || typeof line.id !== 'string' || !nullableString(line.packageId) || !validLineEquipment(line) || typeof line.description !== 'string' ||
    !nullableString(line.vendor) || !nullableString(line.part) ||
    !Number.isFinite(line.quantity) || line.quantity < 0 || !Number.isFinite(line.unitCost) || line.unitCost < 0 ||
    (line.partType != null && !['kone', 'non-kone'].includes(line.partType)) ||
    (line.pricingSource != null && !['package', 'manual'].includes(line.pricingSource)) ||
    (line.pricingSource != null && (line.catalogPartId != null || line.catalogDetails != null || line.unitPrice != null ||
      line.refreshPart || (isUnlistedKone(line)
        ? line.markupPercent !== 10 || !validCatalogUnitAmount(line.unitCost)
        : line.markupPercent != null || (line.pricingSource === 'package'
        ? line.partType !== 'kone' || line.unitCost !== 0
        : line.partType !== 'non-kone')))) ||
    !nullableString(line.catalogPartId) || !nullableString(line.uom) ||
    (line.catalogPartId != null && (!line.partType ||
      !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(line.catalogPartId) ||
      !line.uom?.trim() || line.uom.length > 20 || line.unitCost <= 0 ||
      line.unitCost > 1000000000 || Number(line.unitCost.toFixed(10)) !== line.unitCost)) ||
    (line.refreshPart != null && typeof line.refreshPart !== 'boolean') ||
    (line.markupPercent != null && (line.partType !== 'kone' || !Number.isFinite(line.markupPercent) ||
      line.markupPercent < 0 || line.markupPercent > 100 || Math.round(line.markupPercent * 100) / 100 !== line.markupPercent)) ||
    (line.catalogPartId != null && line.catalogDetails != null &&
      ((line.partType === 'kone' ? line.markupPercent !== 10 : line.markupPercent != null) ||
       !line.description.trim())) ||
    (line.unitPrice != null && (!Number.isFinite(line.unitPrice) || line.unitPrice < 0 || line.unitPrice > 1000000000)) ||
    (line.sellingPrice != null && line.sellingPrice !== 0 &&
      ((!line.catalogPartId && !isUnlistedKone(line) &&
      !(line.partType === 'non-kone' && line.pricingSource !== 'package')) ||
      !Number.isFinite(line.sellingPrice) || line.sellingPrice <= 0 || line.sellingPrice > 1000000000 ||
      Number(line.sellingPrice.toFixed(10)) !== line.sellingPrice)) ||
    (line.partType === 'kone' && line.pricingSource == null &&
      (!line.catalogPartId || line.markupPercent == null ||
        (line.catalogDetails == null && !(line.unitPrice != null && line.unitPrice > 0)))))))
    throw new Error('Invalid draft material snapshot.')

  function validLineEquipment(line: { equipmentNumber?: string | null; packageId?: string | null }): boolean {
    if (line.equipmentNumber == null || line.equipmentNumber === '') return true
    const linked = record.packages?.find(p => p.id === line.packageId)
    return typeof line.equipmentNumber === 'string' && line.equipmentNumber.length <= 20 &&
      !!record.equipment?.some(e => e.number === line.equipmentNumber) && !!linked &&
      (linked.equipmentNumbers == null || linked.equipmentNumbers.includes(line.equipmentNumber))
  }
  function nullableString(value: unknown): boolean {
    return value == null || typeof value === 'string'
  }
  return record as DraftRecord
}

export function draftInputs(record: DraftRecord): RequestInputs {
  const result: RequestInputs = {}
  for (const field of record.fields) {
    if (field.key === 're_supervisor') continue
    if (!isRequestInputKey(field.key)) throw new Error(`Unsupported saved input: ${field.key}`)
    result[field.key] = field.value
  }
  return result
}

export function isRequestInputKey(key: string): key is keyof RequestInputs {
  return [
    're_leadsource', 're_leadcontactname', 're_leadsourceemail',
    're_workcenterrequest', 're_numberoftechs', 're_hasbeenapproved',
    're_nationalaccount', 're_emergency', 're_subcontractorcost', 're_customerbudgeted',
    're_papertype', 're_consultantinvolved', 're_competingbids', 're_statedlaborrate',
    're_proposallanguage', 're_timecategory', 're_additionallaborhours', 're_additionalmaterial',
    're_additionalmiscellaneous', 're_usetax', 're_freight', 're_additionalscope', 're_sellprice',
    're_billingplan', 're_margincomments', 're_prospectaccount', 're_soldto', 're_billto',
    're_payer', 're_notesforcttteam', 're_konesparessalespricevk13',
  ].includes(key)
}
