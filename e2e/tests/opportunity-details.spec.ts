import { test, expect } from '@playwright/test'
import { mockApp } from '../helpers/mockApp'
import { details, leadSource, leadSourceCases, opportunity } from '../helpers/testData'
import { OpportunityDetailsPage } from '../pages/opportunityDetailsPage'

// ==================== CONFIG ====================
// SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
const slowMo = Number(process.env.SLOW_MO) || 0
// Overrides fullyParallel in the Playwright config: tests in this file run one after another, in order.
// Each action waits slowMo ms, so allow far more time than the 60s default when slowed.
test.describe.configure({ mode: 'default', timeout: slowMo ? 600000 : 180000 })

const REQUIRED = 'Required field.'

// Opportunity fields that block Next while empty: id, then how to fill it.
const mandatoryOpportunityFields = (opportunityPage: OpportunityDetailsPage) => [
  ['estimate-title', () => opportunityPage.fillTitle(opportunity.title)],
  ['branch-select', () => opportunityPage.selectBranch(opportunity.branchSearch)],
  ['equipment-type', () => opportunityPage.selectEquipmentType(opportunity.equipmentTypeId)],
  ['job-type', () => opportunityPage.selectJobType(opportunity.jobTypeId)],
] as const

// ==================== TESTS ====================
test.describe('Opportunity details step', () => {
  let opportunityPage: OpportunityDetailsPage

  test.beforeEach(async ({ page }) => {
    await mockApp(page)
    await page.goto('/')
    opportunityPage = new OpportunityDetailsPage(page)
    await opportunityPage.openNewRequest()
  })

  test.afterEach(async ({ page }, testInfo) => {
    if (testInfo.status !== 'passed') return
    // Both tests end on Equipment & packages; hold it briefly before the browser closes.
    await opportunityPage.expectStep('2')
    await page.waitForTimeout(3000)
  })

  test('test 1: positive flow, valid data in every field moves to the equipment and packages step', async () => {
    await opportunityPage.fillOpportunity(opportunity)
    await expect(opportunityPage.emailInput).toHaveValue('draft@example.invalid')
    await opportunityPage.expectLeadSourceFieldsHidden()
    for (const source of leadSourceCases) await opportunityPage.expectLeadSourceFields(source)
    await opportunityPage.fillLeadSource(leadSource)
    for (const detail of details) await opportunityPage.fillDetail(detail)

    await opportunityPage.clickNext()
    await opportunityPage.expectStep('2')
  })

  test('test 2: negative flow, missing or invalid values show errors until valid data is entered', async () => {
    for (const [id, fill] of mandatoryOpportunityFields(opportunityPage)) {
      await opportunityPage.clickNextStayingOnStep1()
      await opportunityPage.expectError(id, REQUIRED)
      await opportunityPage.expectInvalid(id)
      await fill()
      await opportunityPage.expectErrorCleared(id)
    }

    // Proposal language defaults to the app language, so clear it to see its error.
    await opportunityPage.centerInView(opportunityPage.requestField('re_proposallanguage'))
    await opportunityPage.requestField('re_proposallanguage').selectOption('')
    await opportunityPage.clickNextStayingOnStep1()

    await opportunityPage.expectError('request-re_leadsource', 'Select a lead source.')
    await opportunityPage.selectLeadSource(leadSource.value)
    await opportunityPage.expectErrorCleared('request-re_leadsource')
    await opportunityPage.expectError('request-re_leadcontactname', 'Enter the lead source name.')
    await opportunityPage.fillText('re_leadcontactname', leadSource.name)
    await opportunityPage.expectErrorCleared('request-re_leadcontactname')
    await opportunityPage.expectError('request-re_leadsourceemail', 'Enter the lead source email.')
    await opportunityPage.fillText('re_leadsourceemail', 'not-an-email')
    await opportunityPage.expectError('request-re_leadsourceemail', 'Enter a valid email address.')
    await opportunityPage.fillText('re_leadsourceemail', leadSource.email)
    await opportunityPage.expectErrorCleared('request-re_leadsourceemail')

    // Extra invalid values checked after "Required field." and before the valid one.
    const invalidFirst: Record<string, () => Promise<void>> = {
      re_supervisor: async () => {
        await opportunityPage.requestField('re_supervisor').fill('   ')
        await opportunityPage.clickNextStayingOnStep1()
        await opportunityPage.expectError('request-re_supervisor',
          'Enter a value containing at least one non-whitespace character.')
      },
      re_numberoftechs: async () => {
        await opportunityPage.fillRejectedNumber('re_numberoftechs', '0', 'rangeUnderflow')
        await opportunityPage.fillRejectedNumber('re_numberoftechs', '5', 'rangeOverflow')
      },
    }
    for (const detail of details.filter((item) => item.required)) {
      const id = `request-${detail.key}`
      await opportunityPage.expectError(id, REQUIRED)
      await invalidFirst[detail.key]?.()
      await opportunityPage.fillDetail(detail)
      await opportunityPage.expectErrorCleared(id)
    }

    // Optional cost fields are only validated when filled.
    await opportunityPage.fillRejectedNumber('re_subcontractorcost', '-5', 'rangeUnderflow')
    await opportunityPage.fillNumber('re_subcontractorcost', '1500')
    await opportunityPage.requestField('re_statedlaborrate').fill('-1')
    await opportunityPage.expectError('request-re_statedlaborrate',
      'Enter a valid hourly rate of zero or more, or leave this field blank.')
    await opportunityPage.fillNumber('re_statedlaborrate', '125')
    await opportunityPage.expectErrorCleared('request-re_statedlaborrate')

    await opportunityPage.clickNext()
  })
})
