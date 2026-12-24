import { test, expect, type Page } from '@playwright/test'
import { goToStep } from '../helpers/goToStep'
import { costs, timeCategory } from '../helpers/testData'
import { CostsPage } from '../pages/costsPage'

// ==================== CONFIG ====================
// SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
const slowMo = Number(process.env.SLOW_MO) || 0
// Serial: all tests share one open page, so steps 1 and 2 are entered once and the tests run in order.
const timeout = slowMo ? 600000 : 180000
test.describe.configure({ mode: 'serial', timeout })

// ==================== EXPECTED VALUES ====================
// goToStep(page, 3) selects one equipment and package PKG001 (2 labor hours, 50 material per equipment).
// Straight Time mechanic rate is 100/h, Double Time 175/h.
const PACKAGE = 'PKG001'
const defaultCosts = { equipment: 1, hours: 2, rate: 100, labor: 200, material: 50, total: 250 }
// Double Time, tax 10% and freight 5%: labor 2 x 175 = 350, material 50 x 1.15 = 57.5.
const enteredCosts = { equipment: 1, hours: 2, rate: 175, labor: 350, material: 50, total: 407.5 }
// Additional costs on the next step: 3 h x 175 = 525, plus (20 + 10) x 1.15 = 34.5.
const additionalTotal = 559.5
const estimatedTotal = enteredCosts.total + additionalTotal

// ==================== TESTS ====================
test.describe('Costs step', () => {
  let page: Page
  let costsPage: CostsPage

  // Steps 1 and 2 are entered once here; every test then starts from step 3 with default cost inputs.
  test.beforeAll(async ({ browser }, testInfo) => {
    test.setTimeout(timeout) // the describe timeout does not cover beforeAll
    page = await browser.newPage({ baseURL: testInfo.project.use.baseURL, viewport: null })
    await goToStep(page, 3)
    costsPage = new CostsPage(page)
  })

  test.afterAll(async () => {
    await page.close()
  })

  test.beforeEach(async () => {
    await costsPage.resetToStep3(timeCategory.straight)
  })

  // Playwright requires a destructuring pattern as the first argument.
  // eslint-disable-next-line no-empty-pattern
  test.afterEach(async ({}, testInfo) => {
    if (testInfo.status !== 'passed') return
    // Hold the final screen briefly before the next test resets it.
    await page.waitForTimeout(3000)
  })

  test('test 1: positive flow, valid costs update the package cost and move to the pricing step', async () => {
    await costsPage.expectPackageCosts(PACKAGE, defaultCosts)

    await costsPage.fillCosts(costs)
    await costsPage.expectPackageCosts(PACKAGE, enteredCosts)

    await costsPage.clickNext()
    await costsPage.expectStep('4')
    await costsPage.expectAmount(costsPage.additionalCostTotal, additionalTotal)
    await costsPage.expectAmount(costsPage.estimatedCostTotal, estimatedTotal)
  })

  test('test 2: negative flow, invalid costs block Next and show the preview as unavailable', async () => {
    // Tax and freight must be 0 to 100: the browser blocks Next and the package cost cannot be calculated.
    for (const [label, input] of [['Use tax', costsPage.taxInput], ['Freight', costsPage.freightInput]] as const) {
      await costsPage.fillRejectedNumber(input, '-1', 'rangeUnderflow')
      await expect(costsPage.packageTotal(PACKAGE), `${label} -1`).toHaveText(/Enter valid tax and freight/)
      await expect(costsPage.packageSubtotal).toHaveText('—')
      await expect(costsPage.packageSubtotalError).toBeVisible()

      await costsPage.fillRejectedNumber(input, '101', 'rangeOverflow')
      await expect(costsPage.packageTotal(PACKAGE), `${label} 101`).toHaveText(/Enter valid tax and freight/)

      await costsPage.fillValue(input, '')
      await costsPage.expectPackageCosts(PACKAGE, defaultCosts)
    }

    // Additional costs cannot be negative.
    for (const input of [costsPage.additionalHoursInput, costsPage.additionalMaterialInput, costsPage.additionalMiscInput]) {
      await costsPage.fillRejectedNumber(input, '-1', 'rangeUnderflow')
      await costsPage.fillValue(input, '')
    }

    // Without a time category there is no labor rate, so the package cost is unavailable.
    await costsPage.selectTimeCategory('')
    await expect(costsPage.packagePreviewStatus(PACKAGE)).toContainText('Preview unavailable')
    await costsPage.selectTimeCategory(timeCategory.straight)
    await costsPage.expectPackageCosts(PACKAGE, defaultCosts)

    // Valid data in every field lets Next through.
    await costsPage.fillCosts(costs)
    await costsPage.clickNext()
    await costsPage.expectStep('4')
  })
})
