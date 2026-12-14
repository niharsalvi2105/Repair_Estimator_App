import { Re_EstimateExportService } from '../generated/services/Re_EstimateExportService'
import { unwrap } from './dataverseOperation'
import { formatShareMessageHtml } from './estimateShareValidation'

export type EstimateShareInput = {
  recipient: string
  subject: string
  message: string
  estimateId: string
}

export async function sendEstimateShare(file: File, input: EstimateShareInput): Promise<void> {
  const result = await Re_EstimateExportService.re_EstimateExport(JSON.stringify({
    operation: 'share',
    estimateId: input.estimateId,
    recipient: input.recipient,
    subject: input.subject,
    message: formatShareMessageHtml(input.message),
    filename: file.name,
    attachmentBase64: await blobToBase64(file),
  }))
  const raw = unwrap(result).ResultJson
  if (typeof raw !== 'string') throw new Error('The sharing request did not return a queued result.')
  const response = JSON.parse(raw) as { requestId?: string; state?: string }
  if (!response.requestId) throw new Error('The sharing request was not queued.')
}

export async function blobToBase64(blob: Blob): Promise<string> {
  const bytes = new Uint8Array(await blob.arrayBuffer())
  let binary = ''
  for (let index = 0; index < bytes.length; index += 0x8000)
    binary += String.fromCharCode(...bytes.subarray(index, index + 0x8000))
  return btoa(binary)
}
