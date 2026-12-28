import { expect, type Locator } from '@playwright/test'
import { BasePage } from './basePage'

export type PackageCosts = { equipment: number, hours: number, rate: number, labor: number, material: number, total: number }

// Step 3: Costs (selected package costs, use tax & freight, additional details).
export class CostsPage extends BasePage {
  // ==================== LOCATORS (relative XPath only) ====================

  readonly timeCategorySelect = this.byId('request-re_timecategory')
  readonly additionalHoursInput = this.byId('request-re_additionallaborhours')
  readonly additionalMaterialInput = this.byId('request-re_additionalmaterial')
  readonly additionalMiscInput = this.byId('request-re_additionalmiscellaneous')
  readonly additionalScopeInput = this.byId('request-re_additionalscope')
  readonly taxInput = this.byId('request-re_usetax')
  readonly freightInput = this.byId('request-re_freight')

  readonly packageSubtotal = this.xpath(`//dl[contains(@class,'package-combined-total')]/dd`)
  readonly packageSubtotalError = this.xpath(
    `//section[contains(@class,'package-cost-summary')]//p[contains(@class,'error-box') and @role='alert']`)

  // One selected package's cost card, found by its package number
  private packageCard = (packageNumber: string) =>
    `//article[contains(@class,'package-overview-card')][.//h3[normalize-space()='${packageNumber}']]`
  private cardValue = (packageNumber: string, label: string) => this.xpath(
    `${this.packageCard(packageNumber)}//dt[normalize-space()='${label}']/following-sibling::dd[1]`)
  packageEquipmentCount = (n: string) => this.cardValue(n, 'Number of equipment')
  packageHours = (n: string) => this.cardValue(n, 'Labor hours required')
  packageRate = (n: string) => this.cardValue(n, 'Mechanic labor cost rate')
  packageLabor = (n: string) => this.cardValue(n, 'Package labor cost')
  packageMaterial = (n: string) => this.cardValue(n, 'Material (before tax and freight)')
  packageTotal = (n: string) => this.cardValue(n, 'Package estimated cost')
  packagePreviewStatus = (n: string) => this.xpath(
    `${this.packageCard(n)}//p[contains(@class,'package-cost-status')]`)

  // Shown on the next step, so tests can confirm the Costs inputs were carried forward.
  readonly additionalCostTotal = this.xpath(`//dt[normalize-space()='Total additional cost']/following-sibling::dd[1]`)
  readonly estimatedCostTotal = this.xpath(`//dt[normalize-space()='Total estimated cost']/following-sibling::dd[1]`)

  // ==================== ACTIONS: entering values ====================

  async fillValue(input: Locator, value: string) {
    await this.centerInView(input)
    await input.fill(value)
    await expect(input).toHaveValue(value)
    await this.pause()
  }

  async selectTimeCategory(value: string) {
    await this.pickNativeOption(this.timeCategorySelect, value)
    await this.pause()
  }

  async fillCosts(costs: {
    timeCategory: string, tax: string, freight: string,
    additionalHours: string, additionalMaterial: string, additionalMisc: string, scope: string,
  }) {
    await this.selectTimeCategory(costs.timeCategory)
    await this.fillValue(this.taxInput, costs.tax)
    await this.fillValue(this.freightInput, costs.freight)
    await this.fillValue(this.additionalHoursInput, costs.additionalHours)
    await this.fillValue(this.additionalMaterialInput, costs.additionalMaterial)
    await this.fillValue(this.additionalMiscInput, costs.additionalMisc)
    await this.fillValue(this.additionalScopeInput, costs.scope)
  }

  // Native min/max rules block Next, so check the validity flag and that the step does not change.
  async fillRejectedNumber(input: Locator, value: string, flag: keyof ValidityState) {
    await this.centerInView(input)
    await input.fill(value)
    await this.clickNextStayingOnStep3()
    expect(await input.evaluate((el: HTMLInputElement, name) => el.validity[name], flag)).toBe(true)
    await this.pause()
  }

  // ==================== ACTIONS: reading calculated values ====================

  // Amounts are formatted like 1,234.50 with an optional currency code after them.
  async expectAmount(locator: Locator, amount: number) {
    await this.centerInView(locator)
    const text = amount.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
    await expect(locator).toHaveText(new RegExp(`^${text.replace(/[.,]/g, '\\$&')}( [A-Z]{3})?$`))
  }

  async expectPackageCosts(packageNumber: string, costs: PackageCosts) {
    await expect(this.packageEquipmentCount(packageNumber)).toHaveText(String(costs.equipment))
    await this.expectAmount(this.packageHours(packageNumber), costs.hours)
    await this.expectAmount(this.packageRate(packageNumber), costs.rate)
    await this.expectAmount(this.packageLabor(packageNumber), costs.labor)
    await this.expectAmount(this.packageMaterial(packageNumber), costs.material)
    await this.expectAmount(this.packageTotal(packageNumber), costs.total)
    await this.expectAmount(this.packageSubtotal, costs.total)
    await this.pause()
  }

  // ==================== ACTIONS: navigation and reset ====================

  async clickNextStayingOnStep3() {
    await this.clickNext()
    await this.expectStep('3')
  }

  // Returns the already-open app to step 3 with default cost inputs, so tests reuse the earlier steps' data.
  async resetToStep3(defaultTimeCategory: string) {
    while (await this.activeStepNumber.innerText() !== '3') await this.clickBack()
    await this.timeCategorySelect.selectOption(defaultTimeCategory)
    for (const input of [this.taxInput, this.freightInput, this.additionalHoursInput,
      this.additionalMaterialInput, this.additionalMiscInput, this.additionalScopeInput]) await input.fill('')
  }
}
