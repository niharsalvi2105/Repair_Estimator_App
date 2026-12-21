import { jsPDF } from 'jspdf'
import type { DraftLabor, DraftMaterial, DraftRecord } from './draftContract'
import type { ChoiceOption } from './draftChoices'
import { cmiiVarianceBasis, suggestedPriceCmii, type PricingRecord } from './pricingContract.ts'
import { leadSourceLabels } from './requestValidation.ts'
import { packageEquipmentNumbers } from './packageEquipment.ts'
import { Re_repairestimatesre_leadsource } from '../generated/models/Re_repairestimatesModel.ts'

export type EstimatePdfReferences = {
  branch: string
  region: string
  equipmentType: string
  jobType: string
}

const fieldLabels: Record<string, readonly [string, string]> = {
  re_leadsource: ['Type of Lead Source', 'Type de source de piste'],
  re_leadcontactname: ['Sales Lead/Rep Name', 'Nom du demandeur de réparation'],
  re_leadsourceemail: ['Repair Requestor Email', 'Courriel du demandeur de réparation'],
  re_workcenterrequest: ['Work-centre request', 'Centre de travail demandé'],
  re_numberoftechs: ['Number of technicians', 'Nombre de techniciens'],
  re_hasbeenapproved: ['Has it been approved?', 'Déjà approuvé ?'],
  re_nationalaccount: ['National Account', 'Compte national'],
  re_emergency: ['Emergency / unit shutdown', 'Urgence / équipement à l’arrêt'],
  re_subcontractorcost: ['Subcontractor cost', 'Coût de sous-traitance'],
  re_customerbudgeted: ['Customer budgeted for repair?', 'Réparation prévue au budget du client ?'],
  re_papertype: ['Paper type', 'Type de papier'],
  re_consultantinvolved: ['Consultant involved?', 'Consultant impliqué ?'],
  re_competingbids: ['Competing bids', 'Offres concurrentes'],
  re_statedlaborrate: ['Stated rate cost', 'Coût du taux indiqué'],
  re_proposallanguage: ['Proposal language', 'Langue de la proposition'],
  re_timecategory: ['Labor time category', 'Catégorie de temps de travail'],
  re_additionallaborhours: ['Additional labor hours', 'Heures de travail supplémentaires'],
  re_additionalmaterial: ['Additional material', 'Matériaux supplémentaires'],
  re_additionalmiscellaneous: ['Misc/Permit/Expenses', 'Divers / permis / dépenses'],
  re_additionalscope: ['Additional scope', 'Portée supplémentaire'],
  re_konesparessalespricevk13: ['KONE spares sales price (VK13)', 'Prix de vente des pièces KONE (VK13)'],
  re_usetax: ['Use tax (%)', 'Taxe d’utilisation (%)'],
  re_freight: ['Freight (%)', 'Fret (%)'],
  re_sellprice: ['Entered selling price', 'Prix de vente saisi'],
  re_billingplan: ['Billing plan', 'Plan de facturation'],
  re_margincomments: ['Comments on booked vs recommended margin', 'Commentaires sur la marge prévue et recommandée'],
  re_prospectaccount: ['Prospect account number', 'Numéro de compte prospect'],
  re_soldto: ['Sold-to', 'Donneur d’ordre'],
  re_billto: ['Bill-to', 'Destinataire de facture'],
  re_payer: ['Payer', 'Payeur'],
  re_notesforcttteam: ['Notes for CTT team', 'Notes pour l’équipe CTT'],
}

const savedRequestKeys = [
  're_additionalscope', 're_margincomments', 're_additionallaborhours', 're_usetax', 're_freight',
  're_subcontractorcost', 're_statedlaborrate', 're_additionalmaterial', 're_additionalmiscellaneous',
  're_sellprice', 're_konesparessalespricevk13',
] as const

const miscellaneousKeys = [
  're_workcenterrequest', 're_hasbeenapproved', 're_nationalaccount', 're_emergency',
  're_customerbudgeted', 're_papertype', 're_consultantinvolved', 're_competingbids',
  're_proposallanguage', 're_timecategory', 're_billingplan', 're_numberoftechs',
] as const

export function estimatePdfFilename(record: DraftRecord): string {
  const identity = (record.number?.trim() || record.id)
    .replace(/[^a-z0-9._-]+/gi, '-').replace(/^-+|-+$/g, '') || record.id
  const status = record.status === 126110000 ? 'draft' : 'submitted'
  return `${identity}-${status}.pdf`
}

