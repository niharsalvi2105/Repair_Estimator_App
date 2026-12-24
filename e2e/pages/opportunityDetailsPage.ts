import { expect } from '@playwright/test'
import { BasePage } from './basePage'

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

// Step 1: Opportunity details, including the Repair request details section.
export class OpportunityDetailsPage extends BasePage {
  // ==================== LOCATORS (relative XPath only) ====================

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

  // A Repair request details field by its key, for example re_supervisor
  requestField = (key: string) => this.byId(`request-${key}`)
  // The label of a Repair request details field; it changes with the chosen Lead Source
  requestLabel = (key: string) => this.xpath(`//label[@for='request-${key}']`)

  // ==================== ACTIONS: Opportunity fields ====================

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

  // Name and email stay hidden until a Lead Source is chosen.
  async expectLeadSourceFieldsHidden() {
    await this.centerInView(this.requestField('re_leadsource'))
    await expect(this.requestField('re_leadcontactname')).toHaveCount(0)
    await expect(this.requestField('re_leadsourceemail')).toHaveCount(0)
    await this.pause()
  }

  // Choosing a source shows its own name and email labels; Sales Lead Rep also locks and pre-fills them.
  async expectLeadSourceFields(source: { value: string, nameLabel: string, emailLabel: string, locked: boolean }) {
    await this.selectLeadSource(source.value)
    await expect(this.requestLabel('re_leadcontactname')).toContainText(source.nameLabel)
    await expect(this.requestLabel('re_leadsourceemail')).toContainText(source.emailLabel)
    await expect(this.requestField('re_leadcontactname')).toBeVisible()
    await expect(this.requestField('re_leadsourceemail')).toBeVisible()
    if (source.locked) {
      await expect(this.requestField('re_leadcontactname')).toHaveAttribute('readonly', '')
      await expect(this.requestField('re_leadsourceemail')).toHaveAttribute('readonly', '')
      await expect(this.requestField('re_leadcontactname')).not.toHaveValue('')
      await expect(this.requestField('re_leadsourceemail')).not.toHaveValue('')
    } else {
      await expect(this.requestField('re_leadcontactname')).not.toHaveAttribute('readonly', '')
      await expect(this.requestField('re_leadsourceemail')).not.toHaveAttribute('readonly', '')
      await expect(this.requestField('re_leadcontactname')).toHaveValue('')
      await expect(this.requestField('re_leadsourceemail')).toHaveValue('')
    }
    await this.pause()
  }

  // A source other than Sales Lead Rep leaves name and email empty, so both must be typed.
  async fillLeadSource(source: { value: string, name: string, email: string }) {
    await this.selectLeadSource(source.value)
    await this.fillText('re_leadcontactname', source.name)
    await this.fillText('re_leadsourceemail', source.email)
  }

  // Fills everything on the step with valid data, ready for Next.
  async completeStep(data: OpportunityData, leadSource: { value: string, name: string, email: string }, details: Detail[]) {
    await this.fillOpportunity(data)
    await this.fillLeadSource(leadSource)
    for (const detail of details) await this.fillDetail(detail)
  }

  // ==================== ACTIONS: navigation ====================

  async clickNextStayingOnStep1() {
    await this.clickNext()
    await this.expectStep('1')
  }
}
