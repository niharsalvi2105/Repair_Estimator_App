import type { Page } from '@playwright/test'
import { mockApp } from './mockApp'
import { details, equipmentSearch, leadSource, opportunity, packageSearch } from './testData'
import { EquipmentPackagesPage } from '../pages/equipmentPackagesPage'
import { OpportunityDetailsPage } from '../pages/opportunityDetailsPage'

// Opens the app and reaches the given step by reusing the earlier steps' positive actions,
// so each step's tests start on their own step without clicking through the others by hand.
export async function goToStep(page: Page, step: 1 | 2 | 3) {
  await mockApp(page)
  await page.goto('/')
  const opportunityPage = new OpportunityDetailsPage(page)
  await opportunityPage.openNewRequest()
  if (step === 1) return

  await opportunityPage.completeStep(opportunity, leadSource, details)
  await opportunityPage.clickNext()
  await opportunityPage.expectStep('2')
  if (step === 2) return

  const equipmentPage = new EquipmentPackagesPage(page)
  await equipmentPage.selectEquipmentAndPackage(equipmentSearch, packageSearch)
  await equipmentPage.clickNext()
  await equipmentPage.expectStep('3')
}
