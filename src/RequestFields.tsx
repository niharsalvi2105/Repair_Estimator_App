import { useEffect, useState, type ReactNode } from 'react'
import { decimalInputDisplay } from './data/numberDisplay'
import { calculateBillingPayments } from './data/billingPayments'
import { leadSourceDefaults, leadSourceFieldKeys, leadSourceValidationErrors, leadSourceValues, requiredRequestDetailKeys, statedRateError } from './data/requestValidation'
import { getDraftChoices } from './data/draftChoiceRepository'
import { choiceOptionsForField, type DraftChoices } from './data/draftChoices'
import { ChoiceSelect } from './ChoiceSelect'
import { FieldError } from './FieldError'
import type { Re_repairestimatesBase } from './generated/models/Re_repairestimatesModel'

type Field = {
  key: keyof Re_repairestimatesBase
  en: string
  fr: string
  type?: 'number' | 'textarea' | 'email' | 'tel'
  integer?: boolean
  percent?: boolean
  max?: number
  maxLength?: number
  // Values and labels come from the field's live Dataverse choice.
  choice?: true
}

const requestFields = [
  { key: 're_leadsource', en: 'Lead Source', fr: 'Source de piste', choice: true },
  { key: 're_leadcontactname', en: 'Lead Source Name', fr: 'Nom de la source de piste', maxLength: 100 },
  { key: 're_leadsourceemail', en: 'Lead Source Email', fr: 'Courriel de la source de piste', type: 'email', maxLength: 254 },
  { key: 're_workcenterrequest', en: 'Work-centre request', fr: 'Centre de travail demandé', choice: true },
  { key: 're_numberoftechs', en: 'Number of technicians', fr: 'Nombre de techniciens', type: 'number', integer: true, max: 3 },
  { key: 're_hasbeenapproved', en: 'Has it been approved?', fr: 'Déjà approuvé ?', choice: true },
  { key: 're_nationalaccount', en: 'National Account', fr: 'Compte national', choice: true },
  { key: 're_emergency', en: 'Emergency / unit shutdown', fr: 'Urgence / équipement à l’arrêt', choice: true },
  { key: 're_subcontractorcost', en: 'Subcontractor cost ($, captured only)', fr: 'Coût de sous-traitance ($, saisie uniquement)', type: 'number' },
  { key: 're_customerbudgeted', en: 'Customer budgeted for repair?', fr: 'Réparation prévue au budget du client ?', choice: true },
  { key: 're_papertype', en: 'Paper type', fr: 'Type de papier', choice: true },
  { key: 're_consultantinvolved', en: 'Consultant involved?', fr: 'Consultant impliqué ?', choice: true },
  { key: 're_competingbids', en: 'Competing bids', fr: 'Offres concurrentes', choice: true },
  { key: 're_statedlaborrate', en: 'Stated rate cost', fr: 'Coût du taux indiqué', type: 'number' },
  { key: 're_proposallanguage', en: 'Proposal language', fr: 'Langue de la proposition', choice: true },
] as const satisfies readonly Field[]

const costFields = [
  { key: 're_timecategory', en: 'Labor time category', fr: 'Catégorie de temps de travail', choice: true },
  { key: 're_additionallaborhours', en: 'Additional labor hours', fr: 'Heures de travail supplémentaires', type: 'number' },
  { key: 're_additionalmaterial', en: 'Additional material ($)', fr: 'Matériaux supplémentaires ($)', type: 'number' },
  { key: 're_additionalmiscellaneous', en: 'Misc/Permit/Expenses ($)', fr: 'Divers / permis / dépenses ($)', type: 'number' },
  { key: 're_additionalscope', en: 'Additional scope', fr: 'Portée supplémentaire', type: 'textarea' },
] as const satisfies readonly Field[]

const taxFreightFields = [
  { key: 're_usetax', en: 'Use tax (%)', fr: 'Taxe d’utilisation (%)', type: 'number', percent: true },
  { key: 're_freight', en: 'Freight (%)', fr: 'Fret (%)', type: 'number', percent: true },
] as const satisfies readonly Field[]

