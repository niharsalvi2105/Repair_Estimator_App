import { jsPDF } from 'jspdf'
import type { DraftRecord } from './draftContract'
import type { ChoiceOption } from './draftChoices'
import type { PricingRecord } from './pricingContract'

const fieldLabels: Record<string, readonly [string, string]> = {
  re_supervisor: ["Supervisor's Name / ID", 'Nom / ID du superviseur'],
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
  re_additionalmiscellaneous: ['Additional miscellaneous', 'Frais divers supplémentaires'],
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

export function estimatePdfFilename(record: DraftRecord): string {
  const identity = (record.number?.trim() || record.id)
    .replace(/[^a-z0-9._-]+/gi, '-').replace(/^-+|-+$/g, '') || record.id
  const status = record.status === 126110000 ? 'draft' : 'submitted'
  return `${identity}-${status}.pdf`
}

export function createEstimatePdf(record: DraftRecord, pricing: PricingRecord, language: 'en' | 'fr',
  currencyCode: string, choices: Record<string, ChoiceOption[]> = {}): jsPDF {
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
  let y = margin

  function header() {
    doc.setFont('helvetica', 'bold')
    doc.setFontSize(16)
    doc.setTextColor(23, 60, 98)
    doc.text(fr ? 'Estimation de réparation' : 'Repair Estimate', margin, y + 5)
    doc.setFontSize(12)
    doc.setTextColor(draft ? 174 : 20, draft ? 40 : 80, draft ? 40 : 140)
    doc.text(draft ? 'DRAFT' : fr ? 'SOUMIS' : 'SUBMITTED', pageWidth - margin, y + 5, { align: 'right' })
    y += 14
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

  function section(title: string) {
    ensureSpace(11)
    doc.setFont('helvetica', 'bold')
    doc.setFontSize(11)
    doc.setTextColor(20, 80, 140)
    doc.text(title, margin, y)
    y += 6
  }

  function row(label: string, value: unknown) {
    const text = value == null || value === '' ? '—' : String(value)
    const wrapped = doc.splitTextToSize(`${label}: ${text}`, contentWidth) as string[]
    ensureSpace(wrapped.length * 4.6 + 2)
    doc.setFont('helvetica', 'normal')
    doc.setFontSize(9)
    doc.setTextColor(35, 48, 62)
    doc.text(wrapped, margin, y)
    y += wrapped.length * 4.6 + 1.5
  }

  header()
  section(fr ? 'Détails de la demande' : 'Request details')
  row(fr ? 'ID de la demande' : 'Request ID', requestId)
  row(fr ? 'État' : 'Status', draft ? 'DRAFT' : fr ? 'Soumis' : 'Submitted')
  row(fr ? 'Titre' : 'Title', record.title)
  row(fr ? 'Client' : 'Customer', record.customer)
  row(fr ? 'Nom du compte' : 'Account name', record.accountName)
  row(fr ? 'Numéro de compte' : 'Account number', record.accountNumber)
  row(fr ? 'Contact' : 'Contact', record.contactMaster?.name || record.customer)
  row(fr ? 'Courriel' : 'Email', record.email)
  row(fr ? 'Téléphone' : 'Phone', record.phone)
  row(fr ? 'Immeuble' : 'Building', record.building)
  row(fr ? 'ID de succursale' : 'Branch ID', record.branchId)
  row(fr ? 'ID de région' : 'Region ID', record.stateId)
  row(fr ? 'ID du type d’équipement' : 'Equipment type ID', record.equipmentTypeId)
  row(fr ? 'ID du type de travail' : 'Job type ID', record.jobTypeId)
  row(fr ? 'Code de devise' : 'Currency code', currencyCode)
  row(fr ? 'Vendeur' : 'Salesperson', record.salesperson)
  row(fr ? 'Marché' : 'Market', record.market)
  row(fr ? 'Version enregistrée' : 'Saved version', record.version)
  row(fr ? 'État de livraison' : 'Export delivery state', record.exportDelivery?.state)

  section(fr ? 'Champs enregistrés de la demande' : 'Saved request fields')
  for (const field of record.fields) {
    const option = choices[field.key]?.find((item) => String(item.value) === field.value)
    const choiceLabel = option ? (fr ? option.fr || option.en : option.en) : undefined
    row(fieldLabels[field.key]?.[fr ? 1 : 0] ?? field.key,
      choiceLabel ? `${choiceLabel} (${field.value})` : field.value)
  }

  section(fr ? 'Équipements' : 'Equipment')
  record.equipment.forEach((item, index) => {
    section(`${fr ? 'Équipement' : 'Equipment'} ${index + 1}`)
    row(fr ? 'Numéro' : 'Number', item.number)
    row(fr ? 'Nom' : 'Name', item.name)
    row(fr ? 'Emplacement' : 'Location', item.location)
    row(fr ? 'Client' : 'Customer', item.customer)
    row('OEM', item.oem)
    row(fr ? 'Âge' : 'Age', item.age)
  })

  section(fr ? 'Forfaits sélectionnés' : 'Selected packages')
  record.packages.forEach((item, index) => {
    section(`${fr ? 'Forfait' : 'Package'} ${index + 1}`)
    row(fr ? 'Numéro' : 'Number', item.number)
    row(fr ? 'Nom' : 'Name', fr ? item.nameFr || item.nameEn : item.nameEn)
    row(fr ? 'Portée' : 'Scope', fr ? item.scopeFr || item.scopeEn : item.scopeEn)
    row(fr ? 'Heures' : 'Hours', item.hours)
    row(fr ? 'Matériaux' : 'Material', item.material)
    row(fr ? 'Équipements associés' : 'Linked equipment', item.allEquipment
      ? fr ? 'Tous les équipements' : 'All equipment'
      : item.equipmentNumbers?.join(', '))
  })

  if (record.laborLines?.length) {
    section(fr ? 'Main-d’œuvre personnalisée' : 'Custom labor')
    record.laborLines.forEach((item, index) => {
      section(`${fr ? 'Ligne' : 'Line'} ${index + 1}`)
      row(fr ? 'Forfait' : 'Package', record.packages.find((p) => p.id === item.packageId)?.number || item.packageId)
      row(fr ? 'Équipement' : 'Equipment', item.equipmentNumber)
      row(fr ? 'Code de rôle' : 'Role code', item.role)
      row(fr ? 'Code de durée' : 'Time code', item.time)
      row(fr ? 'Heures' : 'Hours', item.hours)
      row(fr ? 'Taux' : 'Rate', item.rate)
    })
  }

  if (record.materialLines?.length) {
    section(fr ? 'Matériaux personnalisés' : 'Custom material')
    record.materialLines.forEach((item, index) => {
      section(`${fr ? 'Ligne' : 'Line'} ${index + 1}`)
      row(fr ? 'Forfait' : 'Package', record.packages.find((p) => p.id === item.packageId)?.number || item.packageId)
      row(fr ? 'Équipement' : 'Equipment', item.equipmentNumber)
      row(fr ? 'Description' : 'Description', item.description)
      row(fr ? 'Fournisseur' : 'Vendor', item.vendor)
      row(fr ? 'Pièce' : 'Part', item.part)
      row(fr ? 'Type de pièce' : 'Part type', item.partType)
      row(fr ? 'Unité de mesure' : 'Unit of measure', item.uom)
      row(fr ? 'Quantité' : 'Quantity', item.quantity)
      row(fr ? 'Coût unitaire' : 'Unit cost', item.unitCost)
      row(fr ? 'Prix unitaire' : 'Unit price', item.unitPrice)
      row(fr ? 'Prix de vente' : 'Selling price', item.sellingPrice)
      row(fr ? 'Majoration (%)' : 'Markup (%)', item.markupPercent)
    })
  }

  section(fr ? 'Calcul enregistré par Dataverse' : 'Saved Dataverse calculation')
  if (pricing.re_calculationversion === 'unavailable') {
    row(fr ? 'État du calcul' : 'Calculation status', fr ? 'Indisponible' : 'Unavailable')
  } else if (!pricing.re_calculationversion) {
    row(fr ? 'État du calcul' : 'Calculation status', fr ? 'Aucun calcul enregistré' : 'No saved calculation')
  } else {
    row(fr ? 'Version du calcul' : 'Calculation version', pricing.re_calculationversion)
    row(fr ? 'Date du calcul' : 'Calculated on', pricing.re_calculatedon)
    row(fr ? 'Coût réel total' : 'Total true cost', pricing.re_totaltruecost)
    row(fr ? 'Prix de vente saisi' : 'Entered selling price', pricing.re_sellprice)
    row(fr ? 'Prix de vente suggéré' : 'Suggested selling price', pricing.re_suggestedprice)
    row(fr ? 'Prix suggéré avec pièces KONE' : 'Suggested price with KONE material', pricing.re_suggestedpricewithkonematerial)
    row(fr ? 'Coût estimé des forfaits' : 'Package estimated cost', pricing.re_packageestimatedcost)
    row(fr ? 'Coût de main-d’œuvre personnalisée' : 'Custom labor cost', pricing.re_customlaborcost)
    row(fr ? 'Coût des matériaux personnalisés' : 'Custom material cost', pricing.re_custommaterialcost)
    row(fr ? 'Coût supplémentaire total' : 'Total additional cost', pricing.re_totaladditionalcost)
    row(fr ? 'Taxe d’utilisation' : 'Use tax', pricing.re_usetaxamount)
    row(fr ? 'Fret' : 'Freight', pricing.re_freightamount)
    row(fr ? 'CMII cible de base' : 'Base target CMII', percent(pricing.re_basetargetcmii))
    row(fr ? 'CMII recommandé' : 'Recommended CMII', percent(pricing.re_recommendedcmii))
    row(fr ? 'CMII réel' : 'Actual CMII', percent(pricing.re_actualcmii))
    row(fr ? 'Écart CMII' : 'CMII variance', percent(pricing.re_cmiivariance))
    row(fr ? 'Prime AM' : 'AM incentive', pricing.re_amincentive)
    row(fr ? 'Prime BD' : 'BD incentive', pricing.re_bdincentive)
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
