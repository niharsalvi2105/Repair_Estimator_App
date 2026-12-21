import type { DraftLabor, DraftMaterial } from './draftContract'
import { isUnlistedKone, materialEntryError } from './customMaterialCosts.ts'
import { roundDecimal } from './decimalRounding.ts'
import type { RequestInputs } from '../RequestFields'

export const requiredRequestDetailKeys = [
  're_workcenterrequest', 're_numberoftechs', 're_hasbeenapproved',
  're_nationalaccount', 're_emergency', 're_customerbudgeted', 're_papertype',
  're_consultantinvolved', 're_competingbids', 're_proposallanguage',
] as const satisfies readonly (keyof RequestInputs)[]

export const leadSourceValues = {
  salesLeadRep: '126110000',
  supervisor: '126110001',
  technician: '126110002',
} as const

export function leadSourceLabels(source: string | undefined, language: 'en' | 'fr') {
  const fr = language === 'fr'
  switch (source) {
    case leadSourceValues.salesLeadRep:
      return { name: fr ? 'Nom du représentant commercial' : 'Sales Lead/Rep Name',
        email: fr ? 'Courriel du représentant commercial' : 'Sales Lead/Rep Email' }
    case leadSourceValues.supervisor:
      return { name: fr ? 'Nom du superviseur' : 'Supervisor Name',
        email: fr ? 'Courriel du superviseur' : 'Supervisor Email' }
    case leadSourceValues.technician:
      return { name: fr ? 'Nom du technicien' : 'Technician Name',
        email: fr ? 'Courriel du technicien' : 'Technician Email' }
    default:
      return undefined
  }
}

export const leadSourceFieldKeys = [
  're_leadsource', 're_leadcontactname', 're_leadsourceemail',
] as const satisfies readonly (keyof RequestInputs)[]

export function leadSourceValidationErrors(inputs: RequestInputs, language: 'en' | 'fr'):
  Partial<Record<(typeof leadSourceFieldKeys)[number], string>> {
  const errors: Partial<Record<(typeof leadSourceFieldKeys)[number], string>> = {}
  const source = inputs.re_leadsource
  if (!source) {
    errors.re_leadsource = language === 'fr' ? 'Sélectionnez une source de piste.' : 'Select a lead source.'
    return errors
  }
  if (source !== leadSourceValues.salesLeadRep && source !== leadSourceValues.supervisor &&
    source !== leadSourceValues.technician)
    errors.re_leadsource = language === 'fr' ? 'Sélectionnez une source de piste valide.' : 'Select a valid lead source.'
  if (!inputs.re_leadcontactname?.trim())
    errors.re_leadcontactname = language === 'fr' ? 'Saisissez le nom de la source de piste.' : 'Enter the lead source name.'
  const email = inputs.re_leadsourceemail?.trim()
  if (!email)
    errors.re_leadsourceemail = language === 'fr' ? 'Saisissez le courriel de la source de piste.' : 'Enter the lead source email.'
  else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email))
    errors.re_leadsourceemail = language === 'fr' ? 'Saisissez une adresse courriel valide.' : 'Enter a valid email address.'
  return errors
}

export function validRequestDetail(key: (typeof requiredRequestDetailKeys)[number], inputs: RequestInputs): boolean {
  const value = inputs[key]?.trim()
  if (!value) return false
  if (key === 're_numberoftechs') {
    const count = Number(value)
    return Number.isInteger(count) && count >= 1 && count <= 3
  }
  return true
}

export function whitespaceOnlyError(value: string | undefined, language: 'en' | 'fr'): string | undefined {
  if (value == null || value.length === 0 || value.trim()) return undefined
  return language === 'fr'
    ? 'Saisissez une valeur contenant au moins un caractère autre qu’un espace.'
    : 'Enter a value containing at least one non-whitespace character.'
}

