import { test, expect, type Page } from '@playwright/test'
import { goToStep } from '../helpers/goToStep'
import { equipmentSearch, packageSearch } from '../helpers/testData'
import { EquipmentPackagesPage } from '../pages/equipmentPackagesPage'

// ==================== CONFIG ====================
// SLOW_MO=1500 pauses after every browser action so a headed run is easy to watch.
const slowMo = Number(process.env.SLOW_MO) || 0
// Serial: all tests share one open page, so step 1 is entered once and the tests run in order.
const timeout = slowMo ? 600000 : 180000
test.describe.configure({ mode: 'serial', timeout })

const REQUIRED = 'Required field.'

// ==================== TESTS ====================
test.describe('Equipment & packages step', () => {
  let page: Page
  let equipmentPage: EquipmentPackagesPage

  // Step 1 is entered once here; every test then starts from an empty step 2.
  test.beforeAll(async ({ browser }, testInfo) => {
    test.setTimeout(timeout) // the describe timeout does not cover beforeAll
    page = await browser.newPage({ baseURL: testInfo.project.use.baseURL, viewport: null })
    await goToStep(page, 2)
    equipmentPage = new EquipmentPackagesPage(page)
  })

  test.afterAll(async () => {
    await page.close()
  })

  test.beforeEach(async () => {
    await equipmentPage.resetToEmptyStep()
  })

  // Playwright requires a destructuring pattern as the first argument.
  // eslint-disable-next-line no-empty-pattern
  test.afterEach(async ({}, testInfo) => {
    if (testInfo.status !== 'passed') return
    // Hold the final screen briefly before the next test resets it.
    await page.waitForTimeout(3000)
  })

  test('test 1: positive flow, one equipment and one package move to the costs step', async () => {
    await equipmentPage.selectEquipmentAndPackage(equipmentSearch, packageSearch)
    await equipmentPage.clickNext()
    await equipmentPage.expectStep('3')
  })

  test('test 2: negative flow, equipment and package are required before Next', async () => {
    await equipmentPage.clickNextStayingOnStep2()
    await equipmentPage.expectError('equipment-search', REQUIRED)
    await equipmentPage.selectEquipment(equipmentSearch)
    await equipmentPage.expectErrorCleared('equipment-search')

    await equipmentPage.clickNextStayingOnStep2()
    await equipmentPage.expectError('package-search', REQUIRED)
    await equipmentPage.selectPackage(packageSearch)
    await equipmentPage.expectErrorCleared('package-search')

    await equipmentPage.clickNext()
    await equipmentPage.expectStep('3')
  })

  test('test 3: every package applies to every equipment, so 2 equipment and 2 packages show Number of equipment 2 on each package', async () => {
    await equipmentPage.selectEquipmentAndPackage(equipmentSearch, packageSearch, 2)

    const equipmentCount = await equipmentPage.readNumber(equipmentPage.selectedEquipmentCount)
    expect(equipmentCount).toBe(2)
    for (const packageNumber of ['PKG001', 'PKG002']) {
      expect(await equipmentPage.readNumber(equipmentPage.numberOfEquipment(packageNumber))).toBe(equipmentCount)
      const boxes = await equipmentPage.assignedEquipment(packageNumber).all()
      expect(boxes).toHaveLength(equipmentCount)
      for (const box of boxes) await expect(box).toBeChecked()
    }
  })

  test('test 4: multiple equipment and packages are counted by the Selected equipment and Selected packages labels', async () => {
    await equipmentPage.selectEquipment(equipmentSearch, 3)
    expect(await equipmentPage.readNumber(equipmentPage.selectedEquipmentCount)).toBe(3)

    await equipmentPage.selectPackage(packageSearch, 3)
    expect(await equipmentPage.readNumber(equipmentPage.selectedPackagesCount)).toBe(3)
    expect(await equipmentPage.readNumber(equipmentPage.selectedEquipmentCount)).toBe(3)
    for (const packageNumber of ['PKG001', 'PKG002', 'PKG003']) {
      expect(await equipmentPage.readNumber(equipmentPage.numberOfEquipment(packageNumber))).toBe(3)
    }
  })
})
