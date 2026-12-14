import { test, expect, type Locator, type Page } from '@playwright/test'
import { mockApp } from './helpers/mockApp'

// SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
const slowMo = Number(process.env.SLOW_MO) || 0
test.use({ launchOptions: { slowMo } })
// Each action waits slowMo ms, so allow far more time than the 60s default when slowed.
test.describe.configure({ timeout: slowMo ? 600000 : 180000 })

const nextButton = (page: Page) => page.locator('.footer-actions .footer-next-action')
const currentStep = (page: Page) => page.locator('.stepper [aria-current="step"] .step-number')
const pause = (page: Page) => page.waitForTimeout(1500)

// Centers an element so its dropdown list opens fully inside the viewport.
const centerInView = (locator: Locator) =>
  locator.evaluate((el) => el.scrollIntoView({ block: 'center' }), undefined, { timeout: 10000 })

async function clickNext(page: Page) {
  await centerInView(nextButton(page))
  await nextButton(page).click()
}

async function clickNextStayingOnStep1(page: Page) {
  await clickNext(page)
  await expect(currentStep(page)).toHaveText('1')
}

async function pickFromList(input: Locator, text: string, options: Locator) {
  await centerInView(input)
  await input.fill(text)
  await expect(options).toBeVisible()
  await centerInView(options)
}

async function pickNativeOption(select: Locator, value: string) {
  await centerInView(select)
  await select.selectOption(value)
}

// Opportunity fields that block Next while empty.
const opportunity = {
  title: (page: Page) => page.locator('#estimate-title').fill('Motor repair draft'),
  branch: async (page: Page) => {
    const branch = page.locator('#branch-select')
    await pickFromList(branch, '020', page.locator('#branch-options'))
    await branch.press('ArrowDown')
    await branch.press('Enter')
  },
  equipmentType: (page: Page) => pickNativeOption(page.locator('#equipment-type'), 'test-type'),
  jobType: (page: Page) => pickNativeOption(page.locator('#job-type'), 'test-job'),
}

async function fillOpportunity(page: Page) {
  await opportunity.title(page)
  await opportunity.branch(page)
  await opportunity.equipmentType(page)
  await opportunity.jobType(page)
  await page.locator('#opportunity-building').fill('Building 42')
  await pickFromList(page.locator('#account-master-search'), 'Acme', page.locator('#account-master-options'))
  await page.locator('#account-master-options button').first().click()
  await expect(page.locator('.customer-defaults-state')).not.toContainText(/Fetching linked|Chargement des données/)
  if (await page.locator('#customer-name').getAttribute('readonly') !== null)
    await page.getByRole('button', { name: /^(Change Contact|Changer de contact)$/ }).click()
  await pickFromList(page.locator('#customer-name'), 'Draft', page.locator('#customer-name-options'))
  await page.locator('#customer-name-options button').first().click()
}

// Repair request details after Lead Source, in page order. Only the two cost fields are optional.
type Detail = { key: string, kind: 'text' | 'choice' | 'number', value?: string, required: boolean }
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

function requestFields(page: Page) {
  const field = (key: string) => page.locator(`#request-${key}`)
  const text = async (key: string, value: string) => {
    await centerInView(field(key))
    await field(key).fill(value)
    await expect(field(key)).toHaveValue(value)
    await pause(page)
  }
  const choice = async (key: string) => {
    await centerInView(field(key))
    await field(key).selectOption({ index: 1 })
    await expect(field(key)).not.toHaveValue('')
    await pause(page)
  }
  const number = async (key: string, value: string) => {
    await centerInView(field(key))
    await field(key).fill(value)
    expect(await field(key).evaluate((el: HTMLInputElement) => el.validity.valid)).toBe(true)
    await pause(page)
  }
  // Native min/max rules block Next, so check the validity flag and that the step does not change.
  const rejectedNumber = async (key: string, value: string, flag: keyof ValidityState) => {
    await centerInView(field(key))
    await field(key).fill(value)
    await clickNextStayingOnStep1(page)
    expect(await field(key).evaluate((el: HTMLInputElement, name) => el.validity[name], flag)).toBe(true)
    await pause(page)
  }
  const fill = (detail: Detail) => detail.kind === 'choice' ? choice(detail.key) : detail.kind === 'text'
    ? text(detail.key, detail.value!) : number(detail.key, detail.value!)
  // The Supervisor source leaves name and email empty, so both must be typed.
  const leadSource = async () => {
    await centerInView(field('re_leadsource'))
    await field('re_leadsource').selectOption('126110001')
    await pause(page)
    await text('re_leadcontactname', 'Lead Contact')
    await text('re_leadsourceemail', 'lead@example.invalid')
  }
  return { field, text, number, rejectedNumber, fill, leadSource }
}

