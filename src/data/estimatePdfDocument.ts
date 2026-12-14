import {
  getBranches, getDraftReferences, getRequestReferences, getTransactionCurrencyCode,
} from './repairEstimatorRepository'
import type { DraftRecord } from './draftContract'
import { choiceOptionSets, type DraftChoices } from './draftChoices'
import { getDraftChoices } from './draftChoiceRepository'
import { getSavedPricing } from './pricingRepository'
import { createEstimatePdf, estimatePdfFilename } from './estimatePdf'

export async function createSavedEstimatePdf(record: DraftRecord, language: 'en' | 'fr',
  markSubmitted = false): Promise<{ blob: Blob; filename: string }> {
  if (!record.version) throw new Error('The saved request has no version. Reload the request before exporting.')
  if (record.status !== 126110000 && record.status !== 126110002)
    throw new Error('Only saved drafts and submitted estimates can be exported.')

  const pdfRecord = markSubmitted ? { ...record, status: 126110002 as const } : record
  const choiceKeys = record.fields.filter((field) => field.value && field.key in choiceOptionSets)
    .map((field) => field.key)
  const choicesPromise: Promise<DraftChoices> = choiceKeys.length
    ? getDraftChoices(choiceKeys)
    : Promise.resolve({})
  const [pricing, choices, branches, draftReferences, requestReferences] = await Promise.all([
    getSavedPricing(record.id, record.version),
    choicesPromise,
    getBranches(),
    getDraftReferences(),
    getRequestReferences(),
  ])
  const currencyCode = await getTransactionCurrencyCode(pricing._transactioncurrencyid_value)
  const branch = branches.find((row) => row.re_branchid === record.branchId)
  const region = draftReferences.states.find((row) => row.id === record.stateId)
  const equipmentType = requestReferences.equipmentTypes.find((row) => row.id === record.equipmentTypeId)
  const jobType = requestReferences.jobTypes.find((row) => row.id === record.jobTypeId)
  if (!branch || !region || !equipmentType || !jobType)
    throw new Error('A saved Branch, Province/state, Equipment type or Job type reference is unavailable. Reload reference data before exporting.')

  const referenceLabels = {
    branch: `${branch.re_branchname} (${branch.re_branchnumber})`,
    region: language === 'fr' ? region.fr || region.en : region.en,
    equipmentType: language === 'fr' ? equipmentType.fr || equipmentType.en : equipmentType.en,
    jobType: language === 'fr' ? jobType.fr || jobType.en : jobType.en,
  }
  const pdf = createEstimatePdf(pdfRecord, pricing, language, currencyCode, choices, referenceLabels)
  return { blob: pdf.output('blob'), filename: estimatePdfFilename(pdfRecord) }
}