export function phoneNumberError(value: string | undefined, language: 'en' | 'fr'): string | undefined {
  if (value == null || value.length === 0) return undefined
  if (!/^\+?[0-9(). -]*$/.test(value) || !/\d/.test(value))
    return language === 'fr'
      ? 'Utilisez des chiffres et les caractères téléphoniques +, -, parenthèses, point et espaces uniquement.'
      : 'Use digits and phone characters +, -, parentheses, period, and spaces only.'
}

export function konePricingConflict(materials: DraftMaterial[], legacyPrice: string | undefined, language: 'en' | 'fr'): string | undefined {
  if (materials.some(line => line.pricingSource === 'package') &&
    materials.some(line => line.partType === 'kone' && line.pricingSource !== 'package'))
    return language === 'fr'
      ? 'Les prix KONE du forfait et les pièces KONE détaillées ne peuvent pas être utilisés ensemble.'
      : 'Package KONE pricing and itemized KONE parts cannot be used together.'
  if (Number(legacyPrice) > 0 && materials.some(line => line.partType === 'kone' || line.pricingSource === 'package'))
    return language === 'fr'
      ? 'Le prix global VK13 et les références KONE détaillées ne peuvent pas être utilisés ensemble. Effacez explicitement le prix global VK13 dans Prix et marge pour conserver les pièces détaillées, ou retirez ces pièces pour utiliser le prix global.'
      : 'The legacy aggregate VK13 price and itemized KONE references cannot be used together. Clear the aggregate VK13 price in Pricing & margin to keep itemized parts, or remove those parts to use the aggregate price.'
}

export function customCostsError(packageIds: string[], labor: DraftLabor[], materials: DraftMaterial[], language: 'en' | 'fr'): string | undefined {
  for (const line of materials) {
    const error = materialEntryError(line, language)
    if (error) return error
  }
  if (materials.some((line) => (line.pricingSource != null && (
    !['package', 'manual'].includes(line.pricingSource) || line.catalogPartId || line.catalogDetails ||
    line.unitPrice != null || line.refreshPart || (isUnlistedKone(line) ? line.markupPercent !== 10 :
      line.markupPercent != null || (line.pricingSource === 'package' ? line.partType !== 'kone' || line.unitCost !== 0 : line.partType !== 'non-kone')))) ||
    (line.partType === 'kone' && line.pricingSource == null && (!line.catalogPartId ||
    line.markupPercent !== 10)) ||
    (line.partType === 'non-kone' && line.markupPercent != null)))
    return language === 'fr' ? 'Vérifiez la source des prix. Les montants KONE du forfait ne permettent aucun coût par pièce ni majoration supplémentaire. La majoration KONE du catalogue est fixée à 10 %.'
      : 'Check the pricing source. Package KONE amounts cannot carry per-part charges or extra markup. Itemized KONE markup is fixed at 10%.'
  if (packageIds.some((id) => !labor.some((line) => line.packageId === id) && !materials.some((line) => line.packageId === id)))
    return language === 'fr'
      ? 'Saisissez une main-d’œuvre ou un matériau. Au moins un est requis.'
      : 'Please enter either Labor or Material. At least one is required.'
  const valid = labor.every((line) => packageIds.includes(line.packageId ?? '') && Number.isFinite(line.hours) &&
    roundDecimal(line.hours, 2) > 0 && line.hours <= 100000)
    && materials.every((line) => packageIds.includes(line.packageId ?? '') && line.description.trim()
      && Number.isFinite(line.quantity) && line.quantity > 0 && Number.isFinite(line.unitCost)
      && (line.pricingSource === 'package' ? line.unitCost === 0 : line.unitCost > 0))
  return valid ? undefined : language === 'fr'
    ? 'Les lignes de main-d’œuvre CSTM exigent des heures positives. Chaque ligne de matériau exige une description, une quantité positive et un coût unitaire positif, sauf les références KONE utilisant les montants du forfait. Affectez chaque ligne personnalisée à un forfait CSTM.'
    : 'CSTM labor lines need positive hours. Each material line needs a description, positive quantity and positive unit cost, except for KONE references using package amounts. Assign every custom line to a CSTM package.'
}

