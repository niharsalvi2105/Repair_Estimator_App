import { Re_DraftEstimateService } from '../generated/services/Re_DraftEstimateService'
import { unwrap, withTimeout } from './dataverseOperation'
import { MAX_SUBMISSION_BYTES, parseDraft, serializeDraft, type DraftRecord } from './draftContract'
import { measureOperation } from './performance'

export { draftInputs, type DraftRecord } from './draftContract'

export async function draftOperation(input: DraftRecord | { mode: 'load' | 'clonesource'; id: string }): Promise<DraftRecord> {
  return measureOperation(`draft-${input.mode}`, async () => {
    const result = unwrap(await withTimeout(
      Re_DraftEstimateService.re_DraftEstimate(serializeDraft(
        input, input.mode === 'submit' ? MAX_SUBMISSION_BYTES : undefined,
      )), 120000,
    ))
    if (typeof result?.ResultJson !== 'string') throw new Error('The draft service returned an invalid response.')
    return parseDraft(JSON.parse(result.ResultJson))
  })
}

export async function getRequestorProfile(): Promise<{ name: string; email: string }> {
  const result = unwrap(await withTimeout(
    Re_DraftEstimateService.re_DraftEstimate(serializeDraft({ mode: 'requestor' })), 120000,
  ))
  if (typeof result?.ResultJson !== 'string')
    throw new Error('The requestor profile service returned an invalid response.')
  const profile: unknown = JSON.parse(result.ResultJson)
  if (!isRequestorProfile(profile))
    throw new Error('The requestor profile service returned incomplete data.')
  return profile
}

function isRequestorProfile(value: unknown): value is { name: string; email: string } {
  return !!value && typeof value === 'object' &&
    typeof (value as Record<string, unknown>).name === 'string' &&
    typeof (value as Record<string, unknown>).email === 'string'
}
