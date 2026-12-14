import { expect, type Locator, type Page } from '@playwright/test'

export type OpportunityData = {
  title: string
  branchSearch: string
  equipmentTypeId: string
  jobTypeId: string
  building: string
  accountSearch: string
  contactSearch: string
}

export type Detail = { key: string, kind: 'text' | 'choice' | 'number', value?: string, required: boolean }

// The only wait between actions; 1.5s keeps headed runs easy to follow.
const PAUSE_MS = 1500

export class CreateEstimatePage {
  constructor(readonly page: Page) {}

  // ==================== LOCATORS (relative XPath only) ====================

  private xpath = (expression: string): Locator => this.page.locator(`xpath=${expression}`)
  private byId = (id: string): Locator => this.xpath(`//*[@id='${id}']`)

  // Shell and navigation
  readonly marketSelect = this.xpath(`//label[contains(@class,'market-control')]//select`)
  readonly newRequestMenu = this.xpath(`(//nav[@aria-label='Main navigation']//button[contains(@class,'nav-item')])[2]`)
  readonly activeStepNumber = this.xpath(
    `//div[contains(@class,'stepper')]//div[@aria-current='step']//span[contains(@class,'step-number')]`)
  readonly nextButton = this.xpath(
    `//*[contains(@class,'footer-actions')]//button[contains(@class,'footer-next-action')]`)

  // Opportunity step
  readonly titleInput = this.byId('estimate-title')
  readonly branchInput = this.byId('branch-select')
  readonly branchOptions = this.byId('branch-options')
  readonly equipmentTypeSelect = this.byId('equipment-type')
  readonly jobTypeSelect = this.byId('job-type')
  readonly buildingInput = this.byId('opportunity-building')
  readonly accountInput = this.byId('account-master-search')
  readonly accountOptions = this.byId('account-master-options')
  readonly firstAccountOption = this.xpath(`(//ul[@id='account-master-options']//button)[1]`)
  readonly customerDefaultsState = this.xpath(`//div[contains(@class,'customer-defaults-state')]`)
  readonly contactInput = this.byId('customer-name')
  readonly contactOptions = this.byId('customer-name-options')
  readonly firstContactOption = this.xpath(`(//ul[@id='customer-name-options']//button)[1]`)
  readonly changeContactButton = this.xpath(
    `//button[normalize-space()='Change Contact' or normalize-space()='Changer de contact']`)
  readonly emailInput = this.byId('customer-email')

  // Equipment and packages step
  readonly equipmentInput = this.byId('equipment-search')
  readonly equipmentOptions = this.byId('equipment-options')
  readonly firstEquipmentOption = this.xpath(`(//ul[@id='equipment-options']//button)[1]`)
  readonly packageInput = this.byId('package-search')
  readonly packageOptions = this.byId('package-options')
  readonly firstPackageOption = this.xpath(`(//ul[@id='package-options']//button)[1]`)
  readonly firstSelectedCard = this.xpath(`(//section[contains(@class,'selected-card')])[1]`)

  // Parameterised: any field by id, its error message, and a Repair request details field
  field = (id: string): Locator => this.byId(id)
  error = (id: string): Locator => this.byId(`${id}-error`)
  requestField = (key: string): Locator => this.byId(`request-${key}`)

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

  async clickNextStayingOnStep1() {
    await this.clickNext()
    await this.expectStep('1')
  }

  expectStep = (step: '1' | '2') => expect(this.activeStepNumber).toHaveText(step)

  // ==================== ACTIONS: Opportunity step ====================

  fillTitle = (title: string) => this.titleInput.fill(title)

  async selectBranch(search: string) {
    await this.pickFromList(this.branchInput, search, this.branchOptions)
    await this.branchInput.press('ArrowDown')
    await this.branchInput.press('Enter')
  }

  selectEquipmentType = (id: string) => this.pickNativeOption(this.equipmentTypeSelect, id)
  selectJobType = (id: string) => this.pickNativeOption(this.jobTypeSelect, id)

  async fillOpportunity(data: OpportunityData) {
    await this.fillTitle(data.title)
    await this.selectBranch(data.branchSearch)
    await this.selectEquipmentType(data.equipmentTypeId)
    await this.selectJobType(data.jobTypeId)
    await this.buildingInput.fill(data.building)
    await this.pickFromList(this.accountInput, data.accountSearch, this.accountOptions)
    await this.firstAccountOption.click()
    await expect(this.customerDefaultsState).not.toContainText(/Fetching linked|Chargement des données/)
    if (await this.contactInput.getAttribute('readonly') !== null) await this.changeContactButton.click()
    await this.pickFromList(this.contactInput, data.contactSearch, this.contactOptions)
    await this.firstContactOption.click()
  }

  // ==================== ACTIONS: Repair request details ====================

  async fillText(key: string, value: string) {
    await this.centerInView(this.requestField(key))
    await this.requestField(key).fill(value)
    await expect(this.requestField(key)).toHaveValue(value)
    await this.pause()
  }

  async chooseFirstOption(key: string) {
    await this.centerInView(this.requestField(key))
    await this.requestField(key).selectOption({ index: 1 })
    await expect(this.requestField(key)).not.toHaveValue('')
    await this.pause()
  }

  async fillNumber(key: string, value: string) {
    await this.centerInView(this.requestField(key))
    await this.requestField(key).fill(value)
    expect(await this.requestField(key).evaluate((el: HTMLInputElement) => el.validity.valid)).toBe(true)
    await this.pause()
  }

  // Native min/max rules block Next, so check the validity flag and that the step does not change.
  async fillRejectedNumber(key: string, value: string, flag: keyof ValidityState) {
    await this.centerInView(this.requestField(key))
    await this.requestField(key).fill(value)
    await this.clickNextStayingOnStep1()
    expect(await this.requestField(key).evaluate((el: HTMLInputElement, name) => el.validity[name], flag)).toBe(true)
    await this.pause()
  }

  fillDetail = (detail: Detail) => detail.kind === 'choice' ? this.chooseFirstOption(detail.key)
    : detail.kind === 'text' ? this.fillText(detail.key, detail.value!) : this.fillNumber(detail.key, detail.value!)

  async selectLeadSource(value: string) {
    await this.centerInView(this.requestField('re_leadsource'))
    await this.requestField('re_leadsource').selectOption(value)
    await this.pause()
  }

  // A source other than Sales Lead Rep leaves name and email empty, so both must be typed.
  async fillLeadSource(source: { value: string, name: string, email: string }) {
    await this.selectLeadSource(source.value)
    await this.fillText('re_leadcontactname', source.name)
    await this.fillText('re_leadsourceemail', source.email)
  }

  // ==================== ACTIONS: Equipment and packages step ====================

  async selectEquipmentAndPackage(equipmentSearch: string, packageSearch: string) {
    await this.pickFromList(this.equipmentInput, equipmentSearch, this.equipmentOptions)
    await this.firstEquipmentOption.click()
    await this.pickFromList(this.packageInput, packageSearch, this.packageOptions)
    await this.firstPackageOption.click()
    await this.packageInput.press('Escape')
    await expect(this.firstSelectedCard).toBeVisible()
  }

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
