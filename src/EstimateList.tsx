import { useEffect, useRef, useState, type KeyboardEvent } from 'react'
import {
  listEstimates, type EstimateSummary,
} from './data/repairEstimatorRepository'
import { DataverseError } from './data/dataverseOperation'
import type { Market } from './data/estimateQuery'
import { draftOperation } from './data/draftRepository'
import { shareErrorMessage, validRecipientList } from './data/estimateShareValidation'
import { sendEstimateShare } from './data/estimateShare'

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
    share: 'Share',
    downloading: 'Preparing PDF…',
    sharing: 'Preparing to share…',
    downloadSuccess: 'PDF download started.',
    shareSuccess: 'The repair estimate was queued for email.',
    shareDialogTitle: 'Share repair estimate',
    recipient: 'Recipient email',
    recipientHelp: 'Separate multiple addresses with semicolons.',
    subject: 'Subject',
    message: 'Message',
    send: 'Send email',
    sending: 'Sending…',
    cancel: 'Cancel',
    recipientInvalid: 'Enter one or more valid email addresses, separated by semicolons.',
    downloadError: 'Could not download the PDF.',
    shareError: 'Could not share the PDF.',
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
    share: 'Partager',
    downloading: 'Préparation du PDF…',
    sharing: 'Préparation du partage…',
    downloadSuccess: 'Téléchargement du PDF lancé.',
    shareSuccess: 'Le devis de réparation a été mis en file d’attente pour envoi par courriel.',
    shareDialogTitle: 'Partager le devis de réparation',
    recipient: 'Adresse du destinataire',
    recipientHelp: 'Séparez plusieurs adresses par des points-virgules.',
    subject: 'Objet',
    message: 'Message',
    send: 'Envoyer le courriel',
    sending: 'Envoi…',
    cancel: 'Annuler',
    recipientInvalid: 'Saisissez une ou plusieurs adresses courriel valides, séparées par des points-virgules.',
    downloadError: 'Impossible de télécharger le PDF.',
    shareError: 'Impossible de partager le PDF.',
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
  const [pdfAction, setPdfAction] = useState<{ id: string; action: 'download' | 'share' }>()
  const [downloadFeedback, setDownloadFeedback] = useState<{ id: string; error: boolean; message: string }>()
  const [shareTarget, setShareTarget] = useState<{ id: string; title: string }>()
  const [shareRecipient, setShareRecipient] = useState('')
  const [shareMessage, setShareMessage] = useState('')
  const shareDialog = useRef<HTMLFormElement>(null)
  const shareOpener = useRef<HTMLElement | null>(null)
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

  useEffect(() => {
    if (shareTarget || pdfAction || !shareOpener.current) return
    const opener = shareOpener.current
    shareOpener.current = null
    if (opener.isConnected) opener.focus()
  }, [shareTarget, pdfAction])

  function shareDialogKeyDown(event: KeyboardEvent<HTMLFormElement>) {
    if (event.key === 'Escape') {
      event.preventDefault()
      if (!pdfAction) setShareTarget(undefined)
      return
    }
    if (event.key !== 'Tab' || !shareDialog.current) return
    const focusable = Array.from(shareDialog.current.querySelectorAll<HTMLElement>(
      'button, input, textarea, select, a[href], [tabindex]:not([tabindex="-1"])',
    )).filter(element => !element.hasAttribute('disabled'))
    if (!focusable.length) { event.preventDefault(); return }
    const first = focusable[0]
    const last = focusable[focusable.length - 1]
    const active = document.activeElement
    if (event.shiftKey && (active === first || !shareDialog.current.contains(active))) {
      event.preventDefault(); last.focus()
    } else if (!event.shiftKey && (active === last || !shareDialog.current.contains(active))) {
      event.preventDefault(); first.focus()
    }
  }

  const statuses: Record<number, string> = {
    126110000: t.draft, 126110001: t.pending, 126110002: t.submitted, 126110003: t.complete,
  }
  const statusClasses: Record<number, string> = {
    126110001: 'status-pending', 126110002: 'status-submitted', 126110003: 'status-complete',
  }

  async function exportEstimatePdf(id: string, action: 'download' | 'share') {
    if (pdfAction) return
    setPdfAction({ id, action })
    setDownloadFeedback(undefined)
    try {
      const saved = await draftOperation({ mode: 'load', id })
      if (saved.id.toLowerCase() !== id.toLowerCase() || ![126110000, 126110002].includes(saved.status ?? -1))
        throw new Error('This request is no longer an available draft or submitted estimate.')
      if (!saved.version) throw new Error('The saved request has no version. Reload the request before downloading.')
      const { createSavedEstimatePdf } = await import('./data/estimatePdfDocument')
      const { blob, filename } = await createSavedEstimatePdf(saved, language)
      if (action === 'share') {
        const file = new File([blob], filename, { type: 'application/pdf' })
        const subject = language === 'fr'
          ? `Devis de réparation à vérifier : ${saved.number || saved.title || saved.id}`
          : `Repair estimate for review: ${saved.number || saved.title || saved.id}`
        await sendEstimateShare(file, {
          estimateId: saved.id,
          recipient: shareRecipient.trim(),
          subject,
          message: shareMessage.trim() || (language === 'fr'
            ? 'Bonjour,\n\nVeuillez examiner le devis de réparation en pièce jointe et fournir votre approbation.\n\nMerci.'
            : 'Hello,\n\nPlease review the attached repair estimate and provide your approval.\n\nThank you.'),
        })
        setShareTarget(undefined)
        setDownloadFeedback({ id, error: false, message: t.shareSuccess })
        return
      }
      downloadBlob(blob, filename)
      setDownloadFeedback({ id, error: false, message: t.downloadSuccess })
    } catch (reason) {
      const detail = reason instanceof Error ? reason.message : String(reason)
      setDownloadFeedback({ id, error: true, message: action === 'share'
        ? shareErrorMessage(reason, language)
        : `${t.downloadError} ${detail}` })
    } finally {
      setPdfAction(undefined)
    }
  }

  function downloadBlob(blob: Blob, filename: string) {
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = filename
    document.body.append(link)
    link.click()
    link.remove()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  }

  function validRecipients(value: string) {
    return validRecipientList(value)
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
                            disabled={Boolean(pdfAction)} aria-busy={pdfAction?.id === record.re_repairestimateid && pdfAction.action === 'download'}
                            aria-label={`${pdfAction?.id === record.re_repairestimateid && pdfAction.action === 'download' ? t.downloading : t.download} ${record.re_estimatename || record.re_repairestimateid}`}
                            title={t.download} onClick={() => void exportEstimatePdf(record.re_repairestimateid, 'download')}>
                            <svg viewBox="0 0 20 20" aria-hidden="true" focusable="false">
                              <path d="M10 2v10m0 0 4-4m-4 4L6 8M3 14v3h14v-3" />
                            </svg>
                            <span className="request-action-label">{pdfAction?.id === record.re_repairestimateid && pdfAction.action === 'download' ? t.downloading : t.download}</span>
                          </button>
                        )}
                        {[126110000, 126110002].includes(record.re_estimatestatus) && (
                          <button type="button" className="button secondary request-share-button"
                            disabled={Boolean(pdfAction)} aria-busy={pdfAction?.id === record.re_repairestimateid && pdfAction.action === 'share'}
                            aria-label={`${pdfAction?.id === record.re_repairestimateid && pdfAction.action === 'share' ? t.sharing : t.share} ${record.re_estimatename || record.re_repairestimateid}`}
                            title={t.share} onClick={(event) => {
                              shareOpener.current = event.currentTarget
                              setShareRecipient('')
                              setShareMessage(language === 'fr'
                                ? 'Bonjour,\n\nVeuillez examiner le devis de réparation en pièce jointe et fournir votre approbation.\n\nMerci.'
                                : 'Hello,\n\nPlease review the attached repair estimate and provide your approval.\n\nThank you.')
                              setShareTarget({ id: record.re_repairestimateid, title: record.re_estimatename || record.re_repairestimateid })
                            }}>
                            <svg viewBox="0 0 20 20" aria-hidden="true" focusable="false">
                              <path d="M7 10.5 13 6m-6 3.5 6 4.5M5 12a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5Zm10-5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5Zm0 11a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5Z" />
                            </svg>
                            <span className="request-action-label">{pdfAction?.id === record.re_repairestimateid && pdfAction.action === 'share' ? t.sharing : t.share}</span>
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
      {shareTarget && <div className="modal-backdrop">
        <form ref={shareDialog} className="app-modal share-estimate-dialog" role="dialog" aria-modal="true" aria-labelledby="share-estimate-title"
          onKeyDown={shareDialogKeyDown}
          onSubmit={(event) => {
            event.preventDefault()
            if (validRecipients(shareRecipient)) void exportEstimatePdf(shareTarget.id, 'share')
          }}>
          <div className="share-dialog-heading">
            <span className="share-dialog-icon" aria-hidden="true">
              <svg viewBox="0 0 20 20"><path d="M7 10.5 13 6m-6 3.5 6 4.5M5 12a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5Zm10-5a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5Zm0 11a2.5 2.5 0 1 0 0-5 2.5 2.5 0 0 0 0 5Z" /></svg>
            </span>
            <div>
              <span className="share-dialog-kicker">{language === 'fr' ? 'VÉRIFICATION ET APPROBATION' : 'REVIEW & APPROVAL'}</span>
              <h2 id="share-estimate-title">{t.shareDialogTitle}</h2>
              <p className="field-help">{shareTarget.title}</p>
            </div>
          </div>
          <div className="share-attachment-card">
            <span className="share-pdf-badge" aria-hidden="true">PDF</span>
            <div>
              <strong>{language === 'fr' ? 'Devis joint automatiquement' : 'Estimate attached automatically'}</strong>
              <span>{language === 'fr'
                ? 'Le PDF enregistré le plus récent sera envoyé pour vérification et approbation.'
                : 'The latest saved PDF will be sent for review and approval.'}</span>
            </div>
          </div>
          <div className="share-form-field">
            <label htmlFor="share-recipient">
              {language === 'fr' ? 'Adresse(s) du destinataire' : 'Recipient email address(es)'}<span className="required">*</span>
            </label>
            <input id="share-recipient" className="text-input" type="text" inputMode="email" required autoFocus
              placeholder={language === 'fr' ? 'responsable@entreprise.com; approbateur@entreprise.com' : 'manager@company.com; approver@company.com'}
              aria-describedby="share-recipient-help" aria-invalid={!validRecipients(shareRecipient)}
              value={shareRecipient} onChange={(event) => setShareRecipient(event.target.value)} />
            <p id="share-recipient-help" className={shareRecipient && !validRecipients(shareRecipient) ? 'field-error' : 'field-help'}>
              {shareRecipient && !validRecipients(shareRecipient) ? t.recipientInvalid : t.recipientHelp}
            </p>
          </div>
          <div className="share-form-field">
            <label htmlFor="share-message">
              {language === 'fr' ? 'Message au destinataire' : 'Message to recipient'}<span className="required">*</span>
            </label>
            <textarea id="share-message" className="text-input request-textarea" required rows={7}
              aria-describedby="share-message-help"
              value={shareMessage} onChange={(event) => setShareMessage(event.target.value)} />
            <p id="share-message-help" className="field-help">
              {language === 'fr'
                ? 'Les paragraphes, sauts de ligne et puces saisies sont conservés dans le courriel.'
                : 'Paragraphs, line breaks, and bullet points are preserved in the email.'}
            </p>
          </div>
          {downloadFeedback?.id === shareTarget.id && downloadFeedback.error &&
            <div className="share-error" role="alert">
              <strong>{language === 'fr' ? 'Le courriel n’a pas été envoyé' : 'Email was not sent'}</strong>
              <span>{downloadFeedback.message}</span>
            </div>}
          <div className="modal-actions">
            <button type="button" className="button secondary" disabled={Boolean(pdfAction)}
              onClick={() => setShareTarget(undefined)}>{t.cancel}</button>
            <button type="submit" className="button primary"
              disabled={Boolean(pdfAction) || !validRecipients(shareRecipient) || !shareMessage.trim()}>
              {pdfAction?.action === 'share' ? t.sending : t.send}
            </button>
          </div>
        </form>
      </div>}
    </div>
  )
}
