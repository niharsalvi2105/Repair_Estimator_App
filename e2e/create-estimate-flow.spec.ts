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

async function pickBranch(page: Page) {
  const branch = page.locator('#branch-select')
  await pickFromList(branch, '020', page.locator('#branch-options'))
  await branch.press('ArrowDown')
  await branch.press('Enter')
}

async function fillOpportunity(page: Page) {
  await page.locator('#estimate-title').fill('Motor repair draft')
  await pickBranch(page)
  await pickNativeOption(page.locator('#equipment-type'), 'test-type')
  await pickNativeOption(page.locator('#job-type'), 'test-job')
  await page.locator('#opportunity-building').fill('Building 42')
  await pickFromList(page.locator('#account-master-search'), 'Acme', page.locator('#account-master-options'))
  await page.locator('#account-master-options button').first().click()
  await expect(page.locator('.customer-defaults-state')).not.toContainText(/Fetching linked|Chargement des données/)
  if (await page.locator('#customer-name').getAttribute('readonly') !== null)
    await page.getByRole('button', { name: /^(Change Contact|Changer de contact)$/ }).click()
  await pickFromList(page.locator('#customer-name'), 'Draft', page.locator('#customer-name-options'))
  await page.locator('#customer-name-options button').first().click()
}

// Helpers for the "Repair request details" fields on the Opportunity step.
function requestDetails(page: Page) {
  const field = (key: string) => page.locator(`#request-${key}`)
  const choice = async (key: string) => {
    await centerInView(field(key))
    await field(key).selectOption({ index: 1 })
    await expect(field(key)).not.toHaveValue('')
    await pause(page)
  }
  const text = async (key: string, value: string) => {
    await centerInView(field(key))
    await field(key).fill(value)
    await expect(field(key)).toHaveValue(value)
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
    await centerInView(nextButton(page))
    await nextButton(page).click()
    await expect(currentStep(page)).toHaveText('1')
    expect(await field(key).evaluate((el: HTMLInputElement, name) => el.validity[name], flag)).toBe(true)
    await pause(page)
  }
  // Supervisor source leaves name and email empty, so both must be typed.
  const leadSource = async () => {
    await centerInView(field('re_leadsource'))
    await field('re_leadsource').selectOption('126110001')
    await pause(page)
    await text('re_leadcontactname', 'Lead Contact')
    await text('re_leadsourceemail', 'lead@example.invalid')
  }
  return { field, choice, text, number, rejectedNumber, leadSource }
}

test('positive flow: valid data in every field reaches the equipment and packages step', async ({ page }) => {
  await mockApp(page)
  await page.goto('/')
  await expect(page.locator('.market-control select')).toBeEnabled()

  await page.locator('.main-nav .nav-item').nth(1).click()
  await expect(currentStep(page)).toHaveText('1')
  await fillOpportunity(page)
  await expect(page.locator('#customer-email')).toHaveValue('draft@example.invalid')

  const details = requestDetails(page)
  await details.leadSource()
  await details.text('re_supervisor', 'Test Supervisor')
  await details.choice('re_workcenterrequest')
  await details.number('re_numberoftechs', '2')
  await details.choice('re_hasbeenapproved')
  await details.choice('re_nationalaccount')
  await details.choice('re_emergency')
  await details.number('re_subcontractorcost', '1500')
  await details.choice('re_customerbudgeted')
  await details.choice('re_papertype')
  await details.choice('re_consultantinvolved')
  await details.choice('re_competingbids')
  await details.number('re_statedlaborrate', '125')
  await details.choice('re_proposallanguage')

  await centerInView(nextButton(page))
  await nextButton(page).click()
  await expect(currentStep(page)).toHaveText('2')
  await pickFromList(page.locator('#equipment-search'), 'TEST', page.locator('#equipment-options'))
  await page.locator('#equipment-options button').first().click()
  await pickFromList(page.locator('#package-search'), 'PK', page.locator('#package-options'))
  await page.locator('#package-options button').first().click()
  await page.locator('#package-search').press('Escape')
  await expect(page.locator('.selected-card').first()).toBeVisible()

  await page.waitForTimeout(3000)
})

