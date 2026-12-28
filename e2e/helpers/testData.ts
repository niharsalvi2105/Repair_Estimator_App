import type { Detail, OpportunityData } from '../pages/opportunityDetailsPage'

// Valid data shared by every step spec and the full end-to-end spec.
export const opportunity: OpportunityData = {
  title: 'Motor repair draft',
  branchSearch: '020',
  equipmentTypeId: 'test-type',
  jobTypeId: 'test-job',
  building: 'Building 42',
  accountSearch: 'Acme',
  contactSearch: 'Draft',
}

export const leadSource = { value: '126110001', name: 'Lead Contact', email: 'lead@example.com' }

// Each Lead Source choice relabels the name and email fields. Sales Lead Rep fills them from the
// signed-in user and locks them; the other sources leave them empty and editable.
export const leadSourceCases = [
  { choice: 'Sales Lead Rep', value: '126110000', nameLabel: 'Repair Requestor Name', emailLabel: 'Repair Requestor Email', locked: true },
  { choice: 'Technician', value: '126110002', nameLabel: 'Technician Name', emailLabel: 'Technician Email', locked: false },
  { choice: 'Supervisor', value: '126110001', nameLabel: 'Supervisor Name', emailLabel: 'Supervisor Email', locked: false },
]

// Repair request details after Lead Source, in page order. Only the two cost fields are optional.
export const details: Detail[] = [
  { key: 're_supervisor', kind: 'text', value: 'Test Supervisor', required: true },
  { key: 're_workcenterrequest', kind: 'choice', required: true },
  { key: 're_numberoftechs', kind: 'number', value: '2', required: true },
  { key: 're_hasbeenapproved', kind: 'choice', required: true },
  { key: 're_nationalaccount', kind: 'choice', required: true },
  { key: 're_emergency', kind: 'choice', required: true },
  { key: 're_subcontractorcost', kind: 'number', value: '1500', required: false },
  { key: 're_customerbudgeted', kind: 'choice', required: true },
  { key: 're_papertype', kind: 'choice', required: true },
  { key: 're_consultantinvolved', kind: 'choice', required: true },
  { key: 're_competingbids', kind: 'choice', required: true },
  { key: 're_statedlaborrate', kind: 'number', value: '125', required: false },
  { key: 're_proposallanguage', kind: 'choice', required: true },
]

export const equipmentSearch = 'TEST'
export const packageSearch = 'PK'

// Choice values from the mocked Labor time category: Straight Time pays the mechanic 100/h and
// Double Time 175/h (see getPackageCostRates in mockApp.ts).
export const timeCategory = { straight: '126110000', double: '126110001' }
export const costs = {
  timeCategory: timeCategory.double,
  tax: '10',
  freight: '5',
  additionalHours: '3',
  additionalMaterial: '20',
  additionalMisc: '10',
  scope: 'Replace worn door roller',
}