const pricingFields = [
  { key: 're_konesparessalespricevk13', en: 'KONE spares sales price (VK13, custom estimates only)', fr: 'Prix de vente des pièces KONE (VK13, devis personnalisés uniquement)', type: 'number' },
  { key: 're_sellprice', en: 'Sell price ($, entered proposal price)', fr: 'Prix de vente ($, prix proposé saisi)', type: 'number' },
  { key: 're_billingplan', en: 'Billing plan', fr: 'Plan de facturation', choice: true },
  { key: 're_margincomments', en: 'Comments on booked vs recommended margin', fr: 'Commentaires sur la marge prévue et recommandée', type: 'textarea' },
] as const satisfies readonly Field[]

const partnerFields = [
  { key: 're_prospectaccount', en: 'Prospect account number', fr: 'Numéro de compte prospect', maxLength: 50 },
  { key: 're_soldto', en: 'Sold-to', fr: 'Donneur d’ordre', maxLength: 50 },
  { key: 're_billto', en: 'Bill-to', fr: 'Destinataire de facture', maxLength: 50 },
  { key: 're_payer', en: 'Payer', fr: 'Payeur', maxLength: 50 },
  { key: 're_notesforcttteam', en: 'Notes for CTT team', fr: 'Notes pour l’équipe CTT', type: 'textarea' },
] as const satisfies readonly Field[]

type InputKey = (typeof requestFields | typeof costFields | typeof taxFreightFields | typeof pricingFields | typeof partnerFields)[number]['key']
export type RequestInputs = Partial<Record<InputKey, string>>

const choiceKeys = [...requestFields, ...costFields, ...pricingFields]
  .filter((field) => 'choice' in field).map((field) => field.key)

const billingDownPaymentPercent: Readonly<Record<string, 0 | 50 | 60 | undefined>> = {
  '126110000': 50,
  '126110001': 60,
  '126110002': 0,
}

function useDraftChoices(enabled: boolean) {
  const [result, setResult] = useState<{ choices?: DraftChoices; error?: string }>()
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    if (!enabled) return
    let active = true
    const load = () => getDraftChoices(choiceKeys)
    load().catch(() => new Promise<void>((resolve) => setTimeout(resolve, 800)).then(load)).then(
      (choices) => { if (active) setResult({ choices }) },
      (reason: unknown) => {
        if (active) setResult({ error: reason instanceof Error ? reason.message : String(reason) })
      },
    )
    return () => { active = false }
  }, [enabled, attempt])
  return { ...result, retry: () => { setResult(undefined); setAttempt((n) => n + 1) } }
}