test.describe('Create estimate flow', () => {
  let request: ReturnType<typeof requestFields>

  test.beforeEach(async ({ page }) => {
    await mockApp(page)
    await page.goto('/')
    await expect(page.locator('.market-control select')).toBeEnabled()
    await page.locator('.main-nav .nav-item').nth(1).click()
    await expect(currentStep(page)).toHaveText('1')
    request = requestFields(page)
  })

  test.afterEach(async ({ page }, testInfo) => {
    if (testInfo.status !== 'passed') return
    // Both tests end on Equipment & packages; hold it briefly before the browser closes.
    await expect(currentStep(page)).toHaveText('2')
    await page.waitForTimeout(3000)
  })

  test('test 1: positive flow, valid data in every field reaches the equipment and packages step', async ({ page }) => {
    await fillOpportunity(page)
    await expect(page.locator('#customer-email')).toHaveValue('draft@example.invalid')

    await request.leadSource()
    for (const detail of details) await request.fill(detail)

    await clickNext(page)
    await expect(currentStep(page)).toHaveText('2')
    await pickFromList(page.locator('#equipment-search'), 'TEST', page.locator('#equipment-options'))
    await page.locator('#equipment-options button').first().click()
    await pickFromList(page.locator('#package-search'), 'PK', page.locator('#package-options'))
    await page.locator('#package-options button').first().click()
    await page.locator('#package-search').press('Escape')
    await expect(page.locator('.selected-card').first()).toBeVisible()
  })

  test('test 2: negative flow, missing or invalid values show errors until valid data is entered', async ({ page }) => {
    const expectError = async (id: string, message: string) => {
      const error = page.locator(`#${id}-error`)
      await centerInView(error)
      await expect(error).toHaveText(message)
      await pause(page)
    }
    const cleared = async (id: string) => {
      await expect(page.locator(`#${id}-error`)).toHaveCount(0)
      await pause(page)
    }

    for (const [id, fill] of [
      ['estimate-title', opportunity.title],
      ['branch-select', opportunity.branch],
      ['equipment-type', opportunity.equipmentType],
      ['job-type', opportunity.jobType],
    ] as const) {
      await clickNextStayingOnStep1(page)
      await expectError(id, 'Required field.')
      await expect(page.locator(`#${id}`)).toHaveAttribute('aria-invalid', 'true')
      await fill(page)
      await cleared(id)
    }

    // Proposal language defaults to the app language, so clear it to see its error.
    await centerInView(request.field('re_proposallanguage'))
    await request.field('re_proposallanguage').selectOption('')
    await clickNextStayingOnStep1(page)

    await expectError('request-re_leadsource', 'Select a lead source.')
    await request.field('re_leadsource').selectOption('126110001')
    await cleared('request-re_leadsource')
    await expectError('request-re_leadcontactname', 'Enter the lead source name.')
    await request.text('re_leadcontactname', 'Lead Contact')
    await cleared('request-re_leadcontactname')
    await expectError('request-re_leadsourceemail', 'Enter the lead source email.')
    await request.text('re_leadsourceemail', 'not-an-email')
    await expectError('request-re_leadsourceemail', 'Enter a valid email address.')
    await request.text('re_leadsourceemail', 'lead@example.invalid')
    await cleared('request-re_leadsourceemail')

    // Extra invalid values checked after the "Required field." message, before the valid one.
    const invalidFirst: Record<string, () => Promise<void>> = {
      re_supervisor: async () => {
        await request.field('re_supervisor').fill('   ')
        await clickNextStayingOnStep1(page)
        await expectError('request-re_supervisor', 'Enter a value containing at least one non-whitespace character.')
      },
      re_numberoftechs: async () => {
        await request.rejectedNumber('re_numberoftechs', '0', 'rangeUnderflow')
        await request.rejectedNumber('re_numberoftechs', '5', 'rangeOverflow')
      },
    }
    for (const detail of details.filter((item) => item.required)) {
      const id = `request-${detail.key}`
      await expectError(id, 'Required field.')
      await invalidFirst[detail.key]?.()
      await request.fill(detail)
      await cleared(id)
    }

    // Optional cost fields are only validated when filled.
    await request.rejectedNumber('re_subcontractorcost', '-5', 'rangeUnderflow')
    await request.number('re_subcontractorcost', '1500')
    await request.field('re_statedlaborrate').fill('-1')
    await expectError('request-re_statedlaborrate', 'Enter a valid hourly rate of zero or more, or leave this field blank.')
    await request.number('re_statedlaborrate', '125')
    await cleared('request-re_statedlaborrate')

    await clickNext(page)
  })
})
