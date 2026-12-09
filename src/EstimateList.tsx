import { useEffect, useState } from 'react'
import { getTransactionCurrencyCode, listEstimates, type EstimateSummary } from './data/repairEstimatorRepository'
import { DataverseError } from './data/dataverseOperation'
import type { Market } from './data/estimateQuery'
import { draftOperation } from './data/draftRepository'
import { choiceOptionSets } from './data/draftChoices'
import { getDraftChoices } from './data/draftChoiceRepository'

const text = {
  en: {
    search: 'Search request ID, customer or building (starts with)',
    status: 'Status', all: 'All statuses', loading: 'Loading requests...',
    empty: 'No accessible requests match these filters.',
    error: 'Could not load repair requests.', denied: 'Dataverse denied access to these requests.',
    retry: 'Retry', previous: 'Previous', next: 'Next', page: 'Page',
    request: 'Request', requestId: 'Request ID', customer: 'Customer', building: 'Building', created: 'Created',
    draft: 'Draft', pending: 'Pending', submitted: 'Submitted', complete: 'Complete', unknown: 'Unknown status',
    scope: 'Only records allowed by your Dataverse permissions are returned.',
    ownScope: 'Only your own requests are shown.',
    open: 'Open draft',
    view: 'View estimate',
    download: 'Download',
    downloading: 'Preparing PDF…',
    downloadSuccess: 'PDF download started.',
    downloadError: 'Could not download the PDF.',
    automation: 'Submission locked — check automation',
  },
  fr: {
    search: 'Rechercher par début de numéro, client ou immeuble',
    status: 'État', all: 'Tous les états', loading: 'Chargement des demandes…',
    empty: 'Aucune demande accessible ne correspond aux filtres.',
    error: 'Impossible de charger les demandes.', denied: 'Dataverse a refusé l’accès à ces demandes.',
    retry: 'Réessayer', previous: 'Précédent', next: 'Suivant', page: 'Page',
    request: 'Demande', requestId: 'ID de la demande', customer: 'Client', building: 'Immeuble', created: 'Création',
    draft: 'Brouillon', pending: 'En attente', submitted: 'Envoyée', complete: 'Terminée', unknown: 'État inconnu',
    scope: 'Seules les demandes autorisées par Dataverse sont affichées.',
    ownScope: 'Seules vos propres demandes sont affichées.',
    open: 'Ouvrir le brouillon',
    view: 'Consulter le devis',
    download: 'Télécharger',
    downloading: 'Préparation du PDF…',
    downloadSuccess: 'Téléchargement du PDF lancé.',
    downloadError: 'Impossible de télécharger le PDF.',
    automation: 'Soumission verrouillée — vérifier le flux',
  },
}

export function EstimateList(props: {
  language: 'en' | 'fr'; market: Market; onOpen?: (id: string) => void; busy?: boolean; search?: string; recent?: boolean
  onClone?: (id: string, name: string) => void
  ownerId: string | null
}) {
  const [status, setStatus] = useState('')
  return <PagedEstimateList key={`${props.ownerId}:${props.market}:${props.search ?? ''}:${status}`} {...props}
    status={status} onStatusChange={setStatus} />
}