export function RequestFields({ stage, language, value, onChange, readOnly = false, currency, errors = {},
  marginJustificationRequired = false, requestorName = '', requestorEmail = '', requestorError, onRetryRequestor,
  onRequestorEdit }: {
  stage: 'request' | 'cost' | 'taxfreight' | 'pricing' | 'partner' | 'labortime'
  language: 'en' | 'fr'
  value: RequestInputs
  onChange: (key: InputKey, value: string) => void
  readOnly?: boolean
  currency?: string
  errors?: Record<string, string | undefined>
  marginJustificationRequired?: boolean
  requestorName?: string
  requestorEmail?: string
  requestorError?: string
  onRetryRequestor?: () => void
  onRequestorEdit?: (key: 're_leadcontactname' | 're_leadsourceemail') => void
}) {
  const [focusedKey, setFocusedKey] = useState<InputKey>()
  const [focusedNumberText, setFocusedNumberText] = useState('')
  const fields: readonly (Omit<Field, 'key'> & { key: InputKey })[] = {
    request: requestFields, cost: costFields, taxfreight: taxFreightFields, pricing: pricingFields, partner: partnerFields,
    labortime: costFields.filter((field) => field.key === 're_timecategory'),
  }[stage]
  const hasChoices = fields.some((field) => field.choice)
  const choices = useDraftChoices(hasChoices)
  const fr = language === 'fr'
  const leadErrors = leadSourceValidationErrors(value, language)
  const isSalesLeadRep = value.re_leadsource === leadSourceValues.salesLeadRep
  const downPaymentPercent = billingDownPaymentPercent[value.re_billingplan ?? '']
  let paymentDetails: ReactNode
  if (stage === 'pricing' && value.re_billingplan) {
    if (value.re_billingplan === '126110003') {
      paymentDetails = <p className="field-help">{fr
        ? 'Plan personnalisé : consultez les notes pour les montants et les échéances.'
        : 'Custom billing plan: see notes for payment amounts and timing.'}</p>
    } else if (downPaymentPercent === undefined) {
      paymentDetails = <p role="alert">{fr ? 'Ce plan de facturation ne possède pas de répartition définie.' : 'This billing plan has no defined payment split.'}</p>
    } else if (!value.re_sellprice?.trim()) {
      paymentDetails = <p className="field-help">{fr ? 'Saisissez le prix de vente pour voir les paiements.' : 'Enter a selling price to see payment amounts.'}</p>
    } else {
      let payments: ReturnType<typeof calculateBillingPayments> | undefined
      let paymentError = ''
      try {
        payments = calculateBillingPayments(Number(value.re_sellprice), downPaymentPercent)
      } catch (reason) {
        paymentError = fr
          ? 'Saisissez un prix de vente valide et non négatif dans la plage de montants prise en charge.'
          : reason instanceof Error ? reason.message : String(reason)
      }
      if (payments) {
        const amount = (number: number) => `${number.toLocaleString(fr ? 'fr-CA' : 'en-US',
          { minimumFractionDigits: 2, maximumFractionDigits: 2 })}${currency ? ` ${currency}` : ''}`
        paymentDetails = <>
          <dl className="package-cost-details billing-payment-details" aria-live="polite">
            <dt>{fr ? 'Acompte' : 'Down payment'} ({downPaymentPercent}%)</dt><dd>{amount(payments.downPayment)}</dd>
            <dt>{fr ? 'Paiement final' : 'Final payment'} ({100 - downPaymentPercent}%)</dt><dd>{amount(payments.finalPayment)}</dd>
          </dl>
          <p className="field-help">{fr
            ? 'Aperçu basé sur le prix de vente saisi, et non le prix suggéré. Le solde tient compte de l’arrondi au centime.'
            : 'Preview based on the entered selling price, not the suggested price. The final payment includes any cent-rounding remainder.'}</p>
        </>
      } else paymentDetails = <p role="alert">{paymentError}</p>
    }
  }
  return (
    <div className="input-grid">
      {hasChoices && !choices.choices && <div className="field-label choice-state">
        {!choices.error && <p className="field-help" role="status">{fr ? 'Chargement des choix Dataverse…' : 'Loading Dataverse choices…'}</p>}
        {choices.error && <div role="alert" className="error-box">
          <span>{fr ? 'Impossible de charger les choix Dataverse.' : 'Could not load Dataverse choices.'} {choices.error}</span>
          <button type="button" className="button secondary" onClick={choices.retry}>{fr ? 'Réessayer' : 'Retry'}</button>
        </div>}
      </div>}
      {fields.filter((field) => field.key !== 're_konesparessalespricevk13').map((field) => {
        const id = `request-${field.key}`
        const key = field.key
        if ((key === 're_leadcontactname' || key === 're_leadsourceemail') && !value.re_leadsource) return null
        const sourceName = value.re_leadsource === leadSourceValues.salesLeadRep
          ? (fr ? 'Nom du demandeur de réparation' : 'Sales Lead/Rep Name')
          : value.re_leadsource === leadSourceValues.supervisor
            ? (fr ? 'Nom du superviseur' : 'Supervisor Name')
            : value.re_leadsource === leadSourceValues.technician
              ? (fr ? 'Nom du technicien' : 'Technician Name') : field.en
        const sourceEmail = value.re_leadsource === leadSourceValues.salesLeadRep
          ? (fr ? 'Courriel du demandeur de réparation' : 'Repair Requestor Email')
          : value.re_leadsource === leadSourceValues.supervisor
            ? (fr ? 'Courriel du superviseur' : 'Supervisor Email')
            : value.re_leadsource === leadSourceValues.technician
              ? (fr ? 'Courriel du technicien' : 'Technician Email') : field.en
        const label = key === 're_leadcontactname' ? sourceName
          : key === 're_leadsourceemail' ? sourceEmail
            : language === 'fr' ? field.fr : field.en
        const rateField = key === 're_statedlaborrate'
        const taxOrFreight = key === 're_usetax' || key === 're_freight'
        const error = errors[id] ?? (key === 're_leadsource' || key === 're_leadcontactname' || key === 're_leadsourceemail'
          ? leadErrors[key] : rateField ? statedRateError(value[key], language) : undefined)
        const required = requiredRequestDetailKeys.some(requiredKey => requiredKey === key)
          || leadSourceFieldKeys.some(leadKey => leadKey === key)
          || key === 're_timecategory' || key === 're_billingplan' || key === 're_sellprice'
          || key === 're_margincomments' && marginJustificationRequired
        return (
          <div className="field-label" key={key}>
            <label htmlFor={id}>{label}{required && <span className="required">*</span>}</label>
            <FieldError id={id} message={error} />
            {field.choice ? <ChoiceSelect id={id} language={language} value={value[key] ?? ''}
              options={choices.choices?.[key] ? choiceOptionsForField(key, choices.choices[key]) : undefined}
              onChange={(next) => {
                onChange(key, next)
                if (key === 're_leadsource') {
                  const defaults = leadSourceDefaults(next, { name: requestorName, email: requestorEmail })
                  onChange('re_leadcontactname', defaults.re_leadcontactname)
                  onChange('re_leadsourceemail', defaults.re_leadsourceemail)
                }
              }} readOnly={readOnly} error={error} required={required} />
            : field.type === 'textarea' ? (
              <textarea id={id} className="text-input request-textarea" value={value[key] ?? ''}
                aria-required={required}
                aria-invalid={error ? true : undefined}
                aria-describedby={error ? `${id}-error` : undefined}
                onChange={(event) => onChange(key, event.target.value)} readOnly={readOnly} />
            ) : (
              <input id={id} className="text-input" type={field.type ?? 'text'}
                aria-invalid={error ? true : undefined}
                aria-required={required}
                aria-describedby={[taxOrFreight || rateField ? `${id}-help` : '', error ? `${id}-error` : ''].filter(Boolean).join(' ') || undefined}
                min={field.type === 'number' ? field.integer ? 1 : 0 : undefined}
                max={field.percent ? 100 : field.max}
                step={field.type === 'number' ? field.integer ? 1 : 'any' : undefined}
                maxLength={field.maxLength ?? (field.type ? undefined : 100)}
                readOnly={readOnly}
                value={field.type === 'number' && !field.integer
                  ? focusedKey === key ? focusedNumberText : decimalInputDisplay(value[key] ?? '')
                  : value[key] ?? ''}
                onFocus={(event) => {
                  const control = event.currentTarget
                  setFocusedKey(key)
                  if (field.type === 'number' && !field.integer)
                    setFocusedNumberText(decimalInputDisplay(value[key] ?? ''))
                  if (field.type === 'number' && !field.integer)
                    queueMicrotask(() => control.select())
                }}
                onBlur={() => { setFocusedKey(undefined); setFocusedNumberText('') }}
                onChange={(event) => {
                  if (key === 're_leadcontactname' || key === 're_leadsourceemail') onRequestorEdit?.(key)
                  if (field.type === 'number' && !field.integer && focusedKey === key)
                    setFocusedNumberText(event.target.value)
                  onChange(key, event.target.value)
                }} />
            )}
            {key === 're_leadsource' && <p className="field-help">
              {fr
                ? 'Sélectionnez une source pour afficher les champs obligatoires de nom et de courriel.'
                : 'Select a source to reveal the required name and email fields.'}
            </p>}
            {key === 're_billingplan' && paymentDetails}
            {taxOrFreight && <p className="field-help" id={`${id}-help`}>
              {fr
                ? 'Facultatif. Un seul taux pour toute la demande; vide est traité comme 0 %. Il s’applique une fois aux coûts de matériaux admissibles, y compris les forfaits et les ajouts.'
                : 'Optional. One rate for the entire request; blank is treated as 0%. It is applied once to eligible material costs, including packages and additions.'}
            </p>}
            {rateField && <p className="field-help" id={`${id}-help`}>{language === 'fr'
              ? 'Facultatif. Taux horaire de vente négocié, et non le prix total du devis. Laissez vide (ou zéro) pour le calcul standard du CMII. Un taux faible peut empêcher le calcul des prix; le serveur valide la marge lors de l’enregistrement.'
              : 'Optional. Negotiated hourly selling rate, not the total estimate price. Leave blank (or zero) for standard CMII pricing. A low rate may prevent pricing; the server validates the margin on save.'}</p>}
          </div>
        )
      })}
      {stage === 'request' && isSalesLeadRep && requestorError && <div className="field-label choice-state">
        <p className="error-box" role="alert">
          {fr ? 'Impossible de charger le nom et le courriel du demandeur.' : 'Could not load the requestor name and email.'}
          {' '}{requestorError}
          {onRetryRequestor && <button type="button" className="button secondary" onClick={onRetryRequestor}>
            {fr ? 'Réessayer' : 'Retry'}
          </button>}
        </p>
      </div>}
    </div>
  )
}