export function createEstimatePdf(record: DraftRecord, pricing: PricingRecord, language: 'en' | 'fr',
  currencyCode: string, choices: Record<string, ChoiceOption[]> = {},
  references?: EstimatePdfReferences): jsPDF {
  if (record.status !== 126110000 && record.status !== 126110002)
    throw new Error('Only saved drafts and submitted estimates can be downloaded.')

  const fr = language === 'fr'
  const doc = new jsPDF({ unit: 'mm', format: 'a4' })
  const pageWidth = doc.internal.pageSize.getWidth()
  const pageHeight = doc.internal.pageSize.getHeight()
  const margin = 14
  const contentWidth = pageWidth - margin * 2
  const requestId = record.number?.trim() || record.id
  const draft = record.status === 126110000
  const savedFields = new Map(record.fields.map(({ key, value }) => [key, value]))
  const leadSourceValue = savedFields.get('re_leadsource') ?? ''
  const leadSourceChoice = choices.re_leadsource?.find((item) => String(item.value) === leadSourceValue)
  const defaultLeadSourceLabel = Object.entries(Re_repairestimatesre_leadsource)
    .find(([value]) => value === leadSourceValue)?.[1]
  const sourceLabels = leadSourceLabels(leadSourceValue, language)
  let y = margin

  function header() {
    doc.setFont('helvetica', 'bold')
    doc.setFontSize(8)
    doc.setTextColor(23, 60, 98)
    doc.text('KONE Internal', margin, y)
    doc.setFontSize(16)
    doc.text(fr ? 'Estimation de réparation' : 'Repair Estimate', margin, y + 8)
    doc.setFontSize(12)
    doc.setTextColor(draft ? 174 : 20, draft ? 40 : 80, draft ? 40 : 140)
    doc.text(draft ? 'DRAFT' : fr ? 'SOUMIS' : 'SUBMITTED', pageWidth - margin, y + 8, { align: 'right' })
    y += 16
    doc.setDrawColor(210, 220, 230)
    doc.line(margin, y, pageWidth - margin, y)
    y += 7
  }

  function newPage() {
    doc.addPage()
    y = margin
    header()
  }

  function ensureSpace(height: number) {
    if (y + height > pageHeight - margin - 10) newPage()
  }

  function section(title: string, followingHeading = false) {
    ensureSpace(followingHeading ? 25 : 19)
    doc.setFont('helvetica', 'bold')
    doc.setFontSize(11)
    doc.setTextColor(20, 80, 140)
    doc.text(title, margin, y)
    y += 6
  }

  function row(label: string, value: unknown, bold = false) {
    const text = value == null || value === '' ? '—' : String(value)
    doc.setFont('helvetica', bold ? 'bold' : 'normal')
    doc.setFontSize(9)
    const wrapped = doc.splitTextToSize(`${label}: ${text}`, contentWidth) as string[]
    for (const line of wrapped) {
      ensureSpace(4.6)
      doc.setFont('helvetica', bold ? 'bold' : 'normal')
      doc.setFontSize(9)
      doc.setTextColor(35, 48, 62)
      doc.text(line, margin, y)
      y += 4.6
    }
    y += 1.5
  }

  function savedField(key: string) {
    const value = savedFields.get(key)
    const option = choices[key]?.find((item) => String(item.value) === value)
    const choiceLabel = option ? (fr ? option.fr || option.en : option.en) : undefined
    row(fieldLabels[key]?.[fr ? 1 : 0] ?? key,
      choiceLabel ?? (value ? numericPdfValue(value, key) : value))
  }

  function laborLine(item: DraftLabor, index: number) {
    section(`${fr ? 'Ligne' : 'Line'} ${index + 1}`)
    row(fr ? 'Forfait' : 'Package', record.packages.find((p) => p.id === item.packageId)?.number)
    row(fr ? 'Équipement' : 'Equipment', item.equipmentNumber)
    row(fr ? 'Rôle' : 'Role', laborRole(item.role, fr))
    row(fr ? 'Durée' : 'Time', laborTime(item.time, fr))
    row(fr ? 'Heures' : 'Hours', item.hours)
    row(fr ? 'Taux' : 'Rate', money(item.rate))
  }

  function materialLine(item: DraftMaterial, index: number) {
    section(`${fr ? 'Ligne' : 'Line'} ${index + 1}`)
    row(fr ? 'Forfait' : 'Package', record.packages.find((p) => p.id === item.packageId)?.number)
    row(fr ? 'Équipement' : 'Equipment', item.equipmentNumber)
    row('Description', item.description)
    row(fr ? 'Fournisseur' : 'Vendor', item.vendor)
    row(fr ? 'Pièce' : 'Part', item.part)
    row(fr ? 'Type de pièce' : 'Part type', item.partType === 'kone'
      ? 'KONE'
      : item.partType === 'non-kone' ? fr ? 'Hors KONE' : 'Non-KONE' : item.partType)
    row(fr ? 'Unité de mesure' : 'Unit of measure', item.uom)
    row(fr ? 'Quantité' : 'Quantity', item.quantity)
    row(fr ? 'Coût unitaire' : 'Unit cost', money(item.unitCost))
    row(fr ? 'Prix unitaire' : 'Unit price', money(item.unitPrice))
    row(fr ? 'Prix de vente' : 'Selling price', money(item.sellingPrice))
    row(fr ? 'Majoration (%)' : 'Markup (%)', item.markupPercent)
  }

  header()
  section(fr ? 'Détails de la demande' : 'Request details')
  row(fr ? 'ID de la demande' : 'Request ID', requestId)
  row(fr ? 'État' : 'Status', draft ? 'DRAFT' : fr ? 'Soumis' : 'Submitted')
  row(fr ? 'Succursale' : 'Branch', references?.branch ?? '—')
  row(fr ? 'Vendeur' : 'Salesperson', record.salesperson)
  row(fr ? 'Nom / identifiant du superviseur' : "Supervisor's Name / ID", savedFields.get('re_supervisor'))
  row(fr ? 'Nom de l’opportunité' : 'Opportunity Name', record.title)
  row(fr ? 'Client' : 'Customer', record.customer)
  row(fr ? 'Nom du compte' : 'Account name', record.accountName)
  row(fr ? 'Numéro de compte' : 'Account number', record.accountNumber)
  for (const key of ['re_prospectaccount', 're_soldto', 're_billto', 're_payer', 're_notesforcttteam'])
    savedField(key)
  row(fr ? 'Contact client' : 'Customer Contact', record.contactMaster?.name || record.customer)
  row(fr ? 'Courriel' : 'Email', record.email)
  row(fr ? 'Téléphone' : 'Phone', record.phone)
  row(fr ? 'Type d’équipement' : 'Equipment type', references?.equipmentType ?? '—')
  row(fr ? 'Type de travail' : 'Job type', references?.jobType ?? '—')
  row(fr ? 'Immeuble' : 'Building', record.building)
  row(fr ? 'Province / État' : 'Province / state', references?.region ?? '—')
  row(fr ? 'Code de devise' : 'Currency code', currencyCode)
  row(fr ? 'Demandeur (utilisateur connecté)' : 'Requester (signed-in user)', record.salesperson)
  row(fieldLabels.re_leadsourceemail[fr ? 1 : 0], savedFields.get('re_leadsourceemail'))
  row(fieldLabels.re_leadsource[fr ? 1 : 0], leadSourceChoice
    ? fr ? leadSourceChoice.fr || leadSourceChoice.en : leadSourceChoice.en
    : defaultLeadSourceLabel ?? leadSourceValue)
  row(sourceLabels?.name ?? fieldLabels.re_leadcontactname[fr ? 1 : 0], savedFields.get('re_leadcontactname'))
  row(sourceLabels?.email ?? (fr ? 'Courriel du représentant commercial' : 'Sales Lead/Rep Email'),
    savedFields.get('re_leadsourceemail'))
  row(fr ? 'Marché' : 'Market', { 126110000: 'MKO', 126110001: 'CKE', 126110002: 'CKQ' }[record.market])
  row(fr ? 'Version enregistrée' : 'Saved version', record.version)
  row(fr ? 'État de livraison' : 'Export delivery state', record.exportDelivery?.state)

  section(fr ? 'Équipements' : 'Equipment', true)
  const renderedLabor = new Set<DraftLabor>()
  const renderedMaterial = new Set<DraftMaterial>()
  const renderedPackages = new Set<string>()
  const packageAssignments = new Map(record.packages.map(item =>
    [item.id, new Set(packageEquipmentNumbers(item, record.equipment))]))
  function packageDetails(item: DraftRecord['packages'][number], index: number, equipmentNumber?: string) {
    renderedPackages.add(item.id)
    section(`${fr ? 'Forfait' : 'Package'} ${index + 1}`)
    row(fr ? 'Numéro du forfait' : 'Package Number', item.number)
    row(fr ? 'Nom du forfait' : 'Package Name', fr ? item.nameFr || item.nameEn : item.nameEn)
    row(fr ? 'Portée' : 'Scope', fr ? item.scopeFr || item.scopeEn : item.scopeEn)
    row(fr ? 'Heures du forfait (par équipement)' : 'Package hours (per equipment)', item.hours)
    row(fr ? 'Matériaux du forfait (par équipement)' : 'Package material (per equipment)', money(item.material))
    row(fr ? 'Équipements associés' : 'Linked equipment', item.equipmentNumbers == null
      ? fr ? 'Tous les équipements' : 'All equipment'
      : item.equipmentNumbers.join(', '))
    if (!equipmentNumber) return
    const labor = (record.laborLines ?? []).filter(line =>
      line.packageId === item.id && line.equipmentNumber === equipmentNumber)
    const materials = (record.materialLines ?? []).filter(line =>
      line.packageId === item.id && line.equipmentNumber === equipmentNumber)
    if (labor.length) {
      section(fr ? 'Main-d’œuvre' : 'Labor', true)
      labor.forEach((line) => {
        renderedLabor.add(line)
        laborLine(line, (record.laborLines ?? []).indexOf(line))
      })
    }
    if (materials.length) {
      section(fr ? 'Matériaux' : 'Material', true)
      materials.forEach((line) => {
        renderedMaterial.add(line)
        materialLine(line, (record.materialLines ?? []).indexOf(line))
      })
    }
  }

  record.equipment.forEach((item, index) => {
    section(`${fr ? 'Équipement' : 'Equipment'} ${index + 1}`)
    row(fr ? 'Numéro' : 'Number', item.number)
    row(fr ? 'Nom' : 'Name', item.name)
    row(fr ? 'Emplacement' : 'Location', item.location)
    row(fr ? 'Client' : 'Customer', item.customer)
    row('OEM', item.oem)
    row(fr ? 'Âge' : 'Age', item.age)
    record.packages.forEach((selectedPackage, packageIndex) => {
      if (packageAssignments.get(selectedPackage.id)?.has(item.number))
        packageDetails(selectedPackage, packageIndex, item.number)
    })
  })
  record.packages.forEach((item, index) => {
    if (!renderedPackages.has(item.id)) {
      section(fr ? 'Forfait sans équipement associé' : 'Package without linked equipment', true)
      packageDetails(item, index)
    }
  })

  const remainingLabor = (record.laborLines ?? []).filter(line => !renderedLabor.has(line))
  if (remainingLabor.length) {
    section(fr ? 'Main-d’œuvre personnalisée partagée ou non affectée' : 'Shared or unassigned custom labor', true)
    remainingLabor.forEach(line => laborLine(line, (record.laborLines ?? []).indexOf(line)))
  }
  const remainingMaterial = (record.materialLines ?? []).filter(line => !renderedMaterial.has(line))
  if (remainingMaterial.length) {
    section(fr ? 'Matériaux personnalisés partagés ou non affectés' : 'Shared or unassigned custom material', true)
    remainingMaterial.forEach(line => materialLine(line, (record.materialLines ?? []).indexOf(line)))
  }

  section(fr ? 'Champs enregistrés de la demande' : 'Saved request fields')
  savedRequestKeys.forEach(savedField)
  const shownKeys = new Set<string>([
    ...savedRequestKeys, ...miscellaneousKeys, 're_supervisor', 're_leadsource', 're_leadcontactname',
    're_leadsourceemail', 're_prospectaccount', 're_soldto', 're_billto', 're_payer', 're_notesforcttteam',
  ])
  record.fields.filter(field => !shownKeys.has(field.key)).forEach(field => savedField(field.key))

  section(fr ? 'Renseignements divers pour le devis' : 'Misc Information for Estimate')
  miscellaneousKeys.forEach(savedField)

  section(fr ? 'Tarification de la proposition' : 'Proposal Pricing')
  if (pricing.re_calculationversion === 'unavailable') {
    row(fr ? 'État du calcul' : 'Calculation status', fr ? 'Indisponible' : 'Unavailable')
  } else if (!pricing.re_calculationversion) {
    row(fr ? 'État du calcul' : 'Calculation status', fr ? 'Aucun calcul enregistré' : 'No saved calculation')
  } else {
    row(fr ? 'Version du calcul' : 'Calculation version', pricing.re_calculationversion)
    row(fr ? 'Date du calcul' : 'Calculated on', pricing.re_calculatedon)
    row(fr ? 'Coût réel total' : 'Total true cost', money(pricing.re_totaltruecost))
    row(fr ? 'Prix de vente saisi' : 'Entered selling price', money(pricing.re_sellprice), true)
    row(fr ? 'Prix de vente suggéré' : 'Suggested selling price', money(pricing.re_suggestedprice))
    row(fr ? 'Prix suggéré avec pièces KONE' : 'Suggested price with KONE material', money(pricing.re_suggestedpricewithkonematerial))
    row(fr ? 'Coût estimé des forfaits' : 'Package estimated cost', money(pricing.re_packageestimatedcost))
    row(fr ? 'Coût de main-d’œuvre personnalisée' : 'Custom labor cost', money(pricing.re_customlaborcost))
    row(fr ? 'Coût des matériaux personnalisés' : 'Custom material cost', money(pricing.re_custommaterialcost))
    row(fr ? 'Coût supplémentaire total' : 'Total additional cost', money(pricing.re_totaladditionalcost))
    row(fr ? 'Taxe d’utilisation' : 'Use tax', money(pricing.re_usetaxamount))
    row(fr ? 'Fret' : 'Freight', money(pricing.re_freightamount))
    row(fr ? 'CMII cible de base' : 'Base target CMII', percent(pricing.re_basetargetcmii))
    row(fr ? 'CMII recommandé' : 'Recommended CMII', percent(pricing.re_recommendedcmii))
    row(fr ? 'CMII du prix suggéré' : 'Suggested price CMII', percent(suggestedPriceCmii(pricing)))
    row(fr ? 'CMII réel' : 'Actual CMII', percent(pricing.re_actualcmii), true)
    row(cmiiVarianceBasis(pricing) === 'suggested'
      ? fr ? 'Écart CMII (vs prix suggéré)' : 'CMII variance (vs suggested price)'
      : fr ? 'Écart CMII (vs CMII recommandé)' : 'CMII variance (vs recommended CMII)', percent(pricing.re_cmiivariance))
    row(fr ? 'Prime AM' : 'AM incentive', money(pricing.re_amincentive))
    row(fr ? 'Prime BD' : 'BD incentive', money(pricing.re_bdincentive))
  }

  const pages = doc.getNumberOfPages()
  for (let page = 1; page <= pages; page++) {
    doc.setPage(page)
    doc.setFont('helvetica', 'normal')
    doc.setFontSize(8)
    doc.setTextColor(100, 115, 130)
    doc.text(`${requestId} | ${page}`, margin, pageHeight - 7)
  }
  return doc
}

function percent(value: number | null | undefined): string | null {
  return value == null ? null : `${(value * 100).toFixed(2)}%`
}

function money(value: number | null | undefined): string | null {
  return value == null ? null : value.toFixed(2)
}

function numericPdfValue(value: string, key: string): string {
  if (![
    're_subcontractorcost', 're_statedlaborrate', 're_additionallaborhours',
    're_additionalmaterial', 're_additionalmiscellaneous', 're_usetax', 're_freight',
    're_sellprice', 're_konesparessalespricevk13',
  ].includes(key)) return value
  const number = Number(value)
  return Number.isFinite(number) ? number.toFixed(2) : value
}

function laborRole(value: number, fr: boolean): string {
  const labels = fr
    ? { 126110000: 'Mécanicien', 126110001: 'Aide', 126110002: 'Régleur' }
    : { 126110000: 'Mechanic', 126110001: 'Helper', 126110002: 'Adjuster' }
  return labels[value as keyof typeof labels] ?? '—'
}

function laborTime(value: number, fr: boolean): string {
  const labels = fr
    ? { 126110000: 'Temps régulier', 126110001: 'Temps double' }
    : { 126110000: 'Straight time', 126110001: 'Double time' }
  return labels[value as keyof typeof labels] ?? '—'
}