function PagedEstimateList({ language, market, ownerId, onOpen, onClone, busy = false, search = '', status, onStatusChange, recent = false }: {
  language: 'en' | 'fr'; market: Market; onOpen?: (id: string) => void; busy?: boolean; search?: string
  status: string; onStatusChange: (value: string) => void
  recent?: boolean
  ownerId: string | null
  onClone?: (id: string, name: string) => void
}) {
  const t = text[language]
  const [tokens, setTokens] = useState<(string | undefined)[]>([undefined])
  const [nextToken, setNextToken] = useState<string>()
  const [records, setRecords] = useState<EstimateSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<{ message: string; denied: boolean }>()
  const [downloadingId, setDownloadingId] = useState<string>()
  const [downloadFeedback, setDownloadFeedback] = useState<{ id: string; error: boolean; message: string }>()
  const [retry, setRetry] = useState(0)
  const skipToken = tokens[tokens.length - 1]

  useEffect(() => {
    let cancelled = false
    const timer = setTimeout(() => {
      setLoading(true)
      setError(undefined)
      void listEstimates({ search, status, skipToken, market, recent, ownerId: ownerId ?? undefined })
        .then((page) => {
          if (cancelled) return
          setRecords(page.records)
          setNextToken(page.skipToken)
        })
        .catch((reason: unknown) => {
          if (cancelled) return
          setError({
            message: reason instanceof Error ? reason.message : 'Unexpected Dataverse error.',
            denied: reason instanceof DataverseError && reason.status === 403,
          })
        })
        .finally(() => { if (!cancelled) setLoading(false) })
    }, 300)
    return () => { cancelled = true; clearTimeout(timer) }
  }, [search, status, skipToken, retry, market, recent, ownerId])

  const statuses: Record<number, string> = {
    126110000: t.draft, 126110001: t.pending, 126110002: t.submitted, 126110003: t.complete,
  }
  const statusClasses: Record<number, string> = {
    126110001: 'status-pending', 126110002: 'status-submitted', 126110003: 'status-complete',
  }

  async function downloadEstimate(id: string) {
    if (downloadingId) return
    setDownloadingId(id)
    setDownloadFeedback(undefined)
    try {
      const saved = await draftOperation({ mode: 'load', id })
      if (saved.id.toLowerCase() !== id.toLowerCase() || ![126110000, 126110002].includes(saved.status ?? -1))
        throw new Error('This request is no longer an available draft or submitted estimate.')
      if (!saved.version) throw new Error('The saved request has no version. Reload the request before downloading.')
      const [{ getSavedPricing }, { createEstimatePdf, estimatePdfFilename }] = await Promise.all([
        import('./data/pricingRepository'),
        import('./data/estimatePdf'),
      ])
      const choiceKeys = saved.fields.filter((field) => field.value && field.key in choiceOptionSets)
        .map((field) => field.key)
      const [pricing, choices] = await Promise.all([
        getSavedPricing(saved.id, saved.version),
        choiceKeys.length
          ? getDraftChoices(choiceKeys)
          : Promise.resolve({}),
      ])
      const currencyCode = await getTransactionCurrencyCode(pricing._transactioncurrencyid_value)
      const pdf = createEstimatePdf(saved, pricing, language, currencyCode, choices)
      const url = URL.createObjectURL(pdf.output('blob'))
      const link = document.createElement('a')
      link.href = url
      link.download = estimatePdfFilename(saved)
      document.body.append(link)
      link.click()
      link.remove()
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
      setDownloadFeedback({ id, error: false, message: t.downloadSuccess })
    } catch (reason) {
      const detail = reason instanceof Error ? reason.message : String(reason)
      setDownloadFeedback({ id, error: true, message: `${t.downloadError} ${detail}` })
    } finally {
      setDownloadingId(undefined)
    }
  }

  return (
    <div className={`estimate-list${recent ? ' recent-estimate-list' : ''}`}>
      {!recent && <><p className="field-help">{ownerId === null ? t.scope : t.ownScope}</p>
      <div className="request-filters">
        {search && <p className="field-help">{t.search}: <strong>{search}</strong></p>}
        <label className="field-label">
          {t.status}
          <select className="text-input" value={status} onChange={(event) => {
            onStatusChange(event.target.value)
          }}>
            <option value="">{t.all}</option>
            {Object.entries(statuses).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
        </label>
      </div></>}
      {loading ? <p className="inline-state" role="status">{t.loading}</p> : error ? (
        <div className="error-box" role="alert">
          <strong>{error.denied ? t.denied : t.error}</strong>
          <span>{error.message}</span>
          <button className="button secondary" onClick={() => {
            setLoading(true); setRetry((value) => value + 1)
          }}>{t.retry}</button>
        </div>
      ) : (
        <>
          {records.length === 0 ? <p className="inline-state">{t.empty}</p> : (
            <div className="request-records">
              {recent && <div className="recent-column-headings" aria-hidden="true">
                <span>{t.request}</span><span>{t.customer}</span><span>{t.building}</span>
                <span>{t.created}</span><span>{t.status}</span><span>Action</span>
              </div>}
              {(recent ? records.slice(0, 5) : records).map((record) => (
                <article className="request-record" key={record.re_repairestimateid}>
                  <div className="request-record-heading">
                    <h3>{record.re_estimatename || '—'}
                      <small className="request-id">{t.requestId}: {record.re_repairestimateid}</small>
                    </h3>
                    <div className="request-record-actions">
                      <span className={`preview-badge ${statusClasses[record.re_estimatestatus] ?? ''}`}>{record.exportRequestId && record.re_estimatestatus === 126110000
                        ? t.automation : statuses[record.re_estimatestatus] ?? t.unknown}</span>
                      <div className="request-record-action-buttons">
                        {[126110000, 126110002].includes(record.re_estimatestatus) && onOpen && (
                          <button className="button secondary" disabled={busy}
                            onClick={() => onOpen(record.re_repairestimateid)}>{record.re_estimatestatus === 126110000 && !record.exportRequestId ? t.open : t.view}</button>
                        )}
                        {!recent && onClone && <button className="button secondary" disabled={busy}
                          onClick={() => onClone(record.re_repairestimateid, record.re_estimatename || '—')}>
                          {language === 'fr' ? 'Cloner' : 'Clone'}</button>}
                        {[126110000, 126110002].includes(record.re_estimatestatus) && (
                          <button type="button" className="button secondary request-download-button"
                            disabled={Boolean(downloadingId)} aria-busy={downloadingId === record.re_repairestimateid}
                            aria-label={`${downloadingId === record.re_repairestimateid ? t.downloading : t.download} ${record.re_estimatename || record.re_repairestimateid}`}
                            title={t.download} onClick={() => void downloadEstimate(record.re_repairestimateid)}>
                            <svg viewBox="0 0 20 20" aria-hidden="true" focusable="false">
                              <path d="M10 2v10m0 0 4-4m-4 4L6 8M3 14v3h14v-3" />
                            </svg>
                            {downloadingId === record.re_repairestimateid ? t.downloading : t.download}
                          </button>
                        )}
                      </div>
                    </div>
                  </div>
                  <dl className="request-record-details">
                    <div><dt>{t.customer}</dt><dd>{record.re_customername || '—'}</dd></div>
                    <div><dt>{t.building}</dt><dd>{record.re_buildingname || '—'}</dd></div>
                    <div><dt>{t.created}</dt><dd>{record.createdon
                      ? new Intl.DateTimeFormat(language === 'fr' ? 'fr-CA' : 'en-US', { dateStyle: 'medium' }).format(new Date(record.createdon))
                      : '—'}</dd></div>
                  </dl>
                  {downloadFeedback?.id === record.re_repairestimateid && <p className="request-download-feedback"
                    role={downloadFeedback.error ? 'alert' : 'status'} aria-live="polite">{downloadFeedback.message}</p>}
                </article>
              ))}
            </div>
          )}
          {!recent && <div className="request-pagination">
            <button className="button secondary" disabled={tokens.length === 1} onClick={() => {
              setLoading(true); setTokens((current) => current.slice(0, -1))
            }}>{t.previous}</button>
            <span>{t.page} {tokens.length}</span>
            <button className="button secondary" disabled={!nextToken} onClick={() => {
              if (!nextToken) return
              setLoading(true); setTokens((current) => [...current, nextToken])
            }}>{t.next}</button>
          </div>}
        </>
      )}
    </div>
  )
}