test('negative flow: missing or invalid values show errors until valid data is entered', async ({ page }) => {
  await mockApp(page)
  await page.goto('/')
  await expect(page.locator('.market-control select')).toBeEnabled()
  await page.locator('.main-nav .nav-item').nth(1).click()
  await expect(currentStep(page)).toHaveText('1')

  // Opportunity fields that block Next while empty.
  const mandatory = [
    { id: 'estimate-title', fill: () => page.locator('#estimate-title').fill('Motor repair draft') },
    { id: 'branch-select', fill: () => pickBranch(page) },
    { id: 'equipment-type', fill: () => pickNativeOption(page.locator('#equipment-type'), 'test-type') },
    { id: 'job-type', fill: () => pickNativeOption(page.locator('#job-type'), 'test-job') },
  ]
  for (const field of mandatory) {
    await centerInView(nextButton(page))
    await nextButton(page).click()
    await expect(currentStep(page)).toHaveText('1')
    const error = page.locator(`#${field.id}-error`)
    await centerInView(error)
    await expect(error).toHaveText('Required field.')
    await expect(page.locator(`#${field.id}`)).toHaveAttribute('aria-invalid', 'true')
    await pause(page)

    await field.fill()
    await expect(error).toHaveCount(0)
    await pause(page)
  }

  // Every required request detail blocks Next. Proposal language defaults to the app language, so clear it.
  const details = requestDetails(page)
  await centerInView(details.field('re_proposallanguage'))
  await details.field('re_proposallanguage').selectOption('')
  await centerInView(nextButton(page))
  await nextButton(page).click()
  await expect(currentStep(page)).toHaveText('1')

  const expectError = async (key: string, message: string) => {
    const error = page.locator(`#request-${key}-error`)
    await centerInView(error)
    await expect(error).toHaveText(message)
    await expect(details.field(key)).toHaveAttribute('aria-invalid', 'true')
    await pause(page)
  }
  const cleared = async (key: string) => {
    await expect(page.locator(`#request-${key}-error`)).toHaveCount(0)
    await pause(page)
  }

  await expectError('re_leadsource', 'Select a lead source.')
  await centerInView(details.field('re_leadsource'))
  await details.field('re_leadsource').selectOption('126110001')
  await cleared('re_leadsource')
  await expectError('re_leadcontactname', 'Enter the lead source name.')
  await details.text('re_leadcontactname', 'Lead Contact')
  await cleared('re_leadcontactname')
  await expectError('re_leadsourceemail', 'Enter the lead source email.')
  await details.text('re_leadsourceemail', 'not-an-email')
  await expectError('re_leadsourceemail', 'Enter a valid email address.')
  await details.text('re_leadsourceemail', 'lead@example.invalid')
  await cleared('re_leadsourceemail')

  await expectError('re_supervisor', 'Required field.')
  await details.field('re_supervisor').fill('   ')
  await centerInView(nextButton(page))
  await nextButton(page).click()
  await expectError('re_supervisor', 'Enter a value containing at least one non-whitespace character.')
  await details.text('re_supervisor', 'Test Supervisor')
  await cleared('re_supervisor')

  await expectError('re_workcenterrequest', 'Required field.')
  await details.choice('re_workcenterrequest')
  await cleared('re_workcenterrequest')

  // Number of technicians must be a whole number from 1 to 3.
  await expectError('re_numberoftechs', 'Required field.')
  await details.rejectedNumber('re_numberoftechs', '0', 'rangeUnderflow')
  await details.rejectedNumber('re_numberoftechs', '5', 'rangeOverflow')
  await details.number('re_numberoftechs', '2')
  await cleared('re_numberoftechs')

  for (const key of ['re_hasbeenapproved', 're_nationalaccount', 're_emergency', 're_customerbudgeted',
    're_papertype', 're_consultantinvolved', 're_competingbids', 're_proposallanguage']) {
    await expectError(key, 'Required field.')
    await details.choice(key)
    await cleared(key)
  }

  // Subcontractor cost and Stated rate cost are optional but validated when filled.
  await details.rejectedNumber('re_subcontractorcost', '-5', 'rangeUnderflow')
  await details.number('re_subcontractorcost', '1500')

  const rate = details.field('re_statedlaborrate')
  const rateError = page.locator('#request-re_statedlaborrate-error')
  await centerInView(rate)
  await rate.fill('-1')
  await expect(rateError).toHaveText('Enter a valid hourly rate of zero or more, or leave this field blank.')
  await pause(page)
  await details.number('re_statedlaborrate', '125')
  await expect(rateError).toHaveCount(0)

  await centerInView(nextButton(page))
  await nextButton(page).click()
  await expect(currentStep(page)).toHaveText('2')
})