export function statedRateError(value: string | undefined, language: 'en' | 'fr'): string | undefined {
  if (!value?.trim()) return undefined
  if (!Number.isFinite(Number(value)) || Number(value) < 0)
    return language === 'fr'
      ? 'Saisissez un taux horaire valide supérieur ou égal à zéro, ou laissez ce champ vide.'
      : 'Enter a valid hourly rate of zero or more, or leave this field blank.'
  return undefined
}

export function pricingUnavailableMessage(language: 'en' | 'fr'): string {
  return language === 'fr'
    ? 'Le brouillon est enregistré, mais les prix et le CMII ne sont pas disponibles. Si un taux de facturation stipulé est saisi, vérifiez le taux horaire négocié; laissez-le vide s’il ne s’applique pas. Enregistrez de nouveau. Si le problème persiste, demandez à votre administrateur de vérifier les entrées, les règles de marge et la configuration. Ne soumettez pas ce devis sans calcul valide.'
    : 'The draft is saved, but pricing and CMII are unavailable. If a stated labor billing rate is entered, check the negotiated hourly selling rate; leave it blank if it does not apply. Save again. If the problem persists, ask your administrator to check the inputs, margin rules and configuration. Do not submit this estimate without valid pricing.'
}

export function submissionErrorMessage(detail: string, language: 'en' | 'fr'): string {
  const messages = [
    ['RE-100|SELL_PRICE_REQUIRED', 'Enter a selling price greater than zero.', 'Saisissez un prix de vente supérieur à zéro.'],
    ['RE-101|MARGIN_COMMENT_REQUIRED', 'Add a margin justification in Pricing & margin before submitting.', 'Ajoutez une justification de marge dans Prix et marge avant de soumettre.'],
    ['RE-102|PRICING_NOT_AVAILABLE', 'Pricing is unavailable. Correct the inputs or configuration before submitting.', 'Le calcul des prix est indisponible. Corrigez les entrées ou la configuration avant de soumettre.'],
    ['RE-103|BILLING_PLAN_REQUIRED', 'Select a billing plan in Pricing & margin before submitting.', 'Sélectionnez un plan de facturation dans Prix et marge avant de soumettre.'],
    ['RE-151|SUBMISSION_PDF_REQUIRED', 'The submission PDF is missing. Reload the request and retry; if the issue persists, contact an administrator.', 'Le PDF de soumission est manquant. Rechargez la demande et réessayez; si le problème persiste, contactez un administrateur.'],
    ['RE-151|SUBMISSION_PDF_INVALID', 'The submission PDF is invalid. Regenerate it from the saved request and retry.', 'Le PDF de soumission est invalide. Régénérez-le à partir de la demande enregistrée et réessayez.'],
    ['RE-151|SUBMISSION_PDF_QUEUE_REQUIRED', 'PDF email delivery is not enabled for this environment. No submission was sent; contact an administrator.', 'La livraison du courriel avec PDF n’est pas activée dans cet environnement. Aucune soumission n’a été envoyée; contactez un administrateur.'],
    ['RE-117|BAND_MATRIX_AMBIGUOUS', 'Pricing is blocked by duplicate band-matrix rules. Ask an administrator to resolve the configuration.', 'Le calcul est bloqué par des règles de matrice en double. Demandez à un administrateur de corriger la configuration.'],
    ['RE-117|REDUNDANCY_BAND_AMBIGUOUS', 'Pricing is blocked by overlapping redundancy bands. Ask an administrator to resolve the configuration.', 'Le calcul est bloqué par des plages de redondance qui se chevauchent. Demandez à un administrateur de corriger la configuration.'],
    ['RE-117|INCENTIVE_RATE_AMBIGUOUS', 'Pricing is blocked by duplicate incentive thresholds. Ask an administrator to resolve the configuration.', 'Le calcul est bloqué par des seuils de prime en double. Demandez à un administrateur de corriger la configuration.'],
  ]
  const matched = messages.filter(([code]) => detail.includes(code))
  return matched.length ? `${matched.map((row) => row[language === 'fr' ? 2 : 1]).join(' ')} (${detail})` : detail
}
