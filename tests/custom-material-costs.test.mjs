import test from 'node:test'
import assert from 'node:assert/strict'
import { calculateCustomMaterialTotal, materialEntryError } from '../src/data/customMaterialCosts.ts'
import { calculatePackageCost } from '../src/data/packageCosts.ts'
import { customCostsError } from '../src/data/requestValidation.ts'

const material = { id: 'm', packageId: 'custom', part: '0001', description: 'Motor', vendor: '',
  quantity: 2, unitCost: 7.73178, unitPrice: 40.376, partType: 'kone',
  catalogPartId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', markupPercent: 10 }

test('material total uses exact unit cost times quantity, never selling price or equipment count', () => {
  const manual = { ...material, id: 'n', partType: 'non-kone', catalogPartId: undefined, markupPercent: undefined,
    unitPrice: undefined, sellingPrice: 20, quantity: 3, unitCost: 10 }
  assert.equal(calculateCustomMaterialTotal([material, manual]), 45.46356)
  assert.equal(calculateCustomMaterialTotal([{ ...material, unitPrice: 900 }]), 15.46356)
  assert.equal(calculateCustomMaterialTotal([]), 0)
  const p = { re_repairpackageid: 'custom', re_iscustompackage: true, re_mechanichours: 0, re_materialmisctaxcost: 0 }
  const labor = [{ id: 'l', packageId: 'custom', role: 126110000, time: 126110000, hours: 2 }]
  const rates = [{ role: 126110000, time: 126110000, rate: 100 }]
  assert.equal(customCostsError(['custom'], labor, [material, manual], 'en'), undefined)
  for (const equipmentCount of [1, 2, 10])
    assert.equal(calculatePackageCost(p, equipmentCount, rates, 126110000, 5, 14, labor, [material, manual]).material, 45.46356)
})

test('unlisted Non-KONE part numbers remain valid manual material input', () => {
  const manual = { ...material, id: 'manual', part: 'unlisted-77', partType: 'non-kone',
    catalogPartId: undefined, catalogDetails: undefined, markupPercent: undefined,
    unitPrice: undefined, unitCost: 10, sellingPrice: 20, pricingSource: 'manual' }
  assert.equal(materialEntryError(manual, 'en'), undefined)
  assert.equal(customCostsError(['custom'], [], [manual], 'en'), undefined)
  for (const language of ['en', 'fr']) {
    for (const sellingPrice of [undefined, null, 0])
      assert.equal(materialEntryError({ ...manual, sellingPrice }, language), undefined)
    for (const sellingPrice of [-1, NaN, Infinity, 1000000001])
      assert.equal(typeof materialEntryError({ ...manual, sellingPrice }, language), 'string')
    assert.equal(materialEntryError({ ...material, partType: 'non-kone', markupPercent: undefined }, language), undefined)
  }
  assert.match(customCostsError(['custom'], [], [{ ...manual, description: '', unitCost: 0 }], 'en') ?? '',
    /positive unit cost/)
})

test('catalog selling override is bounded and does not change cost totals', () => {
  for (const language of ['en', 'fr']) {
    for (const sellingPrice of [0.0000000001, 55.25, 1000000000]) {
      assert.equal(materialEntryError({ ...material, sellingPrice }, language), undefined)
      assert.equal(calculateCustomMaterialTotal([{ ...material, sellingPrice }]), 15.46356)
    }
    assert.equal(materialEntryError({ ...material, sellingPrice: 0 }, language), undefined)
    for (const sellingPrice of [-1, NaN, Infinity, 1000000001, 0.12345678901])
      assert.ok(materialEntryError({ ...material, sellingPrice }, language))
    assert.ok(materialEntryError({ ...material, sellingPrice: 10, catalogPartId: undefined }, language))
    assert.equal(materialEntryError({ ...material, partType: 'non-kone', catalogPartId: undefined,
      unitPrice: undefined, markupPercent: undefined, sellingPrice: 10 }, language), undefined)
    assert.equal(materialEntryError({ ...material, sellingPrice: 10, unitPrice: 0 }, language), undefined)
  }
})

test('catalog cost overrides stay positive and drive the material total even with usable source cost', () => {
  const line = { ...material, unitCost: 9.125, catalogDetails: { requiresCost: false, unitCost: 7.73178 } }
  assert.equal(calculateCustomMaterialTotal([line]), 18.25)
  for (const unitCost of [0, -1, Infinity, 1000000001, 0.12345678901])
    assert.match(materialEntryError({ ...line, unitCost }, 'en'), /positive unit cost/)
})

test('part number and natural-number quantities are mandatory in both languages', () => {
  for (const language of ['en', 'fr']) {
    assert.equal(materialEntryError(material, language), undefined)
    for (const change of [{ part: '' }, { part: '  ' }, { quantity: 0 }, { quantity: -1 }, { quantity: 1.01 },
      { quantity: NaN }, { quantity: Infinity }, { quantity: 100001 }]) {
      assert.ok(materialEntryError({ ...material, ...change }, language))
      assert.throws(() => calculateCustomMaterialTotal([{ ...material, ...change }]), /Complete/)
    }
  }
  for (const quantity of [1, 2, 100000])
    assert.equal(materialEntryError({ ...material, quantity }, 'en'), undefined)
})

test('invalid costs and saved package-priced references cannot masquerade as itemized totals', () => {
  for (const unitCost of [0, -1, NaN, Infinity])
    assert.throws(() => calculateCustomMaterialTotal([{ ...material, unitCost }]), /Complete/)
  assert.throws(() => calculateCustomMaterialTotal([{ ...material, pricingSource: 'package', unitCost: 0 }]), /package amounts/)
})
