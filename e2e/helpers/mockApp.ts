import type { Page, Route } from '@playwright/test'

// Offline Dataverse stand-ins for UI flow specs. Each module the app imports for data
// is replaced in the browser, so no Power Apps sign-in or tenant is needed.
const js = (route: Route, body: string) => route.fulfill({ contentType: 'application/javascript', body })

type MockOptions = {
  language?: 'en' | 'fr'
  theme?: 'light' | 'dark'
  role?: string
}

export async function mockApp(page: Page, { language = 'en', theme = 'light', role = 'admin' }: MockOptions = {}) {
  await page.route('**/src/data/draftChoiceRepository.ts*', (route) => js(route, `
    export async function getDraftChoices() {
      const set = (...labels) => labels.map(([en, fr], i) => ({ value: 126110000 + i, en, fr }));
      const yesNo = set(['Yes','Oui'], ['No','Non']);
      const yesNoUnknown = set(['Yes','Oui'], ['No','Non'], ['Unknown','Inconnu']);
      return {
        re_leadsource: set(['Sales Lead Rep','Représentant des ventes'], ['Supervisor','Superviseur'], ['Technician','Technicien']),
        re_workcenterrequest: set(['Route','Tournée'], ['Repair','Réparation']),
        re_hasbeenapproved: yesNoUnknown, re_nationalaccount: yesNoUnknown,
        re_emergency: yesNo, re_customerbudgeted: yesNo, re_consultantinvolved: yesNo,
        re_papertype: set(['Non KONE Paper','Papier non KONE'], ['Kone Paper','Papier KONE'], ['NA','S.O.']),
        re_competingbids: set(['None','Aucune'], ['Known','Connues'], ['Suspected','Soupçonnées'], ['Unknown','Inconnu']),
        re_proposallanguage: set(['English','Anglais'], ['French','Français']),
        re_timecategory: set(['Straight Time','Heures normales'], ['Double Time','Temps double']),
        re_billingplan: set(['50% / 50%','50 % / 50 %'], ['Final 100%','Solde 100 %']),
      };
    }`))

  await page.route('**/src/data/dashboardRepository.ts*', (route) => js(route, `
    export async function getDashboard(market, owner) {
      return { mode:'dashboard', ownerId:owner, market, period:'all-time', generatedAt:'2026-10-26T11:15:58Z',
        total:0, marginCount:0, averageCmii:null, statuses:[], jobTypes:[] };
    }`))

  await page.route('**/src/generated/services/Re_repairestimatesService.ts*', (route) => js(route, `
    export class Re_repairestimatesService {
      static async get() {
        return { success:true, data:{ versionnumber:1, _transactioncurrencyid_value:'test-currency',
          re_calculationversion:'2026.1', re_calculatedon:'2026-10-26T11:15:58Z',
          re_totaltruecost:16282.04, re_sellprice:1500, re_suggestedprice:31807.21,
          re_basetargetcmii:0.55, re_recommendedcmii:0.49, re_actualcmii:0.3, re_cmiivariance:-0.19,
          re_amincentive:0, re_bdincentive:0 } };
      }
    }`))

  // Records every save/submit payload on window.__draftCalls for assertions.
  await page.route('**/src/data/draftRepository.ts*', (route) => js(route, `
    export { draftInputs } from '/src/data/draftContract.ts';
    export async function getRequestorProfile() {
      return { name: 'Flow Test User', email: 'requestor@example.invalid' };
    }
    export async function draftOperation(input) {
      (window.__draftCalls ??= []).push(structuredClone(input));
      if (input.mode === 'load' || input.mode === 'clonesource') {
        if (!window.__draftSaved || window.__draftSaved.id !== input.id) throw new Error('Draft not found');
        return structuredClone(window.__draftSaved);
      }
      window.__draftSaved = { ...structuredClone(input),
        status:input.mode === 'submit' ? 126110002 : 126110000,
        version:String(Number(window.__draftSaved?.version || 0) + 1),
        number:'0000000042', salesperson:'Original Salesperson',
        equipment:input.equipment, packages:input.packages.map((p) => ({...p, hours:2, material:50})),
        laborLines:(input.laborLines || []).map((line) => ({...line, rate:line.rate ?? 200})),
        materialLines:input.materialLines || [] };
      return structuredClone(window.__draftSaved);
    }`))

  await page.route('**/src/generated/services/Re_DraftEstimateService.ts*', (route) => js(route, `
    export class Re_DraftEstimateService {
      static async re_DraftEstimate(json) {
        const input = JSON.parse(json);
        const ok = (result) => ({ success:true, data:{ ResultJson:JSON.stringify(result) } });
        const account = { id:'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa', number:'00042', name:'Acme Corporation', market:126110000 };
        const contact = { id:'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb', name:'Draft customer',
          email:'draft@example.invalid', phone:'1234567890', accountId:account.id };
        const starts = (value, query) => (value || '').toLowerCase().startsWith((query || '').toLowerCase());
        if (input.mode === 'accountsearch')
          return ok({ accounts:[account].filter((row) => row.market === input.market &&
            (starts(row.number, input.search) || starts(row.name, input.search))) });
        if (input.mode === 'contactsearch')
          return ok({ contacts:[contact].filter((row) => row.accountId === input.accountId &&
              (starts(row.name, input.search) || starts(row.email, input.search))),
            contactsTruncated:false, locations:[], locationsTruncated:false, locationDescriptions:[],
            locationOptions:[], locationNamesUnavailable:false, locationDescriptionsTruncated:false,
            locationDescriptionsTooLong:false });
        if (input.mode.startsWith('contract'))
          return ok({ mode:'contracts', available:false, reason:'Not available in tests.',
            more:false, contracts:[], notFound:[], equipment:[] });
        if (input.mode === 'presetlist')
          return ok({ mode:'presets', presets:[], nextToken:null });
        if (['partcapabilities','partcatalog'].includes(input.mode))
          return ok({ mode:'partcatalog', catalogVersion:2, available:false, reason:'Not available in tests.',
            currency:'USD', defaultMarkupPercent:10, more:false, parts:[] });
        throw new Error('Unsupported mock operation: ' + input.mode);
      }
    }`))

  await page.route('**/src/data/sessionRepository.ts*', (route) => js(route, `
    export async function loadSession() { return {
      displayName:'Flow Test User', userId:'11111111-1111-1111-1111-111111111111',
      role:'${role}', canReadEstimates:true, canStartEstimate:true, developmentAdminOverride:true
    } }`))

  await page.route('**/src/generated/services/Re_appuserpreferencesService.ts*', (route) => js(route, `
    const record = { re_appuserpreferenceid:'test-pref', re_name:'Test', statecode:0,
      re_preferredlanguage:${language === 'fr' ? 126110001 : 126110000},
      re_preferredlocale:'${language === 'fr' ? 'fr-CA' : 'en-US'}',
      re_preferredtheme:${theme === 'dark' ? 126110001 : 126110002} };
    export class Re_appuserpreferencesService {
      static async getAll() { return { success:true, data:[record] } }
      static async update(id, fields) { Object.assign(record, fields); return { success:true, data:record } }
    }`))

  await page.route('**/src/data/repairEstimatorRepository.ts*', (route) => js(route, `
    export async function getBranchCustomerNames() { return ['Acme Customer']; }
    export async function getBranches() { return [{
      re_branchid:'test-branch', re_branchname:'Test branch', re_branchnumber:'020',
      re_market:126110000, _re_country_value:'test-country',
      _re_currency_value:'test-currency', _re_stateprovince_value:'test-state' }]; }
    export async function getDraftReferences() { return {
      states:[{id:'test-state',en:'Test province',fr:'Province test',countryId:'test-country',frenchRequired:false}],
      currencies:[{id:'test-currency',code:'USD'}] }; }
    export async function getRequestReferences() { return {
      equipmentTypes:[{id:'test-type',en:'Passenger elevator',fr:'Ascenseur pour passagers'}],
      jobTypes:[{id:'test-job',en:'Equipment repair',fr:'Réparation d’équipement'}] }; }
    export async function getPackageCostRates() {
      return [0,1,2].flatMap(role => [0,1].map(time => ({role:126110000+role,time:126110000+time,rate:100+role*50+time*75})));
    }
    const equipmentList = ['TEST123', 'TEST456', 'TEST789'].map((number, index) => ({
      re_equipmentid: index ? 'test-equipment-' + (index + 1) : 'test-equipment', re_equipment:number,
      re_equipmentname:'Test elevator ' + (index + 1), re_functionallocation:'Test location',
      re_soldtoname:'Acme Corporation', re_oem:'Test OEM', re_equipmentage:20 }));
    export async function searchEquipment() { return equipmentList; }
    export async function findEquipmentByNumbers(branchId, numbers) { return equipmentList.filter((item) => numbers.includes(item.re_equipment)); }
    export async function listPackages() { return ['PKG001', 'PKG002', 'PKG003'].map((number, index) => ({
      re_repairpackageid: index ? 'test-package-' + (index + 1) : 'test-package', re_packagenumber:number,
      re_packagenameen:'Repair package ' + (index + 1), re_packagenamefr:'Forfait de réparation ' + (index + 1),
      re_mechanichours:2, re_materialmisctaxcost:50, re_proposalscopeen:'Representative scope text.',
      re_effectivefrom:'2020-01-01' })); }
    export async function getTransactionCurrencyCode() { return 'CAD'; }
    export async function listEstimates() { return { records:[], skipToken:undefined }; }`))
}
