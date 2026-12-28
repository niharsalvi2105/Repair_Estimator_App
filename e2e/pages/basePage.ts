import { expect, type Locator, type Page } from '@playwright/test'

// The only wait between actions; 1.5s keeps headed runs easy to follow.
const PAUSE_MS = 1500

// Shared by every step page: app shell locators and generic helpers.
export class BasePage {
  constructor(readonly page: Page) {}

  // ==================== LOCATORS (relative XPath only) ====================

  protected xpath = (expression: string): Locator => this.page.locator(`xpath=${expression}`)
  protected byId = (id: string): Locator => this.xpath(`//*[@id='${id}']`)

  readonly marketSelect = this.xpath(`//label[contains(@class,'market-control')]//select`)
  readonly newRequestMenu = this.xpath(`(//nav[@aria-label='Main navigation']//button[contains(@class,'nav-item')])[2]`)
  readonly activeStepNumber = this.xpath(
    `//div[contains(@class,'stepper')]//div[@aria-current='step']//span[contains(@class,'step-number')]`)
  readonly nextButton = this.xpath(
    `//*[contains(@class,'footer-actions')]//button[contains(@class,'footer-next-action')]`)
  readonly backButton = this.xpath(`//div[contains(@class,'form-footer')]/button[contains(@class,'tertiary')]`)

  // Parameterised: any field by id and its error message
  field = (id: string): Locator => this.byId(id)
  error = (id: string): Locator => this.byId(`${id}-error`)

  // ==================== ACTIONS: generic helpers ====================

  pause = () => this.page.waitForTimeout(PAUSE_MS)

  // Centers an element so its dropdown list opens fully inside the viewport.
  centerInView = (locator: Locator) =>
    locator.evaluate((el) => el.scrollIntoView({ block: 'center' }), undefined, { timeout: 10000 })

  async pickFromList(input: Locator, text: string, options: Locator) {
    await this.centerInView(input)
    await input.fill(text)
    await expect(options).toBeVisible()
    await this.centerInView(options)
  }

  async pickNativeOption(select: Locator, value: string) {
    await this.centerInView(select)
    await select.selectOption(value)
  }

  // ==================== ACTIONS: navigation ====================

  async openNewRequest() {
    await expect(this.marketSelect).toBeEnabled()
    await this.newRequestMenu.click()
    await this.expectStep('1')
  }

  async clickNext() {
    await this.centerInView(this.nextButton)
    await this.nextButton.click()
  }

  async clickBack() {
    await this.centerInView(this.backButton)
    await this.backButton.click()
  }

  expectStep = (step: '1' | '2' | '3' | '4' | '5') => expect(this.activeStepNumber).toHaveText(step)

  // ==================== ACTIONS: validation messages ====================

  async expectError(id: string, message: string) {
    await this.centerInView(this.error(id))
    await expect(this.error(id)).toHaveText(message)
    await this.pause()
  }

  expectInvalid = (id: string) => expect(this.field(id)).toHaveAttribute('aria-invalid', 'true')

  async expectErrorCleared(id: string) {
    await expect(this.error(id)).toHaveCount(0)
    await this.pause()
  }
}
