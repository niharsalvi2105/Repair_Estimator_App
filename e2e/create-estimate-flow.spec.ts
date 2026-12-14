import { test, expect } from '@playwright/test'
import { mockApp } from './helpers/mockApp'
import { CreateEstimatePage, type Detail, type OpportunityData } from './pages/createEstimatePage'

// ==================== CONFIG ====================
// SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
const slowMo = Number(process.env.SLOW_MO) || 0
test.use({ launchOptions: { slowMo } })
// Each action waits slowMo ms, so allow far more time than the 60s default when slowed.
test.describe.configure({ timeout: slowMo ? 600000 : 180000 })

// ==================== TEST DATA ====================
const opportunity: OpportunityData = {
  title: 'Motor repair draft',
  branchSearch: '020',
  equipmentTypeId: 'test-type',
  jobTypeId: 'test-job',
  building: 'Building 42',
  accountSearch: 'Acme',
  contactSearch: 'Draft',
}
const leadSource = { value: '126110001', name: 'Lead Contact', email: 'lead@example.invalid' }
const REQUIRED = 'Required field.'

// Opportunity fields that block Next while empty: id, then how to fill it.
const mandatoryOpportunityFields = (estimate: CreateEstimatePage) => [
  ['estimate-title', () => estimate.fillTitle(opportunity.title)],
  ['branch-select', () => estimate.selectBranch(opportunity.branchSearch)],
  ['equipment-type', () => estimate.selectEquipmentType(opportunity.equipmentTypeId)],
  ['job-type', () => estimate.selectJobType(opportunity.jobTypeId)],
] as const

// Repair request details after Lead Source, in page order. Only the two cost fields are optional.
const details: Detail[] = [
  { key: 're_supervisor', kind: 'text', value: 'Test Supervisor', required: true },
  { key: 're_workcenterrequest', kind: 'choice', required: true },
  { key: 're_numberoftechs', kind: 'number', value: '2', required: true },
  { key: 're_hasbeenapproved', kind: 'choice', required: true },
  { key: 're_nationalaccount', kind: 'choice', required: true },
  { key: 're_emergency', kind: 'choice', required: true },
  { key: 're_subcontractorcost', kind: 'number', value: '1500', required: false },
  { key: 're_customerbudgeted', kind: 'choice', required: true },
  { key: 're_papertype', kind: 'choice', required: true },
  { key: 're_consultantinvolved', kind: 'choice', required: true },
  { key: 're_competingbids', kind: 'choice', required: true },
  { key: 're_statedlaborrate', kind: 'number', value: '125', required: false },
  { key: 're_proposallanguage', kind: 'choice', required: true },
]

// ==================== TESTS ====================
test.describe('Create estimate flow', () => {
  let estimate: CreateEstimatePage

  test.beforeEach(async ({ page }) => {
    await mockApp(page)
    await page.goto('/')
    estimate = new CreateEstimatePage(page)
    await estimate.openNewRequest()
  })

  test.afterEach(async ({ page }, testInfo) => {
    if (testInfo.status !== 'passed') return
    // Both tests end on Equipment & packages; hold it briefly before the browser closes.
    await estimate.expectStep('2')
    await page.waitForTimeout(3000)
  })

  test('test 1: positive flow, valid data in every field reaches the equipment and packages step', async () => {
    await estimate.fillOpportunity(opportunity)
    await expect(estimate.emailInput).toHaveValue('draft@example.invalid')

    await estimate.fillLeadSource(leadSource)
    for (const detail of details) await estimate.fillDetail(detail)

    await estimate.clickNext()
    await estimate.expectStep('2')
    await estimate.selectEquipmentAndPackage('TEST', 'PK')
  })

  test('test 2: negative flow, missing or invalid values show errors until valid data is entered', async () => {
    for (const [id, fill] of mandatoryOpportunityFields(estimate)) {
      await estimate.clickNextStayingOnStep1()
      await estimate.expectError(id, REQUIRED)
      await estimate.expectInvalid(id)
      await fill()
      await estimate.expectErrorCleared(id)
    }

    // Proposal language defaults to the app language, so clear it to see its error.
    await estimate.centerInView(estimate.requestField('re_proposallanguage'))
    await estimate.requestField('re_proposallanguage').selectOption('')
    await estimate.clickNextStayingOnStep1()

    await estimate.expectError('request-re_leadsource', 'Select a lead source.')
    await estimate.selectLeadSource(leadSource.value)
    await estimate.expectErrorCleared('request-re_leadsource')
    await estimate.expectError('request-re_leadcontactname', 'Enter the lead source name.')
    await estimate.fillText('re_leadcontactname', leadSource.name)
    await estimate.expectErrorCleared('request-re_leadcontactname')
    await estimate.expectError('request-re_leadsourceemail', 'Enter the lead source email.')
    await estimate.fillText('re_leadsourceemail', 'not-an-email')
    await estimate.expectError('request-re_leadsourceemail', 'Enter a valid email address.')
    await estimate.fillText('re_leadsourceemail', leadSource.email)
    await estimate.expectErrorCleared('request-re_leadsourceemail')

    // Extra invalid values checked after "Required field." and before the valid one.
    const invalidFirst: Record<string, () => Promise<void>> = {
      re_supervisor: async () => {
        await estimate.requestField('re_supervisor').fill('   ')
        await estimate.clickNextStayingOnStep1()
        await estimate.expectError('request-re_supervisor', 'Enter a value containing at least one non-whitespace character.')
      },
      re_numberoftechs: async () => {
        await estimate.fillRejectedNumber('re_numberoftechs', '0', 'rangeUnderflow')
        await estimate.fillRejectedNumber('re_numberoftechs', '5', 'rangeOverflow')
      },
    }
    for (const detail of details.filter((item) => item.required)) {
      const id = `request-${detail.key}`
      await estimate.expectError(id, REQUIRED)
      await invalidFirst[detail.key]?.()
      await estimate.fillDetail(detail)
      await estimate.expectErrorCleared(id)
    }

    // Optional cost fields are only validated when filled.
    await estimate.fillRejectedNumber('re_subcontractorcost', '-5', 'rangeUnderflow')
    await estimate.fillNumber('re_subcontractorcost', '1500')
    await estimate.requestField('re_statedlaborrate').fill('-1')
    await estimate.expectError('request-re_statedlaborrate',
      'Enter a valid hourly rate of zero or more, or leave this field blank.')
    await estimate.fillNumber('re_statedlaborrate', '125')
    await estimate.expectErrorCleared('request-re_statedlaborrate')

    await estimate.clickNext()
  })
})
