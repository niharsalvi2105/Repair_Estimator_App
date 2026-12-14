import { test, expect } from '@playwright/test'
import { mockApp } from './helpers/mockApp.mjs'

// SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
const slowMo = Number(process.env.SLOW_MO) || 0
test.use({ launchOptions: { slowMo } })
// Each action waits slowMo ms, so allow far more time than the 60s default when slowed.
test.describe.configure({ timeout: slowMo ? 600000 : 180000 })

const nextButton = (page) => page.locator('.footer-actions .button')
const currentStep = (page) => page.locator('.stepper [aria-current="step"] .step-number')
const pause = (page) => page.waitForTimeout(1500)

// Centers an element so its dropdown list opens fully inside the viewport.
const centerInView = (locator) => locator.evaluate((el) => el.scrollIntoView({ block: 'center' }), undefined, { timeout: 10000 })

async function pickFromList(page, input, text, options) {
  await centerInView(input)
  await input.fill(text)
  await expect(options).toBeVisible()
  await centerInView(options)
}

async function pickNativeOption(select, value) {
  await centerInView(select)
  await select.selectOption(value)
}

async function pickBranch(page) {
  const branch = page.locator('#branch-select')
  await pickFromList(page, branch, '020', page.locator('#branch-options'))
  await branch.press('ArrowDown')
  await branch.press('Enter')
}

async function fillOpportunity(page) {
  await page.locator('#estimate-title').fill('Motor repair draft')
  await pickBranch(page)
  await pickNativeOption(page.locator('#equipment-type'), 'test-type')
  await pickNativeOption(page.locator('#job-type'), 'test-job')
  await page.locator('#opportunity-building').fill('Building 42')
  await pickFromList(page, page.locator('#account-master-search'), 'Acme', page.locator('#account-master-options'))
  await page.locator('#account-master-options button').first().click()
  await expect(page.locator('.customer-defaults-state')).not.toContainText(/Fetching linked|Chargement des données/)
  if (await page.locator('#customer-name').getAttribute('readonly') !== null)
    await page.getByRole('button', { name: /^(Change Contact|Changer de contact)$/ }).click()
  await pickFromList(page, page.locator('#customer-name'), 'Draft', page.locator('#customer-name-options'))
  await page.locator('#customer-name-options button').first().click()
}

// Helpers for the "Repair request details" fields on the Opportunity step.
function requestDetails(page) {
  const field = (key) => page.locator(`#request-${key}`)
  const choice = async (key) => {
    await centerInView(field(key))
    await field(key).selectOption({ index: 1 })
    await expect(field(key)).not.toHaveValue('')
    await pause(page)
  }
  const text = async (key, value) => {
    await centerInView(field(key))
    await field(key).fill(value)
    await expect(field(key)).toHaveValue(value)
    await pause(page)
  }
  const number = async (key, value) => {
    await centerInView(field(key))
    await field(key).fill(value)
    expect(await field(key).evaluate((el) => el.validity.valid)).toBe(true)
    await pause(page)
  }
  // Native min/max rules block Next, so check the validity flag and that the step does not change.
  const rejectedNumber = async (key, value, flag) => {
    await centerInView(field(key))
    await field(key).fill(value)
    await centerInView(nextButton(page))
    await nextButton(page).click()
    await expect(currentStep(page)).toHaveText('1')
    expect(await field(key).evaluate((el, name) => el.validity[name], flag)).toBe(true)
    await pause(page)
  }
  return { field, choice, text, number, rejectedNumber }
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
  await pickFromList(page, page.locator('#equipment-search'), 'TEST', page.locator('#equipment-options'))
  await page.locator('#equipment-options button').first().click()
  await pickFromList(page, page.locator('#package-search'), 'PK', page.locator('#package-options'))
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

  // Proposal language defaults to the app language and is enforced on Save, not Next.
  const details = requestDetails(page)
  const language = details.field('re_proposallanguage')
  await expect(language).not.toHaveValue('')
  await centerInView(language)
  await language.selectOption('')
  await centerInView(page.locator('.draft-save-action'))
  await page.locator('.draft-save-action').click()
  const languageError = page.locator('#request-re_proposallanguage-error')
  await centerInView(languageError)
  await expect(languageError).toHaveText('Required field.')
  await expect(language).toHaveAttribute('aria-invalid', 'true')
  await pause(page)
  await details.choice('re_proposallanguage')
  await expect(languageError).toHaveCount(0)

  // Number of technicians allows 1-3.
  await details.rejectedNumber('re_numberoftechs', '0', 'rangeUnderflow')
  await details.rejectedNumber('re_numberoftechs', '5', 'rangeOverflow')
  await details.number('re_numberoftechs', '2')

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
