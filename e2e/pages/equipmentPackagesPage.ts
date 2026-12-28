import { expect, type Locator } from '@playwright/test'
import { BasePage } from './basePage'

// Step 2: Equipment & packages.
export class EquipmentPackagesPage extends BasePage {
  // ==================== LOCATORS (relative XPath only) ====================

  readonly equipmentInput = this.byId('equipment-search')
  readonly equipmentOptions = this.byId('equipment-options')
  readonly packageInput = this.byId('package-search')
  readonly packageOptions = this.byId('package-options')
  readonly selectedEquipmentCards = this.xpath(
    `(//section[contains(@class,'selected-card')])[1]//article[contains(@class,'equipment-card')]`)
  readonly selectedPackageGroups = this.xpath(`//div[contains(@class,'selected-package-group')]`)
  readonly removePackageButtons = this.xpath(`//button[contains(@class,'selected-package-remove')]`)
  readonly removeEquipmentButtons = this.xpath(
    `(//section[contains(@class,'selected-card')])[1]//article[contains(@class,'equipment-card')]//button[contains(@class,'remove-button')]`)

  // The nth (1-based) option of an open list
  equipmentOption = (n: number) => this.xpath(`(//ul[@id='equipment-options']//button)[${n}]`)
  packageOption = (n: number) => this.xpath(`(//ul[@id='package-options']//button)[${n}]`)

  // Side-panel counter next to its label, for example "Selected packages" or "Selected equipment"
  counter = (label: string) => this.xpath(
    `(//div[contains(@class,'aside-stat')][span[normalize-space()='${label}']]/strong)[last()]`)
  readonly selectedPackagesCount = this.counter('Selected packages')
  readonly selectedEquipmentCount = this.counter('Selected equipment')

  // One selected package's block, found by its package number
  private packageGroup = (packageNumber: string) => `//div[contains(@class,'selected-package-group')]`
    + `[.//article[contains(@class,'selected-package-card')]//strong[normalize-space()='${packageNumber}']]`
  numberOfEquipment = (packageNumber: string) => this.xpath(this.packageGroup(packageNumber)
    + `//div[contains(@class,'selected-package-pricing')]//dt[normalize-space()='Number of equipment']/following-sibling::dd[1]`)
  // Equipment tick boxes inside "Customize equipment" of one package
  assignedEquipment = (packageNumber: string) => this.xpath(this.packageGroup(packageNumber)
    + `//details[contains(@class,'package-equipment-selection')]//input[@type='checkbox']`)

  // ==================== ACTIONS: selecting ====================

  // Selects the first `count` equipment units returned by the search; the list stays open between clicks.
  async selectEquipment(search: string, count = 1) {
    await this.pickFromList(this.equipmentInput, search, this.equipmentOptions)
    for (let n = 1; n <= count; n++) await this.equipmentOption(n).click()
    await this.equipmentInput.press('Escape')
    await expect(this.selectedEquipmentCards).toHaveCount(count)
    await this.pause()
  }

  async selectPackage(search: string, count = 1) {
    await this.pickFromList(this.packageInput, search, this.packageOptions)
    for (let n = 1; n <= count; n++) await this.packageOption(n).click()
    await this.packageInput.press('Escape')
    await expect(this.selectedPackageGroups).toHaveCount(count)
    await this.pause()
  }

  async selectEquipmentAndPackage(equipmentSearch: string, packageSearch: string, count = 1) {
    await this.selectEquipment(equipmentSearch, count)
    await this.selectPackage(packageSearch, count)
  }

  // ==================== ACTIONS: reset between tests ====================

  // Returns the already-open page to an empty step 2, so tests reuse the earlier steps' entered data.
  async resetToEmptyStep() {
    while (await this.activeStepNumber.innerText() !== '2') await this.clickBack()
    while (await this.removePackageButtons.count()) await this.removePackageButtons.first().click()
    while (await this.removeEquipmentButtons.count()) await this.removeEquipmentButtons.first().click()
    await this.equipmentInput.fill('')
    await this.packageInput.fill('')
    await expect(this.selectedEquipmentCards).toHaveCount(0)
    await expect(this.selectedPackageGroups).toHaveCount(0)
  }

  // ==================== ACTIONS: reading values ====================

  async readNumber(locator: Locator) {
    await this.centerInView(locator)
    return Number((await locator.innerText()).replace(/[^\d]/g, ''))
  }

  async clickNextStayingOnStep2() {
    await this.clickNext()
    await this.expectStep('2')
  }
}
