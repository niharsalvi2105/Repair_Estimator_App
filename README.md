# KONE Repair Estimator Code App

React/TypeScript Power Apps Code App using generated Dataverse services. No
browser SQL connection, separate authentication flow, local operational record
store, or selectable demo roles.

## App and Dataverse references and change tracking

See the [Repair Estimator formula reference](Audit_Track/FORMULAS.md) for formulas,
input dependencies, rounding rules, and the difference between saved pricing and previews.

See [Audit_Track/app.md](Audit_Track/app.md) for UI controls, navigation,
frontend preview/payment/chart calculations, server-result boundaries and UX gaps.
Update it in the same change as frontend code, styles, assets or configuration.
See [Audit_Track/plugin.md](Audit_Track/plugin.md) for backend API/plugin triggers,
authoritative formulas, snapshots, locks, errors and registration requirements.
Update it in the same change as backend/plugin code, schema or test projects.
See [Audit_Track/dataverse.md](Audit_Track/dataverse.md) for table/column mappings,
read/write flows, UI-only fields, pricing behavior, known gaps and dated Dev
verification. Update it in the same change as related application/data code.
The Dataverse documentation workflow checks all relevant references; branch protection
must require the check to enforce it before merges. It does not automatically
monitor live Dataverse changes or validate the document's factual accuracy.

### Verified Dev real-data test (2026-11-05)

The approved currency-aware package key and assignment/provenance Memo columns
are published. Three exact CKE CAD package references were added without changing
the 280 existing packages. Both signed assemblies were updated in place and their
uploaded hashes verified; the frontend was pushed and its matching entry asset
observed in the running app. A real source-linked draft was saved, reopened and
saved through the published UI, with CAD calculation version `2026.7` and exact
source-snapshot/live-rate cost reconciliation. Missing customer and wrong-currency
inputs remain rejected without partial writes. No Submit/email was attempted.
This verifies the small admin Dev sample, not the full import, non-admin access,
external workbook rendering or a production five-unit test. See the references
above for local-test limitations and remaining work.

The Pricing & CMII summary now uses the supplied dashboard design: four price
cards, a non-double-counting cost composition, CMII gauge, breakdown and incentives.
Its frontend-only Dev publication was verified against the existing saved draft.
Pricing formulas and submission rules are unchanged; missing values are not zero.

The Opportunity page now bundles its logo inline, generates an editable default
title, displays the selected Account number/name, and fetches eligible linked
Contact details and functional-location numbers without a second search. The
final Dev runtime was verified with the real source-backed sample. Location
numbers are not building descriptions. The user-approved location-description
source is linked active Equipment Description: a complete unique value autofills
a blank field; multiple values offer an explicit dropdown. Saved/manual values
are preserved. Incomplete or overlength lists never establish a unique default;
missing data and signed-in organization mappings still need authoritative data.
See the references above for publication evidence and bounded-read limitations.

## Exact customer-master bulk import

[Customer staging](automation/import-customer-masters-bulk.py) validates the
Account/Contact workbooks and stores every source column, including unmapped
export markers, in `re_sourceexportmetadata`. It rejects source errors, ambiguous
numeric-to-text values, overlength fields and unimportable parents rather than
truncating or inventing data. Repeated Contact emails do not merge source IDs.
Use local private paths **outside this repository** for both staging and report.
Staging contains customer data: never commit, upload or expose it.

```powershell
python .\automation\import-customer-masters-bulk.py `
  --source-dir 'C:\Private\Source' `
  --state 'C:\Private\customer-state.sqlite' `
  --report 'C:\Private\customer-report.json'
python .\automation\apply-customer-masters.py `
  --source-dir 'C:\Private\Source' `
  --state 'C:\Private\customer-state.sqlite' `
  --report 'C:\Private\customer-report.json' `
  --apply --batch-size 1000 --max-batches 1
```

The first command makes no business-record writes. The second uses the separate
`CreateMultiple`/`UpdateMultiple` transport: multi-record `UpsertMultiple` failed
in Dev with HTTP 400, whereas direct 10/500/1,000-Account pilots passed full
read-back verification. Do not bypass the existing staging contract/hash checks
to resume: the apply entry point reuses the unchanged staging implementation,
source fingerprints, metadata guards, collision checks and exclusive lock.
Existing source-key matches retain native GUIDs; active alternate keys protect
creates. Accounts are verified before Contacts can bind their parent GUIDs.
This does not change plugin registration or access permissions.

Start with one verified batch, then omit `--max-batches` to process all remaining
Account and Contact candidates. The sanitized report contains counts and
quarantined worksheet row numbers/reasons, not customer payloads. A batch is
checkpointed only after **every mapped field and parent relationship** matches.
Resume with the same arguments and unchanged files; already exact records are
not rewritten. HTTP/transport failures leave rows inflight, not successful.
Only explicit HTTP 429 throttling is retried, bounded and with backoff; uncertain
writes must be reconciled on resume. An expired-token HTTP 401 on a read
refreshes authentication and retries that read once; writes are not replayed
by that recovery. Never delete the state to retry uncertain
creates, run simultaneous importers, or remove a lock while one is running.
If preparation was interrupted, retain its evidence and use a fresh staging
file; an incomplete preparation cannot be applied.

[Accelerated customer entry point](automation/apply-customer-masters-fast.py)
uses four bounded parallel **read-only** verification requests, with independent
authentication/header state per read. Writes remain sequential and retain the
same CreateMultiple/UpdateMultiple, staging lock, collision, source/contract
fingerprint, exact-field, parent and checkpoint safeguards. This adapter leaves
the prepared staging contract files unchanged. Use the same source/state/report/
checklist arguments, explicit `--apply`, and a verified pilot before removing
`--max-batches`. Do not run the regular and accelerated importers together.
A live read-only 500-Account comparison returned identical mapped values in
8.67 seconds serial versus3.54 seconds parallel; this is a read benchmark,
not a promised full-import throughput or completion time.

To keep the requested checklist synchronized, add
`--checklist 'C:\Private\dataverse-import-checklist.md'` to the apply command.
[Checklist renderer](automation/customer-import-checklist.py) updates it after
each report checkpoint. Only fully verified Account/Contact candidates receive
a completed check; rejected source rows remain a separate correction item.
Other datasets remain unchecked until their own imports and reconciliation
are verified. Refresh the checklist without writes with:

```powershell
python .\automation\customer-import-checklist.py `
  --report 'C:\Private\customer-report.json' `
  --checklist 'C:\Private\dataverse-import-checklist.md'
```

[Remaining Equipment preflight](automation/preflight-remaining-masters.py)
matches source filename, sheet, position and actual header to the v4.0 mapping,
deduplicates identical contract rows and fails on conflicting exact contracts.
It reads live table/column metadata and emits a sanitized mapping-gap report.
It does not read customer row values into its output or perform imports.

### Equipment preparation and existing-record pilot

[Equipment importer](automation/import-equipment-master.py) stages the complete
60-column export in private SQLite, validates mapped types/lengths/precision and
date-only semantics, and quarantines every row in duplicate Equipment-key
groups. Raw XML storage/value pairs for every column, including rejected rows,
remain private source evidence. Source, mapping, implementation and writable
metadata contracts must match on resume. Incomplete staging cannot be applied.

```powershell
python .\automation\import-equipment-master.py `
  --source 'C:\Private\Equipment Master v3Nov2026 1.xlsx' `
  --mapping 'C:\Private\remaining-equipment-preflight.json' `
  --state 'C:\Private\equipment-state.sqlite' `
  --report 'C:\Private\equipment-import-report.json'
```

Preparation does not write Dataverse. `--deploy-schema` explicitly publishes
and verifies Equipment `re_sourceexportmetadata` Memo(100000) and `re_koltype`
String(100). `--apply --customer-state 'C:\Private\customer-state.sqlite'`
processes one bounded existing-record batch (default50, maximum100).
It preserves Equipment GUID, branch and functional-location context, does not
overwrite Account classifications from the Equipment export, and binds only
verified source Account identities. Source errors, missing required context,
new Equipment without an authoritative branch and unverified parents are
deferred/rejected, not silently created or labelled imported. Existing conflicting
Account links stop the batch. Exact mapped-field/raw-metadata/parent read-back
precedes checkpointing; timeouts leave attempted rows inflight for reconciliation.
It does not yet provide full Equipment creation or missing-mapping writeback.

Keep the Equipment report beside the customer report with the filename
`equipment-import-report.json`. The checklist renderer reads it and separates
local full-source staging, schema deployment and actual verified Equipment rows.
Every rejected/deferred row keeps the Equipment import unchecked.

This imports only the approved customer masters, not all 40 solution tables.
Equipment, pricing and reference reconciliation and missing employee/planner/
site crosswalks remain separate gates. Importing data does not publish the app
or its lookup API. See the dated [Dataverse evidence](Audit_Track/dataverse.md)
and [plugin runtime evidence](Audit_Track/plugin.md) before claiming readiness.

### Requested manual-completion workflow (not yet implemented)

Local source now allows first-step Continue without Account/Contact/email so
later steps can be reviewed during customer import. Branch, building and
equipment type remain required; Save/Submit and the server retain complete
customer validation. An English/French notice explains the boundary. This
navigation-only change creates no records, supplies no mock customer fallback
and does not unlock saved pricing without a valid save. Five focused mocked
EN/FR browser tests and build passed; publication to the shared app is pending.

The user approved autofetch when data exists and blank/editable inputs when it
is genuinely missing. Manually supplied data should persist to the appropriate
Dataverse master, including explicit branch/organisation mappings. Edits to
populated shared master values require explicit confirmation; a successful
estimate save must not silently overwrite them. Existing source-export metadata
must remain original evidence, not be relabelled as manually edited values.
This approval does not resolve ambiguous identities, grant user permissions,
or justify guessing relationships. Invalid source rows remain quarantined.
Current customer details are read-only and require imported Account/Contact
selections; the requested workflow needs coordinated frontend/API/schema changes
and live acceptance before it is available.

## Local development

```powershell
npx playwright install chromium
npm run validate
npm install --global @microsoft/power-apps-cli
npm install vite
pa app run
```

Use the **Local Play** URL printed by the Power Apps Vite plugin and sign in.
Opening the Vite URL alone is useful for visual development, but does not supply
authenticated player context. Requests time out explicitly rather than remain
in an indefinite loading state. A CLI sign-in is not a browser sign-in.

## Current integration

- Header avatar: initials from the signed-in user's name, in a fixed 44px
  circle with the full name as its accessible label and tooltip. No profile
  photos are requested or stored; the app has no Office 365 Users connector
  dependency. Missing names use a neutral `?` marker.

- Signed-in identity: `getContext()` from the Power Apps SDK. A linked Dataverse
  user ID and Entra object ID are required.
- Role discovery: generated `RetrieveAadUserRoles`, including direct and
  team-inherited assignments. The repository accepts the OData collection
  envelope (`{ value: [...] }`) passed through by the SDK as well as a raw role
  array. Missing or malformed responses remain errors, not empty role lists.
- Capability checks: generated `RetrieveUserPrivilegeByPrivilegeName`, including
  team Basic privileges. Estimate Read and Create are checked separately using
  exact privilege names retrieved from the estimate table's `Privileges`
  metadata, never names constructed from its logical name.
- Repair Requests and the dashboard request panel: server-filtered
  active estimates. Repair Requests uses 25 records per page with SDK
  continuation tokens; the dashboard requests only the five latest rows. The
  server enforces which records are accessible; the UI does not fetch the entire
  estimate table or calculate organization-wide metrics from a page. Drafts have
  an Open action; reopening requires the draft API described below.
- Request fields: live branches, equipment types and job types; bounded,
  debounced equipment and standard-package searches. French reference labels
  fall back to English. Province/state, branch currency and explicit estimate
  title are included in draft capture.
  Form references load only when a new or existing estimate is opened, then
  remain available for subsequent requests in the same app session. Dashboard,
  Settings and catalog navigation do not initiate those reference reads.
- Master-data metadata: normalized table definitions and in-flight metadata
  requests are reused for the current page lifetime, keyed by approved table and
  UI language (at most 21 tables x 2 languages). Failed loads are evicted and can
  be retried. Search, status and paging query records without refetching metadata.
  Reload the app after schema or permission changes; backend permissions remain
  authoritative for every operation. No operational records are persisted locally.
- Master schemas: the Vite build projects only the 21 approved master schemas
  into a compact inventory and separate on-demand field-definition chunks.
  Transaction/process/security-role schemas and unused generated schema properties
  are not included in the workspace bundle. Projections are derived from the
  current generated schemas during development/build, not maintained by hand;
  field requirements, choices, lengths and navigation hints are preserved.
  Only the selected table's fields are loaded, with failed loads evicted for retry.
- Admin lookups fetch bounded options only after the user focuses or searches
  that lookup, not when every form field mounts. Selected reference labels stay
  visible while options load, fail, or are filtered out.
- The estimator view, including request fields, branch selection and pricing
  summary, is lazy-loaded independently from the dashboard. Draft values,
  selections, step, concurrency version and unsaved guards remain in the parent
  app state when the view unmounts. Settings returns to the same draft; New
  Request still intentionally starts a separate draft after confirmation.
  Dirty snapshots are recalculated only when draft data changes, not for unrelated
  header/theme/loading updates. Workspace import/render failures have an explicit
  retry state without resetting the parent draft.
- Dataverse errors and access-check failures are surfaced. Unknown users,
  missing app roles and failed permission checks do not enable request creation
  or administration. Permission checks are cached for the current app session;
  reload the app after role changes.

Generated files under `src/generated` and `.power` must be regenerated with the
CLI, not edited by hand.

## New request workflow

Within Selected packages, each package's per-equipment details appear
immediately before that same package's aggregate card: package 1 details,
package 1 total, package 2 details, package 2 total. Each details section shows
only its own package under each equipment number. Its always-visible
breakdown uses one equipment: labor hours, mechanic rate, labor cost, material,
applicable tax/freight percentages and amounts, the calculation formula, and a
highlighted estimated total. Applicable package tax/freight is included; these are not selling
prices. Custom labor/material lines and estimate-level additions are not
allocated to equipment. Package-priced KONE uses the package's before-markup
true cost without extra tax/freight. Missing rates, amounts or currency are
explicitly unavailable, not zero. Equipment is paged in groups of 20 per
package; the existing selected-package pagination pages details and aggregate
cards together. Existing selected-package totals and server pricing
remain unchanged.

Desktop navigation uses a compact 240px sidebar, reduced branding, 44px action
targets and consistent outline SVG icons. Narrow screens retain bottom navigation.
The supplied JPEG logo has a 576 x 324 derivative for the sidebar, preserving the
original artwork. Vite emits it as a separate hashed asset rather than embedding
base64 in startup JavaScript. The relative build base preserves the published
Power Apps hosting path; the existing transparency filter is unchanged.
Navigation has no independent scroll container. Only widths up to 640px use
compact bottom navigation for the three available workspaces. Wider windows
keep left navigation with icons and labels horizontally aligned, including on
short laptops and landscape tablets. At heights up to 800px, branding and spacing
compact to keep available workspaces accessible. Quotes and Reports placeholders
are not shown for either role. The app title and KTOC PSR subtitle remain
visible beneath the logo at all left-navigation heights.
Bottom safe-area padding keeps navigation and page content clear of device
gesture areas.

Opportunity details use separate location/assignment, customer details and
request details groups, a bounded reading width and
compact 44px controls. Signed-in salesperson is visually read-only, distinct
from editable fields. Fields stack on narrow/tablet screens, with 16px mobile
input text for legibility and to avoid focus zoom in mobile Safari.
Draft actions use a bordered toolbar with icon/text New and Reload actions and
a right-aligned primary Save action. On phones, Save occupies its own full-width
row; existing confirmations, disabled states and save/reload behavior are unchanged.

The header includes an MKO / CKE / CKQ market selector (initially MKO).
Branches are limited to that market and request lists apply the corresponding
`re_market` filter server-side. Changing market resets request-list paging.
The Branch combobox filters accessible, loaded branches by name or number as
the user types (case-insensitive substring search). Arrow keys and Enter select,
Escape dismisses without changing the branch, and Tab leaves the control without
committing typed text. Unmatched text cannot become a branch lookup.
If a draft has a branch, switching market asks for confirmation before clearing
its branch/equipment/package selections and returning to opportunity details.
This applies before the first save; saved drafts lock the market and branch
only while the estimate workspace is open (including its Settings round trip),
and New draft starts a separate record. Other entered fields are retained for
review when changing an unsaved draft's market. Outside the workspace, including
the dashboard and request lists, market switching is available even if a saved
estimate remains loaded. Switching there clears the entire local estimate
workspace without deleting its saved Dataverse record, and confirms first if
there are unsaved edits; cancelling keeps the market and workspace unchanged.
Market selection is a workspace
filter, never an authorization boundary. Selecting CKQ automatically switches
the UI language to French and saves French / `fr-CA` in user preferences,
preserving the theme. Cancelling a market switch changes neither preference nor
market. Selecting MKO or CKE switches the UI back to English / `en-US`,
preserving the theme; users can still change the UI language
manually. Proposal language remains independent. Market selection is disabled
while preferences are loading or saving so the automatic change is not lost.

Settings supports System, Light and Dark across the entire workspace, plus the
English/French UI-language selector. Both roles can open Settings from navigation
or the header settings control. Return to workspace resumes the previous view
without starting a new request. System follows device theme changes.
The supplied KONE asset is JPEG, not vector artwork. An inline SVG color filter
turns its blue background and letter cutouts transparent while retaining the
white logo tiles, allowing the sidebar color to show through in either theme.
The source image and logo proportions are unchanged; this does not convert the
JPEG into a vector logo.

After authentication the app reads `re_appuserpreference` by the signed-in
Dataverse User lookup. If no record exists it creates one with Name, User,
Preferred Language (English initially), Preferred Locale (`en-US` initially),
Preferred Theme (System) and active state. Existing saved preferences are loaded,
not overwritten; missing theme/locale/name on older records are populated.
Theme and UI-language changes save to the same record. Changing UI language also
sets its locale (`en-US` or `fr-CA`), never proposal language. Market is not saved:
the preference table has no market column.

Controls are disabled during initial loading and writes to serialize changes.
Save failures show an explicit unsaved notice and Retry; no localStorage fallback
or false success. A missing/inactive/duplicate preference record is an explicit
error. The User alternate key prevents duplicate users, including concurrent
browser sessions; if a concurrent create fails, retry reloads the existing record.
The generated live theme values are System `126110000`, Dark `126110001`,
Light `126110002`. No generated source was edited by hand.

Grant own-record Read/Create/Write on App User Preference and appropriate
Append/Append To on its User lookup. Dataverse must prevent users from modifying
another user's preferences; filtering in React is not authorization. This is the
first enabled write surface. Estimate transaction writes require the separately
deployed draft API below.

The original equipment-first three-step skeleton has been replaced with:

1. **Opportunity details**: signed-in salesperson, branch, building, customer
   name/email/phone in a separate customer section, equipment
   type, optional job type and supervisor, work-centre request, technician count,
   approval indication, National Account, emergency, subcontractor cost, budget,
   paper type, consultant, competing bids, stated billing rate and proposal language.
2. **Equipment & packages**: existing branch-scoped equipment search, explicitly
   unbound equipment entry (pre-existing, not extended in this release), and mixed
   standard/PSR, CSTM and T&M packages without a three-package business cap.
3. **Cost inputs**: time category, additional labor hours/material/miscellaneous,
   use-tax/freight percentages and additional scope. CSTM adds estimate-level
   labor/material cards. No client cost calculation.
4. **Pricing & margin**: entered sell price, billing plan and margin comments.
   Saved server pricing summary, also shown prominently in the final Review stage.
5. **Review**: read-only customer/contact and building confirmation, partner identifiers
   and CTT notes, selected equipment/package summary. Save draft is enabled when
   the required inputs are complete. The toolbar retains Save draft; the final
   Review action is Submit estimate, with an explicit confirmation.

Customer name is an editable searchable combobox. After selecting a branch,
opening the control loads distinct, nonblank `re_equipment.re_soldtoname` values
from active equipment in that branch, following all result pages. Names are
trimmed and deduplicated case-insensitively. Search filters the loaded names;
up to 50 suggestions are displayed with guidance to refine larger matches.
Users can also type an unlisted name. Changing branch clears the customer name.
This remains text saved to `re_customername`, not an Account or equipment lookup;
it does not filter the equipment search or populate customer email/phone.
Loading failures are shown with Retry and do not prevent manual name entry.

All request/cost/pricing choice dropdowns (work-centre request, has it been
approved, national account, emergency, customer budgeted, KONE/customer paper,
consultant involved, competing bids, proposal language, labor time category and
billing plan) read their **published choice labels** from Dataverse metadata
using read-only Web API GETs declared as the `re_choicemetadata` API definitions in
`.power/schemas/appschemas/dataSourcesInfo.ts` (executed through the SDK
`customapi` channel, the same channel as `re_DraftEstimate`, so no new table
registration or `pac` data-source step is needed):
1. `stringmaps` filtered to `objecttypecode = re_repairestimate` and those 11
   columns (one request, ordered by display order);
2. if that fails, `GlobalOptionSetDefinitions(Name='…')` for each mapped global
   choice;
3. if that fails, the `re_DraftEstimate` mode `choices` (needs the rebuilt Draft
   assembly).
Values are the real Dataverse choice values; English uses language 1033 and
French 1036. Only a normal rebuild/republish of the code app is required.
The columns map to these global choices (in `src/data/draftChoices.ts` and the Draft
API): `re_workcenterrequestchoice`, `re_yesnounknowchoice`, `re_yesno`,
`re_papertype`, `re_competingbidstatus`, `re_proposallanguagechoice`,
`re_timecateogry` and `re_billingplan`.
The form does not use generated option constants or hardcoded translations; the
saved value is the Dataverse choice value. French falls back to English when a
French label is absent (import French choice translations into the solution).
Loading retries once automatically; only if every source fails is a short message
with Retry shown (technical details go to the browser console). No static fallback
list is
substituted. Saved values missing from current published choices are retained
visibly with a warning, not silently cleared. Blank remains optional.
The rebuilt Draft API validates every nonblank choice against the same published
metadata, not fixed numeric ranges; the currently deployed Draft API's range checks
also accept these real values, so saving works before the plugin is upgraded.
The existing API string parameters/registration are unchanged.
This does not change pricing semantics: pricing still interprets configured English
choice labels and situational rules. Adding/renaming a choice requires reviewing
those rules; a newly available choice does not create new pricing behavior.

With submission automation disabled, `mode: "submit"` on the transactional Draft API saves
current inputs and child snapshots, recalculates pricing, then changes status to
Submitted and records `re_submittedon` in the same synchronous transaction.
Invalid pricing, missing positive selling price, required margin justification
or a required billing plan reject submission; Dataverse rolls back the operation.
The app retains local edits on failure. Submission is not approval, email delivery
or Salesforce integration. Submitted estimates can be opened from Requests in
read-only Review; header and child edits remain blocked server-side.

Deploy the submission-export schema below before this frontend or the latest Draft
assembly: both now reference the reserved export columns/configuration table.
Keep the automation configuration disabled until the complete flow is validated.
Existing synchronous pricing Update
registration must include `re_estimatestatus`, with its complete `pre` image;
existing header/child locks and status-history registrations must remain enabled.
Test with a non-System Administrator account before rollout, including rejected
submission, status history, read-only reopening and recovery after a timeout.

### Submission workbook automation (not live)

The additive schema in `backend/submission-export-schema.json` is deployed in Dev,
with active unique keys and the `RepairEstimator` configuration disabled. The
new assemblies, export API, synchronous export locks and email flows are not yet
deployed/enabled. A Connected connector is not evidence that a flow is authorized
or that an attachment was delivered.

The locally tested enabled path is:

1. Save inputs/snapshots and reuse full pricing/submission validation.
2. Atomically freeze a typed payload and create one `re_estimateexport` row.
3. A Dataverse **Added** trigger on that table starts the selected flow. Never
   trigger submission email on ordinary `re_repairestimate` creation or draft saves.
4. Claim the request using `re_EstimateExport`; a competing run must stop when
   `claimed=false`. Copy a clean SharePoint template to an independent workbook,
   run `automation/office-scripts/FillEstimate.ts`, verify its identifiers, revision,
   counts and frozen amounts, then fetch the generated file bytes.
5. Persist `sending` before invoking Outlook, with automatic email retries
   disabled. Only a successful Outlook action permits `accepted`, then `finalize`.
   Finalization preserves frozen prices and sets Submitted/submission date.

The estimate remains Draft plus a separate export lock while awaiting automation.
The UI shows bilingual progress, disables editing, provides a validated workbook
link and bounds automatic refresh; Reload remains available. Requests/recent lists
label queued Draft records as submission-locked. Dashboard lifecycle counts are
unchanged: an awaiting estimate is not counted as Submitted. Failed/uncertain
requests remain locked and require flow-owner recovery, never another Submit click.

`sample` and `expanded` are alternative request modes, not two sends per click.
The sample output stays on `VBP Submission`; the expanded alternative adds
Equipment, Packages, Labor, Materials and Costs detail tables. Frozen numeric
values and formatted label/text are kept separately, identifiers remain text,
formula-like text is escaped, and custom material/labor rows expand while moving
named anchors and the print area. Original sample values, metadata, macros and
unrelated attachments must never be copied into templates. The template builder
accepts sanitized style-only layouts; without them its output is a clean prototype,
not a claim of sample fidelity.

Use the approved `Automation_Testing62` SharePoint site and dedicated
`Shared Documents/RepairEstimator/{Templates,Scripts,Generated}` folders.
Test emails must use the approved internal sender and fixed test-recipient list;
customer fields must never supply To, CC or BCC.

The Custom API main plugin cannot rely on an unsecure step configuration. It
loads the unique active `re_exportconfiguration` row under the system service and
checks its approved flow identity; absence/ambiguity/disabled configuration fails
export closed. Administrators alone may write that configuration. Outbox records
and reserved header fields must be protected by all synchronous export lock steps
listed in the schema, including Create/Update/Delete and every child table.

Dev schema tooling:

```powershell
node automation\deploy-schema.cjs
node automation\deploy-schema.cjs --apply
```

The first command is read-only. The second only creates additive Dev schema and
an explicitly disabled configuration; it does not register plugins, deploy flows,
enable automation, modify existing estimates or send mail. Azure CLI authentication
is used in memory; no access token is written into source or output. Never run it
against production.

Local validation:

```powershell
dotnet test backend-pricing-tests\RepairEstimator.Tests.csproj --configuration Release --no-restore
dotnet run --project backend-tests\DraftTests.csproj --configuration Release --no-restore
node --test tests\draft-contract.test.mjs tests\submission-export.test.mjs
npx tsc -p automation\office-scripts\tsconfig.json
```

Before enabling: verify connection references in the solution flow designer,
tenant Office Script execution, template appearance/merged-row expansion, protected
role permissions, before-send failure recovery and uncertain-send review. Then
test both mutually exclusive proposals end to end with internal recipients,
including duplicate triggers, rejected submissions, overflow and reopened XLSX
values. Outlook acceptance is not guaranteed inbox delivery. A lost send response
must enter needs-review; do not automatically resend or unlock.

This sequence uses the production MKO `KTOC PSR Estimator` header/cost/pricing
sections and generated live `re_` fields/choices, not a new start-estimator form.
The transcript adjusts the workbook: supervisor is optional and customer contact
is entered on the first page and confirmed read-only at review. Functional Location
Description has one editable input in Opportunity details and is still stored in
`re_buildingname`; no Dataverse schema change is required. Proposal language is independent of the UI language.
Equipment quantity is derived from selections, not a second conflicting input.
Equipment search accepts pasted lists separated by commas, semicolons, spaces,
or new lines. Each paste trims whitespace, removes duplicates, and checks all distinct values against active equipment
in the selected branch, reports missing/already-selected values, and preserves
input order. Lookups run in batches of 50 without truncating the pasted list.
This does not impose a total selection cap. Matched equipment retains its existing details display.
Typing after a paste refreshes branch-scoped results, and stale search results
cannot be selected while the current query is loading.
Typed lists display an explicit Add equipment list action and can also be added
with Enter. A multi-number list is never offered as one unlisted equipment number.

An alternative **Import equipment from Excel** action appears on Equipment &
packages without replacing search or paste. Use the two-step import panel:
**Download Excel template**, then **Upload
Excel file**. The chosen filename stays visible and detailed format guidance is
expandable. Actions sit side by side on desktop and stack on mobile; import
results separate the added count from unlisted, duplicate and skipped numbers.
Fill the template's single worksheet, then upload it (5 MB maximum). Keep these column headers:
`Equipment Number`, `Equipment Name`, `Age`, `Location`, `Manufacturer`.
Equipment Number is required, at most 20 characters, one identifier per row.
Other details are optional; name/location/manufacturer allow 100 characters,
and age is a whole number from 0 to 200 (blank means unknown, not zero).
Store identifiers as text to preserve leading zeros and long/alphanumeric values.
Numeric cells with a simple all-zero number format retain their padded zeros.

The complete workbook is validated before selection changes. Blank rows are
ignored. Duplicate numbers are case-insensitively skipped; conflicting details
for a duplicate reject the workbook rather than choosing an arbitrary row.
Already selected numbers are not added again. Corrupt/protected files, formulas,
errors, unsupported cell types, missing headers and multiple populated sheets
produce explicit errors. Uploads share the existing estimate child-operation
budget and byte-budget checks; they never silently truncate the list.

All numbers are looked up against active equipment in the selected branch in
batches of 50. Matched equipment uses Dataverse details, never Excel overrides.
Unmatched rows become unlisted equipment **in this estimate only**, using Excel
name/age/location/manufacturer and the Opportunity customer. No equipment master
records are created. File order is preserved and the result reports added,
unlisted, duplicate and already-selected numbers. If lookup fails, nothing is
added; retry the same file. Selection/save is locked during import, and changing
to a new draft/branch invalidates late results. Excel processing runs locally;
the workbook itself is not uploaded to Dataverse.

Persisting unlisted details requires the updated draft plugin: it stores the
existing equipment snapshot columns and does not require the parts catalog.
Existing nonempty snapshots remain unchanged on later saves; missing legacy
unlisted details can be populated. An older backend that discards these details
causes an explicit saved-but-incomplete warning and leaves local details on
screen. Keep the workbook and deploy the updated plugin before saving again.
This code change does not deploy the plugin or alter live Dataverse data.
ExcelJS is loaded on demand, not in the initial application bundle. Its UUID
dependency is overridden to the compatible patched v11 API (ExcelJS uses v4 only).

Billing plan selection shows a payment preview based on the entered selling price:
50/50 or 60/40 down payment/final payment, or zero down payment for Final 100%.
Amounts update immediately and also appear in read-only review. The final payment
absorbs cent-rounding differences so payments sum to the displayed selling price.
Other plans refer to notes instead of assuming percentages. This preview does not
change server pricing or persist separate payment amounts.

### Clone requests and private Opportunity presets

Opportunity Customer details includes optional **Account number** (50 characters)
and **Account name** (300 characters), separate from customer/contact details.
These are UI-only manual inputs, not verified account lookups. Account numbers
remain text to preserve leading zeros. Values remain in the current request's
in-memory workspace during navigation and saves, but are not sent to Dataverse,
saved in presets, copied to clones or restored after a page refresh. The page
labels this limitation explicitly. No backend/schema or live deployment changes
are required or performed for these fields.

Calculate errors are displayed directly in the Pricing & CMII summary as well as
the workspace alert. A failed save or invalid pricing input must not leave only
the initial "Select Calculate" instruction visible. Correct the reported field or
service error and retry Calculate; prices are still read from the saved Dataverse
calculation, never substituted with browser-generated amounts.

The **New Request** sidebar entry opens or resumes the current request workspace;
it does not clear the request or prompt to discard changes. Sidebar navigation,
Settings and header request search preserve the current request and wizard step
in memory. Use **New draft** in the workspace or the dashboard's start action to
create a blank request. These replacement actions still require confirmation
when there are unsaved changes; Cancel leaves the existing request untouched.
Reloading or opening another draft also requires confirmation before replacing
unsaved edits. Save the draft before refreshing or closing the app; in-memory
navigation retention is not persistent storage.

If the UI reports **Unsupported draft operation**, the deployed
`re_DraftEstimate` plugin does not recognize the new operation. Refreshing the
browser alone cannot fix this version mismatch. Build/test Release using the
administrator rollout instructions below, then manually update the **existing**
`RepairEstimator.Drafts` assembly from
`backend/bin/Release/net462/RepairEstimator.Drafts.dll`, preserving the Custom
API association. For presets, also deploy/publish the private table and roles
below; cloning an existing request does not require that table. The UI provides
these instructions for unsupported operations and keeps the original workspace
unchanged. No automatic fallback or production deployment is performed.

**Draft** resumes the same estimate; **Clone** opens a new, unsaved request and
never changes the original. The **Clone request** sidebar page sits between
Repair Requests and Package Details. Fill the Opportunity page and select
**Save as Opportunity preset**, then name the preset. Presets are saved in
Dataverse for the current user/market, available across devices, and can be
used or deleted from this page. There is no browser-storage fallback.

Presets contain branch, province/state, equipment/job type, building,
customer/email/phone, supervisor, work centre, technician count, national
account/emergency/customer-budget flags, paper/consultant/competing-bid choices
and proposal language. They exclude stated billing rate and approval state.
The Repair Requests **Clone** action also offers equipment, packages, custom
labor/material inputs/scope, and billing plan/CTT notes as independent sections.
Opportunity is selected by default; custom costs require packages. The source
branch/market remain as validation context even without Opportunity details.

Copies get a fresh ID and no title, request number, version, status/history,
salesperson, entered selling price, margin override or approval. Current
reference choices, branch/currency, matched equipment and packages must validate
before the workspace is replaced. Missing or ambiguous masters fail explicitly;
equipment is not silently downgraded to unlisted. Unlisted estimate-only details
are retained. Labor rates are discarded and catalog material snapshots flagged
for fresh resolution on save. No estimate/master record is written until Save;
the server revalidates references and recalculates using current pricing.

Activation is **not performed by this change**:
1. Review [the private preset schema](backend/opportunity-presets-schema.json),
   create/publish the user-owned table and columns, and grant only user-depth
   Create/Read/Delete/Append/AppendTo. Do not grant Share/Assign or broader
   preset access to estimator/team roles.
2. Deploy the updated draft API assembly (`presetlist`, `presetsave`,
   `presetdelete`, `clonesource`). Existing-request cloning is independent of
   the preset table. Draft/Submitted/Pending may be clone sources; Pending
   remains unavailable to ordinary editor loading.
3. Verify with two non-admin users that presets cannot be listed/deleted across
   accounts; verify same-user persistence across devices. API operations run
   with initiating-user privileges and assert exact ownership, including admins.
   Platform administrators still retain administrative Dataverse access.
4. Verify source permissions, unsaved copies and recalculation against live
   masters before rollout. After a timeout, refresh presets before repeating
   a mutation; a lost response does not prove that the operation was rolled back.

### Equipment selection by contract (UI removed)

The **Add equipment by contract** card has been removed from Step 2 at business
request, including its retry, search, template download and upload controls.
The app no longer calls the contract API. Ordinary equipment search, list paste
and equipment Excel import remain available. Backend contract operations and
data preparation helpers are retained; the following describes that retained
implementation, not a currently available UI workflow.

The former card supported browsing/searching a contract
number, or download/upload the one-column **Contract Number** Excel template
(.xlsx, 5 MB maximum, 1000 unique identifiers maximum). Text formatting preserves
leading zeros. Blank rows are ignored; malformed rows, formulas and extra
populated worksheets reject the whole file before any equipment is added.

Selecting a contract adds **all active Equipment records linked to an Active
contract in the selected branch and market**, not a separate selection list.
Repeated contracts and already-selected equipment are deduplicated. The summary
reports added/already-selected equipment and contracts without eligible units.
No unlisted equipment or master records are created. The existing equipment
search, import, removal, package quantity, save and reload workflows remain in
use. Bulk resolution checks the shared 1000-child budget and adds nothing when
it would be exceeded; all pages/batches must finish before adding equipment.
New drafts/branch resets discard in-flight results.

The draft API adds read-only `contractcapabilities`, `contractsearch` and
`contractresolve` modes, running with the initiating user's permissions.
Search returns up to 20 distinct contract numbers; resolution pages all matching
units. Missing mapping columns, older backend versions, permission failures,
ambiguous equipment or paging errors are reported explicitly. Contract controls
stay unavailable until their schema/backend mapping is deployed; ordinary
equipment selection remains available.

`VITE_CONTRACT_LOOKUP_ENABLED` remains a gate in the retained repository helper;
it does not restore the removed card. Browser regression coverage verifies that
the equipment workspace renders no contract card and sends no contract calls.

The reviewed local schema is
[`backend/contract-equipment-schema.json`](backend/contract-equipment-schema.json):
`re_equipment.re_contractnumber` and `re_contractstatus` are text columns.
The supplied Equipment Master sheet maps `Contract__c` to equipment `Name`,
branch `Plant_Section__c` and market `Sales_Organization__c`. Only `Status=VALID`
and `CS_Service_Contract_Status__c=Active` rows are eligible. As confirmed,
MKOF maps to MKO; MKOM is also normalized to MKO; CKE/CKQ map directly.

Prepare a local CSV and report with
[`backend/prepare-contract-equipment.mjs`](backend/prepare-contract-equipment.mjs):

```powershell
node backend\prepare-contract-equipment.mjs "<Equipment-Master.xlsx>" "<new-output-directory>"
```

The streaming reader supports the large master workbook without uploading it.
It preserves identifiers, excludes missing/inactive contracts, rejects invalid
or conflicting mappings and never overwrites existing output files. The supplied
replacement workbook yielded 86,718 eligible mappings, 283,385 missing-contract
rows and 58,245 inactive rows. The CSV contains market/branch/equipment match
keys, **not resolved Dataverse record IDs**. An authorized import must uniquely
resolve existing records using all three keys, account for branch zero padding
(for example, source 20 vs branch 020), reject unmatched/ambiguous records, and
clear obsolete mappings during an approved refresh. Never import by equipment
number alone or create/update unrelated master data.

The preparation scripts do not deploy schema, import live records, publish
Power Apps or write to a tenant. Deploy the approved columns and draft assembly,
load/refresh approved mappings, verify non-admin permissions, then publish the
frontend before enabling client use.

#### Dev rollout status (2026-11-01)

The contract columns and updated draft assembly are deployed in Dev. The approved
mapping import updated and independently verified 47,431 existing equipment
records; 39,287 unmatched mappings were skipped. No equipment was created and no
historical estimates were changed. Live capability, search and resolution checks
passed, and the contract-enabled frontend was published.

Contract lookup is a build-time opt-in. To reproduce the enabled Dev frontend:

```powershell
$env:VITE_CONTRACT_LOOKUP_ENABLED = 'true'
npm run build
```

The approved parts-catalog schema and 10,635 rows were deployed and independently
verified in Dev on 2026-11-02. Enabled market configurations use the confirmed
conversion and 10% markup; live capability/search/conversion checks passed for
MKO, CKE and CKQ. Refresh timestamps use Dataverse second precision; source prices
and costs retain their exact supported decimal values.
Non-admin permission verification remains a rollout check; do not treat
successful administrator checks as proof that every user's access is configured.

Source workbooks, generated business-data extracts, live import backups and
credentials are not included in the repository. Obtain approved data separately;
do not commit signing keys or access tokens.

### CSTM spare-parts catalog (deployment-gated)

The CSTM package editor shows only custom labor lines, material lines and a
read-only **Material** total: `sum(unit cost * quantity)` before tax/freight.
Only the active CSTM package's lines appear when editing that package. The
estimate-wide additional-details card remains on the later Costs screen; its
scalar additional-material amount is not copied into the itemized total or
double-counted. Labor entry and server rate resolution are unchanged.

New material rows default to quantity **2**. Part number and a positive whole
quantity (1–100000, no decimals) are mandatory in both frontend and draft API.
Vendor is no longer an editable/displayed column; existing saved vendor metadata
is retained and catalog KONE classification remains authoritative.

The **Part number** combobox searches inside part numbers or descriptions,
supports keyboard selection, and fills the approved description, unit cost and
UOM. Unit Sell Price remains optional and blank/zero means no estimate override;
catalog VK13 stays a separate read-only source value. The entered quantity is
retained when selecting a part; the workbook pricing unit is not an order quantity.
- **KONE**: new rows require a catalog part. Unit cost times quantity contributes
  to material cost; the catalog VK13 price and markup remain a separate selling
  contribution. New rows cannot opt into the old package-amount reference mode.
- **Non-KONE**: approved catalog selection or manual number, description and
  positive unit cost. When the catalog is unavailable, explicitly choose
  **Use manual entry without catalog** for the existing manual pricing route.
  A positive Unit Sell Price is used only when explicitly entered; otherwise
  the existing cost/margin formula applies.

Saved historical rows keep their pricing source:
- **KONE - package amounts (saved legacy)**: the server snapshots the selected Repair Package's
  `re_materialbeforemarkup` as internal cost and `re_materialmisctaxcost` as its
  already-marked-up final selling contribution. Both scale once per equipment,
  regardless of how many descriptive KONE rows or quantities are entered.
  No additional markup, tax or freight is applied to these package amounts.
- **Non-KONE - manual entry**: positive unit cost and quantity are additional
  estimate-level costs, with the existing tax/freight treatment. These may coexist
  with package-priced KONE references.

The KONE final amount appears separately in package details and the server's
KONE-specific suggested price; the entered proposal selling price is not changed.
Standard packages and historical legacy package-priced drafts keep their existing
formulas. Saved catalog source snapshots remain unchanged; recalculation uses the
entered CSTM tax/freight policy described below. Saved package prices
remain immutable across ordinary edits; clones resolve current source values.
Missing or negative package amounts fail explicitly (zero is allowed).
The `_base` field is never used as a markup or selling amount.

Deploy [package material snapshot columns](backend/package-material-pricing-schema.json),
then **both** backend assemblies (pricing `2026.16`), then the frontend.
The saved package-amount route is separate from the spare-parts catalog and
needs no spare-part import or catalog configuration. Do not mix package KONE pricing with
catalog KONE lines, heuristic legacy KONE lines or the legacy aggregate VK13 price.
For older drafts without a before-markup snapshot, reselect the CSTM package to
preview its current amounts before opting in.

New and existing catalog-backed rows use catalog search/selection and per-line KONE
markup controls. They use the draft
API's read-only `partcapabilities`/`partcatalog` modes, not synthetic fixtures.
Missing schema, disabled configuration and service/permission errors leave the
new controls unavailable with diagnostics; existing manual material entry remains
available. Search uses at least two characters and returns up to 20 effective,
active matches; refine the search when more matches exist.

For this separate catalog route, KONE requires catalog selection. Non-KONE supports an approved catalog or manual
entry in estimate currency. Catalog description, unit cost and price are
read-only; editing the part-number search invalidates the old selection until a
new part is selected. Saving resolves trusted source values on the server and ignores
browser cost/price overrides. New typed non-KONE manual entries cannot reuse a
currently active KONE catalog number. Unclassified legacy rows retain their old
behavior; saved typed rows cannot be silently downgraded by an older client.

MKO retains USD; CKE/CKQ use versioned configuration matching the workbook:
CAD cost = USD cost * 1.23 * 1.4; CAD VK13 = USD VK13 * 1.23 * 1.4, as confirmed
for the catalog rollout on 2026-11-02. Existing saved source snapshots are preserved.
Source decimals
retain six places and converted snapshots ten; unit amounts are not rounded to
cents before quantity extension. Manual costs retain their two-decimal contract.
Only approved pricing-unit-1 records are supported until the unit/cost-basis
contract is confirmed. Invalid, expired or ambiguous source data fails explicitly.

KONE markup defaults to the enabled market configuration and accepts 0–100%
(at activation, the approved default is 10%). New CSTM selections default to
5% tax and 10% freight. Enter exact percentage rates directly in the CSTM card:
`3` means 3%, `12` means 12%. These shared estimate rates apply to custom material
costs and catalog selling contributions, not labor. Standard packages remain at
5% tax and 14% freight; legacy package-priced KONE snapshots are not charged again.
The catalog selling contribution uses the same entered tax/freight rates plus
the separate markup, additively rather than compounded.

The markup input accepts 0–100%
(at most two decimals). Pricing `2026.6` retains the itemized-markup replacement for typed
KONE lines with:
`sum(quantity * convertedVK13 * (1 + enteredUseTax/100 + enteredFreight/100 + markupPercent/100))`.
It does not change internal material cost. The legacy header VK13 must be blank
or zero when using itemized KONE; mixing heuristic legacy KONE lines with typed
KONE also requires explicit classification first. Ordinary suggested price and
the KONE-specific suggested price remain separate; entered proposal price is
not overwritten. Unrelated edits and quantity changes preserve saved catalog
snapshots, even when the catalog is disabled. Reselecting a part explicitly
refreshes it; new selections and markup changes require enabled configuration.

Production activation remains separate from the verified Dev rollout:
1. Review/deploy the schema below, including package lookups and decimal precision,
   choice values, currencies and reader permissions.
2. Deploy both updated draft API and pricing `2026.6` assemblies.
3. Approve/load the effective source extract, per-unit contract, conversion
   configuration, zero-amount policy and refresh policy.
4. Test with non-admin users, then explicitly set configuration `re_isenabled`
   to true (default false). Never enable against sample/unapproved data.

This integration covers CSTM package materials. Additional-material itemization
and live master-data refresh/import are not production-wired; the existing scalar
additional-material field on the later estimate-wide screen is unchanged.

### Spare-parts schema and isolated UI preview

The proposed catalog/material snapshot schema is defined in
[`backend/parts-catalog-schema.json`](backend/parts-catalog-schema.json). It is a
design contract, **not a deployed schema or an import/deployment script**.
The revised Material tab owns KONE USD cost and VK13 price. All of its parts are
KONE; non-KONE parts come from a separate approved catalog or manual entry.
The local preparation tool
[`backend/prepare-part-catalog.mjs`](backend/prepare-part-catalog.mjs) reads the
supplied revised Material sheet and writes a Dataverse-column CSV plus a JSON
rejection report without any network calls or live writes:

```powershell
node backend\prepare-part-catalog.mjs "<workbook.xlsx>" "<new-output-directory>" --as-of 2026-11-01
```

It validates the exact headers, ZR00/MKOM/01 context, validity dates, USD source
amounts, pricing unit 1, UOM and unique effective source keys. Leading-zero part
numbers and source precision are retained; CAD costs/prices are resolved by the
server's versioned conversion configuration, not missing Excel formula caches.
As approved for this request, zero cost/price rows are excluded and reported.
Expired and future rows are excluded and counted. Existing output files are
not overwritten. Review the report and source context before importing; the
CSV is not automatically activated or uploaded. Tenant schema, refresh policy,
conversion configuration, roles and deployment still require explicit approval.

For frontend review, run the existing development server and open
`http://localhost:5173/?materialPreview=1` (use the actual server port if different).
This development-only page uses explicitly synthetic fixtures, does not call
Dataverse, has no save action, and loses its state on refresh. Its module/fixtures
are excluded from the production build. The preview itself does not activate the
gated estimator catalog or write through its backend.

The preview supports KONE/non-KONE selection, catalog search, non-KONE manual
entry, CSTM versus additional-material scopes, and 0–100% KONE markup. Preview
defaults are visibly fixed fixture configuration, not live settings. CAD price
uses USD price × 1.4; CAD cost uses USD cost × 1.23 × 1.4, without intermediate
unit-cost rounding. Manual costs are already in estimate currency and clear on
market change. KONE markup changes the VK13 selling contribution, not cost;
KONE tax/freight and markup are additive, not compounded. Selling contribution
is displayed separately from internal cost and is not a full estimate quote.

The preview assumes the source cost is per unit and VK13 price is per pricing
unit. **Do not activate this assumption against production data until approved.**
Production still requires the coordinated deployment and permissions testing
listed above; trusted server snapshots and precise pricing are implemented locally. Current
material Money fields cannot by themselves preserve all derived unit precision.
The existing requirement that additions need CSTM remains unchanged.

Inputs survive in-app navigation; leaving/reloading warns about unsaved changes.
Non-integer request inputs display two decimal places when unfocused; focusing
reveals the original editable value. Formatting does not round persisted values,
mark a loaded draft dirty, convert blank inputs to zero, or change calculations.
Dashboard average CMII displays two decimal places with the percent sign kept
on the same line. Request counts remain integers.
The dashboard New repair request, sidebar New Request and form New draft actions
all start a separate, empty draft at step 1, with a new ID and no saved version,
pricing or equipment/package selections. They require confirmation before
discarding unsaved edits and are unavailable during a draft save/load.
Changing branch requires confirmation before clearing selected equipment/packages.

This is **not workbook pricing parity or a complete operational workflow**.
Custom/T&M support is prepared locally; it requires the coordinated schema and
assembly rollout in **Mixed packages and custom costs** below. Submission remains unconnected.
Draft save, snapshots and required-field capture are prepared locally but need
the administrator rollout below. The displayed salesperson is the authenticated
user on create and the saved salesperson on reopen; creating on behalf of another
salesperson is not implemented. The coordinated pricing plug-ins below calculate
server outputs when installed together; the app reads those saved outputs through
the existing generated Estimate service using the signed-in user's permissions.
This is not a replacement for a legacy pricing editor.

The Pricing & Margin and Review summary shows total true cost, saved selling
price, suggested price, base/recommended/actual CMII, variance in percentage
points and AM/BD incentives, with calculation time and version. Percent values
are Dataverse fractions, displayed as percentages; money uses the saved estimate's
currency lookup, resolved against loaded currencies, never a hardcoded USD.
UI language selects English/French labels and locale independently of proposal
language. Summary cards stack on phones and wrap large negative margins.

Pricing is fetched after save/reopen when the user views either summary stage.
The retrieved row version must match the editor's saved version; concurrent
updates require a draft reload. Unsaved edits leave the previous saved results
visible with a prominent out-of-date notice. Both summary stages offer Calculate
for a new draft and Recalculate for a saved draft, including after input changes.
The action saves the current draft using the existing transactional save and
server calculation; it does not submit the estimate or offer an unsaved what-if
preview. It requires the same mandatory fields and validation as Save draft.
While saving/calculating, editing and repeat actions are disabled. Submitted
estimates do not offer calculation. New drafts show a calculation prompt,
unavailable/uncomputed calculations show no monetary results, and read errors
have an independent Retry action without claiming that a successful draft save
failed. No pricing is calculated or persisted in the browser. No new plug-in
deployment or schema change is required for this display; frontend publication
remains a separate administrator-approved action.

The draft percentage strings are displayed as percent units (5 = 5%), matching
Excel, not Dataverse fractions. The server mapper converts to the v3.2 0–1 rate
representation for `re_usetax` / `re_freight` and rejects values outside 0–100%.
The similarly named `re_usetaxpercentage` / `re_freightpercentage` fields are
not substituted for the required workbook-mapped fields.

Branch queries select the raw `re_market` choice, not `re_marketname`. The latter
appears in generated types as a formatted label but is not an OData-selectable
column in this environment. Branch records are loaded using continuation tokens.

## Two-role setup (administrator action still required)

### Live role integration

`.env.development` sets `VITE_DEV_ADMIN_OVERRIDE=false`. Local and published
apps resolve the signed-in user's assigned Dataverse roles using
`RetrieveAadUserRoles`, then check effective estimate Read/Create privileges.
The Admin role enables Master Data; both roles enable Package Details and
Settings. Creating a role alone does not assign it to users: assign the
appropriate role directly or through a supported Dataverse team, and share
the Code App separately. Reopen the app after changing assignments because
access is loaded at session startup.

Restart the development server after changing the environment setting. An
explicit temporary `true` still enables development-only Admin UI testing with
a visible warning; production builds always ignore that override. Neither
mode bypasses Dataverse table/record permissions or supplies a localhost identity.

The app recognizes exactly two dedicated Dataverse security-role names:

| Dataverse role name | UI label |
| --- | --- |
| `Repair Estimator - Estimator` | Estimator |
| `Repair Estimator - Admin` | Admin |

These names are defined in `src/data/accessPolicy.ts`. Neither role has been
created or assigned by this code change. An unrelated `Admin`, `Estimator` or
`System Administrator` role does not implicitly become the app's Admin.
If both app roles are assigned, Admin is the displayed role. Users can receive
the roles through Dataverse teams linked to Entra security groups.

The roles already exist in the intended environment. Verify their privileges
and assign them to the intended users/teams. Proposed least-
privilege starting point, to validate with representative accounts:

| Area | Estimator | Admin |
| --- | --- | --- |
| Repair Estimate | Create; own-record Read/Write | Create; organization Read/Write |
| Estimate equipment/packages/labor/materials | Own-record access needed for drafts | Organization access needed for administration |
| Branch/equipment/package/type/job/location reference data | Read appropriate reference records | Read; maintenance privileges only where required |
| Role discovery and user privilege APIs | Minimum privileges required to inspect own effective access | Same, plus required administration privileges |
| Pricing configuration | No direct access solely to display calculated outputs | Explicit configuration maintenance privileges only if required |
| Approvals, documents and history | Permissions determined by server workflow | Permissions determined by server workflow |

Include Append/Append To for lookup associations where required. Do not grant
Assign, Share, Delete, organization-wide customer/equipment visibility, or broad
system customization simply to fix a UI error. Decide branch/region ownership
and team scopes in Dataverse. Sharing the Code App is separate from table/row
access. Security-role privileges from all assigned roles are cumulative.

The Requests list (including header search) and dashboard Recent Requests apply
opportunity names as row headings instead of displaying request numbers. The form
labels this field Opportunity Name (Nom de l’opportunité in French); it still
uses the existing `re_estimatename` column, so no Dataverse schema change is
required. Numbers
remain stored and searchable. Both lists apply
an explicit owner filter for the Estimator app role, using the signed-in
Dataverse system user ID. Admins see all estimates readable under their Dataverse
permissions. Pagination retains this scope; changing scope resets the list.
This is a display rule, not an authorization boundary: additional direct roles,
team roles, sharing or hierarchy access can still grant access outside the app.
For own-record-only authorization, review every effective grant. In particular,
do not test an Estimator with System Customizer inherited from a maker team:
its organization-level Read can override the intended own-record restriction.

React role checks are **UX gates, not authorization**. Dataverse privileges and
row access must reject prohibited API calls independently. Submitted-record
locking, approved transitions, protected calculated fields, pricing and future
Admin actions require trusted server enforcement.

## Draft persistence: prepared locally, administrator deployment required

The recreated Estimate Equipment and Estimate Package tables have been
re-registered and their contracts regenerated. Live metadata confirmed the
parent cascades, master-delete behavior and snapshot columns. Auditing is
intentionally deferred to an administrator; it is not a draft prerequisite.

`backend/DraftPlugin.cs` implements unbound action `re_DraftEstimate` with
string `InputJson` / `ResultJson` parameters. The synchronous handler requires a
Dataverse transaction and uses the calling user's organization service, never
SYSTEM. Header and selected equipment/package rows are written together.
Existing drafts use `IfRowVersionMatches`; stale writers must reload rather
than overwrite. Numbering and salesperson are server assigned. The server
captures master snapshots and preserves them for unchanged selections, ignoring
client-supplied master costs. Package mechanic hours (`Decimal`) and
material/misc/tax cost (`Money`) types were verified in live metadata. Stored
package totals are quantity extensions only, **not authoritative pricing**.

The UI supports create, update, reopen and explicit New/Reload actions, saved/
dirty state, busy controls, failures that retain inputs, and EN/FR labels.
Branch and currency are fixed once saved. Proposal language is independent of
UI language; French-required provinces are validated server-side. Standard
packages always use locked 5% tax and 14% freight, including in mixed estimates.
The existing tax/freight fields are editable only when CSTM is selected and apply
to CSTM costs and estimate-level additions; values are percentages (5 means
0.05 stored). Missing CSTM branch defaults remain blank and must be supplied
explicitly; zero is valid for CSTM. No operational data is
stored in browser localStorage.

The client retains the same new-record GUID after failure. A timeout can mean
the transaction committed: use **Reload draft** to reconcile that ID before
retrying. A repeated create cannot create a second estimate with that ID.
Reload/New prompts before discarding edits. Successful reload replaces local
edits; it does not merge concurrent changes. The current contract loads/saves
labor and material lines; older clients that omit existing line collections are
rejected to avoid deleting them. Unchanged equipment, package and custom-line IDs
are preserved. Children require own-record Create/Read/Write/Delete as well as
header Write and lookup Append/Append To; do not grant broad Delete.
Children retain the estimate's owner; cross-owner administrative edits
may require scoped Assign privileges rather than transferring children to the
administrator.

**Manual registration completed; live draft verification is pending.**
The initial automated deployment was blocked by HTTP 403 /
`prvCreatePluginAssembly`. An administrator subsequently registered the assembly
and API manually. Server metadata now exposes `InputJson` and `ResultJson`, and
the CLI-generated action service is wired into the draft adapter. The
draft-enabled frontend has not been published, and live saves have not yet been
verified.
Do not fall back to independent browser creates/updates: that loses atomicity.

Administrator rollout:

1. Use an authorized account and verify the target environment and solution in
   `backend/deploy.py` (`RepairEstimatorApp`, the `re` publisher).
2. Preserve the ignored `backend/drafts.snk` signing key securely for future
   assembly updates. For a fresh checkout only, generate a key once:

   ```powershell
   $rsa = [System.Security.Cryptography.RSACryptoServiceProvider]::new(2048)
   [IO.File]::WriteAllBytes((Join-Path $PWD 'backend\drafts.snk'), $rsa.ExportCspBlob($true))
   $rsa.Dispose()
   ```

   Do not overwrite an existing deployment's signing identity or commit the key.
3. Build and run local backend tests:

   ```powershell
   dotnet build .\backend-tests\DraftTests.csproj --configuration Release
   .\backend-tests\bin\Release\net462\DraftTests.exe
   ```

   Update the existing assembly manually in Plugin Registration Tool using
   `backend/bin/Release/net462/RepairEstimator.Drafts.dll`; preserve its Custom
   API association. The user has chosen manual deployment. Do not run the
   deployment helper as part of validation. Regenerate the action service with
   `pa app add dataverse-api --api-name re_DraftEstimate --non-interactive` only
   if its Dataverse request/response property definitions change.
4. The draft adapter now calls the CLI-generated `Re_DraftEstimateService`.
   Generated files must only be changed by the CLI. Verify SDK request/response
   shape through authenticated Local Play.
5. Verify live create/reopen/update, generated number, snapshot retention,
   invalid-child transaction rollback, simultaneous stale writers, uncertain
   response recovery, and own/other-user denials using representative accounts.
   Local fake-service tests do **not** establish Dataverse transaction rollback,
   runtime privileges or Power Apps action transport.
6. Run `npm run validate`, then publish the frontend only after approval.

Saved pricing and dashboard displays are wired locally. Submission
and documents remain unconnected in the app. The equipment query is
branch-scoped, not customer-filtered.

## Settings, Package Details and admin Master Data

Estimator and Pricing & Margin are no longer separate navigation entries: they
remain stages within each repair request. **Internal approval routing is outside
this app's scope**, and the Approvals navigation entry is removed. No existing
Dataverse tables, statuses or workbook input columns are deleted by this change.
Quotes and Reports remain unavailable placeholders.

Both app roles can use Settings and the read-only **Package Details** catalog.
The catalog is explicitly cross-country, defaults to active packages, supports
server-side prefix search on number and EN/FR name, and uses 25-row paging.
Opening a package retrieves its available scope, hours, material values,
classification, effective dates, version and reference details. French names
fall back to English. Values are read from Dataverse, never demonstration data.
No create/edit/state actions exist in the catalog, including for admins.
Package and master-data lists use compact aligned desktop columns, readable
mobile cards, neutral filter toolbars and green/gray active-state badges.
Record details separate long scope text into full-width panels; edit forms keep
scope fields full-width and actions separate from the record header. No fields,
authorization rules, query scope or save semantics change with this presentation.

**Master Data** is an admin-only workspace for the 21 v3.2 business master/pricing
tables: Country, State/Province, Branch, Sales Office, Margin Group, Equipment
Type, Equipment, Customer Vertical, Job Type, Package Category, Repair Package,
Scope Library, Labor Rate, Job Size Band, Redundancy Band, OEM Band Rule, Band
Matrix, Margin Rule, Situational Adjustment, Incentive Rate and Pricing Parameter.
Per-user UI preferences continue to be maintained through Settings, not an
arbitrary-user preference editor. Legacy tables outside that inventory and
transaction/process tables are not exposed as master data.

Admins can search/page active or inactive records, create, edit and explicitly
activate/deactivate; there is no hard-delete action. The editor uses generated
schemas and live column/relationship metadata, including real navigation names
for `@odata.bind` lookups. Reference searches are bounded at 20 rows and require
refining when there are more results. Read-only/system/base columns are not
editable. Saves update only changed columns, validate required fields, lengths,
numbers, choices and date ranges, and surface Dataverse validation/permission
errors. Ambiguous write errors require an explicit reload before another write;
create uses a stable client-generated ID to avoid duplicates on retry.
Unsaved changes require confirmation before navigation; writes block navigation.
The SDK does not expose conditional `If-Match` here: simultaneous administrators
editing the same column can still overwrite one another. This is not presented
as optimistic-concurrency protection.

### Required security-role rollout (not applied automatically)

All calls use the existing authenticated Code App SDK and caller's Dataverse
permissions; there is no SYSTEM service or browser SQL connection. The admin UI
gate is not a substitute for server-side privileges. Before rollout:

1. On all 21 tables above, grant **Repair Estimator - Admin** Read, Create, Write,
   Append and Append To at the intended shared-master scope. State changes need
   Write. Grant required lookup-target Read/Append To, including currencies.
   Do not grant Delete merely to enable this UI.
2. Give **Repair Estimator - Estimator** read-only access to packages and their
   Country, Package Category and Currency reference labels, plus the master reads
   required by the estimator. Do not grant business-master Create/Write/Delete.
   Keep the existing own-user preference and estimate/snapshot privileges.
3. A read-only live audit on 2026-10-26 found the two app roles lack most master
   reads/writes, and the Estimator role unexpectedly grants **Create on Branch**.
   Remove that Branch Create grant from Estimator and add the intended Admin
   privileges manually. Other assigned roles are additive: test effective access
   with representative non-System-Administrator accounts.
4. Verify estimator direct create/update/deactivate attempts are denied by
   Dataverse and admin CRUD/state changes succeed in a safe test environment.
   Local mocks do not establish backend authorization or plug-in business rules.

New data sources were generated using `pa app add data-source --connector
dataverse --table <logical-name> --non-interactive`. No backend assembly change,
schema migration, tenant write, deployment or publication was performed for these
pages. Until role configuration and authenticated-host testing are complete, the
new editing surface is **not production-verified**.

## Role-scoped live dashboard

Dashboard presentation follows the user-supplied RE_App mockup: blue KPI values,
cyan/yellow/mint icon tiles, white rounded panels, a three-status doughnut with
exact-count legend, and blue job-type bars with percentages and counts. The
mockup's fabricated trends, quote-sent/completed labels and sample repair
categories are not adopted. The recent-record panel shows the first five records
from the existing bounded request query as aligned desktop rows or stacked phone
details, without filters or paging. View requests opens the full filtered,
paged list; the accessible-record scope remains unchanged. Refresh is a compact
icon-and-label toolbar action; the initials badge uses the royal-blue brand
palette. Charts include
text counts and accessible meters, adapt to stacked phone layouts, and use
theme-specific colors in dark mode. No mockup demo data or runtime code is
imported into the production app.

Request search is in the top header, matching the mockup. Enter or the Search
button opens Repair Requests, preserving the selected market and applying the
existing server-side starts-with match on request number, customer or building.
Submitting a blank query clears search. Equipment search is not advertised or
implemented in this header. Status remains a list-local filter and is preserved
when a query changes within Repair Requests; paging resets to page one.
Dashboard metrics and the dashboard's recent-record panel are not filtered by
this query. Leaving an unsaved draft through search requires confirmation, and
search is unavailable during draft operations or without estimate Read access.
On narrower windows search wraps to its own header row. Labels and actions are
localized; this change requires no backend update.

The dashboard reports **active estimates in the selected market across all
creation dates**, matching the unsearched, unfiltered request lists. Estimators
see only estimates owned directly by the initiating user; Admins see all
estimates accessible through their Dataverse permissions. The server checks
the dedicated `Repair Estimator - Admin` role through direct and team membership,
not a client-selected scope. Dashboard refresh and pricing calculation timestamps
are displayed in Central Time with a zone abbreviation, including daylight
saving time, independently of browser location and UI language. Stored times
remain UTC. Update the Draft assembly for this scope change;
pricing assembly and registration steps do not change.
Estimator metrics exclude team-owned records; Admin metrics include accessible
team-owned records.
Cards show Total estimates, Draft, Submitted and Average actual CMII, in that order. Total
estimates uses the server's full active-record count for the selected market and
role scope, across all statuses (including any existing Pending records).
Submitted does not imply that a quote was sent.
The status donut and its legend show Draft and Submitted only. Pending is
excluded from the donut total and percentage denominator, but remains in the
overall record total, job-type distribution and CMII eligibility.
A Pending-only result shows a zero donut total and an explicit empty-chart message.

Average actual CMII is a simple (not revenue-weighted) average of saved actual
CMII values where sell price is positive, calculation version is populated and
not `unavailable`, and calculated time/actual CMII are populated. Negative margins
are included. A lack of eligible calculations displays a dash, distinct from a
valid zero average; the denominator is shown. Status and job-type distributions
use the same role/market/all-time/active scope; missing job types have a separate
Not specified category, and French labels fall back to English.

`backend/DashboardReader.cs` performs server-side FetchXML aggregates using the
caller service, invoked through the existing `re_DraftEstimate` action with
`InputJson = {"mode":"dashboard","market":126110000}`. The server derives owner
scope; clients cannot select another owner or elevate their role. Responses
include `period: "all-time"` and a null owner for Admin, or the initiating
user ID for Estimator. The frontend rejects old current-year responses rather
than displaying misleading counts. This mode does not write
records and never uses SYSTEM for reads. It returns a separate dashboard-shaped
`ResultJson`; save/load contracts and Custom API parameter metadata are unchanged.
No new connector, API registration, pricing steps or schema changes are needed.

**Manual rollout:** update the existing **RepairEstimator.Drafts** assembly with
`backend/bin/Release/net462/RepairEstimator.Drafts.dll`, preserving the existing
Custom API handler association and signing key. This dashboard change does not
require a pricing assembly update. Refresh authenticated Local Play afterward;
publish the frontend separately only after approval. An old handler will not
support dashboard mode and the app displays an explicit load error, not zeros.

Dashboard results reload on entry, market changes and manual Refresh. Old-scope
numbers are hidden during loading/errors; failed queries have a Refresh action.
The source is not the recent-request list. Both lists use the same role, market,
active and all-time scope; the dashboard displays five entries and the
full request page retains 25-row paging. Counts cover every matching record,
not just the visible page. Request search/status filters do not filter metrics.
Dataverse aggregate scan limits (normally 50,000 input rows) fail explicitly,
as do truncated results or inconsistent group totals; no partial totals or
browser-side whole-table fallback are used. Three aggregate queries are issued,
not a guaranteed single instant snapshot under concurrent changes.

Local tests validate role-based aggregate filters and all-time response scope;
end-to-end deployed action transport and non-admin role checks still require
rollout verification. This scope update requires deploying the rebuilt Draft
assembly before publishing the updated frontend; no tenant data is changed.

## Adapted pricing plug-ins: local only, manual rollout required

`backend-pricing` adapts the developer-supplied plug-in source to the app's live
`re_` schema and v3.2 calculation design. `backend-pricing-tests` references both
real assemblies and tests the engine plus a simulated Dataverse pipeline.
Neither the new pricing assembly nor the coordinated draft update has been
deployed by this change.

- Package costs come from saved Estimate Package snapshots, not current master
  costs. The draft API is the sole equipment/package snapshot writer. Direct
  creates or updates to those child rows are rejected by snapshot guards.
- Draft save suppresses intermediate recalculations and performs one final
  header update after all children exist. Batch writes use the documented
  Dataverse request `tag` parameter plus verified `re_DraftEstimate` ancestry
  and matching estimate ID. A caller-supplied tag alone cannot pass the guard.
  Live diagnostics showed that mutable SharedVariables set inside the Custom
  API handler were absent from child ParentContext snapshots; those variables
  must not be used for this coordination. Update **both** Draft and pricing
  assemblies together during maintenance before retrying a save; no step or
  image changes are required for this transport correction.
- Missing or ambiguous pricing, missing snapshots, invalid custom input,
  invalid margins or incomplete configuration never become an apparently valid
  zero price. Drafts retain their inputs, clear calculated outputs and expose
  `re_calculationversion = unavailable`. The draft response's optional
  `pricingState` passes this state to an explicit EN/FR UI warning.
  Unexpected Dataverse/service failures still fail the operation.
- Submission is blocked when pricing is unavailable. Existing non-Draft records
  (including Pending and Submitted) are locked for both Estimator and Admin,
  without a reviewer-role or plug-in-depth bypass. Child moves check both the
  previous and proposed parent. No reopen/approval transition is implemented.
- Negative actual CMII retains valid costs, suggested pricing and the negative
  margin instead of clearing all outputs for an unmatched incentive band.
  Both production workbooks' F46/H46 formulas return zero on an unmatched
  incentive lookup. The engine permits zero incentive below 0% only when the
  applicable configuration explicitly contains a 0% band with zero AM/BD payout.
  Missing incentive configuration still makes pricing unavailable; below-target
  margin comments and other submission validation remain enforced.
- Per the user's v3.2 decision, redundancy counts active, caller-visible equipment
  at the primary equipment's saved functional location, not sold-to customer.
  Verify representative users can read all location equipment required for this
  calculation; narrower visibility can change the count. Do not grant broad
  customer/equipment access merely to make pricing work.
- Customer, branch, equipment and transaction reads use the caller service.
  Only pricing configuration/choice metadata reads and status-history creation
  use SYSTEM. History records retain the estimate owner and initiating user.
  Runtime roles still need applicable Append/Append To for output lookups such
  as Margin Group, Margin Rule and Job Size Band; verify scopes with real users.
- There is no dashboard aggregation API in this assembly. Custom/T&M requires
  the schema prerequisites and new line registrations below. Do not enable the
  new frontend or assemblies against an unprepared schema.

### Mixed packages and custom costs

Business rules confirmed October 27, 2026:

- Allow mixed PSR/CSTM/T&M packages; each predefined package's hours/materials
  apply to every selected equipment. There is no per-package equipment exclusion.
- Each selected CSTM package requires its own labor and material lines. Hours,
  material quantity and unit cost must be positive; material description is
  required. Vendor and part number remain optional for legacy manual entry;
  gated catalog selections resolve these values from the master. Custom lines are counted
  once, not multiplied by equipment count. Additional estimate-level costs
  remain separate; avoid entering the same work twice.
- Selecting CSTM opens Costs & scope. Enter its lines, tax and freight, then use
  **Calculate and return to packages** to continue selecting packages. Every
  selected package displays the selected equipment count, labor hours, branch mechanic cost rate, labor,
  material, applied tax/freight percentages and estimated cost. Desktop package cards place name and scope on
  the left, with aligned cost details and a highlighted total on the right;
  narrower screens stack the pricing below the description.
  Standard package material always uses 5% tax plus 14% freight. Selecting CSTM
  exposes separate editable CSTM tax/freight percentages; changing those does
  not change any standard package cost. CSTM percentages are shared by all
  CSTM packages in the estimate and also apply to estimate-level additions.
  Pricing labels retain their own column width; missing tax/freight instructions
  span a separate row so they cannot squeeze labels into vertical text.
  Previews use labor = hours per unit x equipment
  quantity x branch mechanic rate; material = material per unit x equipment
  quantity; estimated cost = labor + material x (1 + tax fraction + freight
  fraction). Custom previews use their assigned lines once. These are cost
  previews, not suggested selling prices; saving still recalculates on the server.
- Continuing from package selection shows a card for every selected package
  and the combined package cost **before** additional details. The combined
  amount includes each CSTM package's assigned lines once, but excludes separate
  estimate-level additions. The same summary carries into pricing and review;
  for large selections, cards are paged but the total includes all packages.
  The CSTM line editor opens only when adding or explicitly editing CSTM, not
  when continuing to additional details. Use **Edit CSTM costs** to change its
  lines. Additional labor hours, material and miscellaneous inputs are read-only
  without CSTM. Previously saved additions remain visible and are not discarded.
- Custom lines persist a lookup to their estimate-package row. Legacy unlinked
  lines are assigned automatically only if exactly one CSTM package exists;
  otherwise the user must select a package for each line before saving.
- T&M is a zero-base-cost template in the supplied workbooks, using additional
  estimate-level costs and an entered selling price. It is not actual-time billing.
- Labor role (Mechanic/Helper/Adjuster) and Straight/Double Time select one active,
  effective branch rate. New/changed role-time selections resolve rates server-side,
  cached per combination within the save. Unchanged selections preserve saved
  rate snapshots; no browser rate override is accepted. Missing/ambiguous rates
  reject the transaction rather than silently produce zero labor cost.
- Custom material tax/freight flags are server-set true for Excel parity; no
  per-line exemption controls are exposed. Tax/freight applies to material and
  miscellaneous amounts, not labor. Standard-only estimates also use the fixed
  rates for additional material/miscellaneous costs. Legacy KONE classification
  uses existing vendor/part rules; explicit catalog classification overrides them.
  The legacy special price uses header VK13 and configured markup. Gated itemized
  KONE pricing instead uses saved per-line VK13/markup, with no duplicate header
  contribution (see CSTM spare-parts catalog above).
- Equipment workflow/limits are unchanged; new free-form equipment requirements,
  submission/email, Salesforce and master-data refresh are outside this change.

**Administrator schema prerequisite (manual; not applied by this change):**

Read-only live metadata inspection confirmed labor line has `re_repairestimate`,
`re_estimateequipment`, `re_laborrate`, `re_laborrole`, `re_timecategory`,
`re_hours`, `re_hourlycost` (Money), and `re_totalcost`. Labor Rate's
`re_hourlycost` is **Decimal**, not Money. Live Material Line has **no**
estimate/equipment lookup or many-to-many link; this finding is from live
relationship metadata, not the columns-only export.

In the existing solution, first recheck these exact logical names. Reuse an
existing matching column/relationship if it is now present; never create a duplicate.

| Existing table | Required new column | Type / configuration |
| --- | --- | --- |
| `re_estimatematerialline` | `re_repairestimate` | Lookup to `re_repairestimate`; Business Required; creates the estimate-to-material 1:N relationship. Use referential Restrict Delete to avoid implicit material loss. Review existing orphan rows manually; never guess their parent. |
| `re_estimatelaborline` | `re_estimatepackage` | Lookup to `re_estimatepackage`; optional for legacy rows, required by the draft API for new/updated custom lines. Referential Restrict Delete. |
| `re_estimatematerialline` | `re_estimatepackage` | Lookup to `re_estimatepackage`; optional for legacy rows, required by the draft API for new/updated custom lines. Referential Restrict Delete. |
| `re_estimatepackage` | `re_sequence` | Whole Number, minimum 1, maximum at least 1000; optional for legacy rows. |
| `re_estimatepackage` | `re_iscustompackage` | Yes/No, default No; server-owned snapshot. |
| `re_estimatepackage` | `re_istimematerial` | Yes/No, default No; server-owned snapshot. |

No material-to-equipment lookup is required for this estimate-level release.
Before deploying this package-specific workflow, create and publish both
`re_estimatepackage` lookups above, grant app roles Read/Append on the line tables
and Read/Append To on estimate packages as appropriate, then deploy the updated
draft assembly and frontend. Do not deploy the backend against the old schema.
Regenerate Dataverse services/models through the CLI after schema publication;
generated files must not be edited manually. The draft API owns the new lookups
and validates that each link belongs to a selected CSTM package in this estimate.
No new package-role choice values are required: first/second/third remain
compatible; later packages use the third role with the distinct sequence field
as the authoritative order. Legacy rows fall back to their existing role order.
Existing saved standard snapshots stay unchanged; new package flags come from
the master only when selected, not from client input.
Read-only live key metadata contained no alternate keys on these three child
tables; recheck before deployment so a subsequently added estimate/role key does
not prevent additional packages from sharing the legacy third role.

Verify line quantity/hour precision (2 decimals), text lengths (description 2000,
vendor/part 100), currency/owner lookups and Money precision before deployment.
Existing equipment-linked custom lines retain their links; removing associated
equipment requires explicitly removing those lines first.

**Technical safeguards (not an unlimited-capacity promise):**

- Equipment selection has no business count cap, for either catalog or unlisted
  equipment. All selected units are saved and reopened; the technical budgets
  below still apply and report explicit errors instead of truncating records.
- Save input: maximum **200,000 UTF-8 bytes**, checked in browser and backend;
  errors never truncate records. Save/load response: maximum **1,000,000 bytes**,
  checked in the API inside the transaction.
- Maximum **1,000 child mutations per save**, including retained-row writes and
  removed-row deletes across equipment/packages/labor/materials. Child reads and
  pricing selection reads also stop above 1,000 rows per collection. These are
  technical processing budgets, not equipment or package business limits. A large replacement
  may exceed the budget even when its final row count is smaller.
- Draft API child reads page in blocks of 100, with deterministic ID ordering;
  pricing reads page in blocks of 500. No old 100-row truncation.
- Package search remains bounded at 20 results. Selected packages render 20 at
  a time; labor/material cards render 10 per collection, including read-only review.
- Equipment/package/custom-line saves are transactional, preserve unchanged child
  identities and snapshots, and trigger one final calculation. Timeout recovery
  still requires reload before retry; there is no automatic retry of uncertain writes.
- Pricing version `2026.4` retains the combined package/custom cost path from `2026.3`,
  applying fixed standard rates separately from editable CSTM rates, including
  stated-labor-rate pricing. Deploy both updated draft and pricing plug-in
  assemblies before relying on live saved totals; no new tax/freight columns
  are required. Existing saved pricing is refreshed on recalculation, not retroactively.
  Stated labor billing rate remains optional; blank or zero uses standard CMII
  pricing. Entered rates must be finite and nonnegative. Inline guidance and
  save-time validation apply even when saving from another stage. Positive
  rates are not given an arbitrary minimum: the server checks the resulting
  margin. Unavailable pricing is an explicit alert with rate/configuration
  remediation; it is not presented as a completed pricing calculation.
  Stated-rate margin inputs include both cost paths. Existing standard formulas
  and final two-decimal rounding remain unchanged.

Deploy during a maintenance window: apply/publish schema, check scoped line
Read/Create/Write/Delete and Append/Append To privileges for both app roles
(including Labor Rate Read/Append To), update **both** signed assemblies, add
the registrations below, then deploy the frontend. Do not deploy only the UI.
Keep existing signing keys and Custom API association. No tenant schema, role,
data, registration or frontend deployment is performed by this source change.
Validate authenticated create/update/reopen, real transaction rollback, material
parent authorization, both roles, all six labor combinations, mixed-package
golden cases, and representative large drafts before enabling production use.
Local tests do not establish the hosted plug-in timeout or production capacity.

Build and validate both assemblies:

```powershell
dotnet test .\backend-pricing-tests\RepairEstimator.Tests.csproj --configuration Release
dotnet build .\backend-tests\DraftTests.csproj --configuration Release
.\backend-tests\bin\Release\net462\DraftTests.exe
npm run validate
```

Preserve both ignored signing keys securely: `backend/drafts.snk` and
`backend-pricing/RepairEstimator.snk`. Never regenerate a deployed assembly's
key or commit private keys. After updating the existing Draft assembly, manually
register `backend-pricing/bin/Release/net462/RepairEstimator.Plugins.dll` in the
correct environment/solution, Sandbox isolation, Database storage.
All steps below are **synchronous**, running as the **calling user**. Type names
are under `RepairEstimator.Plugins.Plugins`. Do not register duplicate steps from
the original ZIP; replace/disable conflicting legacy calculation/snapshot/lock
steps as part of an administrator-controlled maintenance window.

| Plug-in type | Table | Messages | Stage | Filtering attributes / images |
| --- | --- | --- | --- | --- |
| EstimateCalculationPlugin | re_repairestimate | Create, Update | PreOperation (20) | No filtering attributes; Update image `pre`, all columns |
| EstimateLockPlugin | re_repairestimate | Update, Delete | PreValidation (10) | No filters or images |
| ChildLockPlugin | re_estimateequipment, re_estimatepackage, re_estimatelaborline, re_estimatematerialline | Create, Update, Delete | PreValidation (10) | No filters or images |
| EstimateEquipmentSnapshotPlugin | re_estimateequipment | Create, Update | PreOperation (20) | No filters or images |
| EstimatePackageSnapshotPlugin | re_estimatepackage | Create, Update | PreOperation (20) | No filters or images |
| EstimateCustomLineSnapshotPlugin | re_estimatelaborline, re_estimatematerialline | Create, Update | PreOperation (20) | No filters or images; register only after the material parent lookup exists |
| ChildChangeTriggerPlugin | re_estimateequipment, re_estimatepackage, re_estimatelaborline, re_estimatematerialline | Create, Update, Delete | PostOperation (40) | No filters; Update/Delete image `pre` containing `re_repairestimate` |
| StatusHistoryPlugin | re_repairestimate | Update | PostOperation (40) | Filter `re_estimatestatus`; image `pre` containing `re_estimatestatus` |

Each table/message combination requires its own step. Header calculation has
no Update filters deliberately, so direct attempts to overwrite calculated fields
are recalculated instead. The snapshot-named types now **guard** the API-owned
snapshots rather than recopying master data.

Before enabling operational use, verify in a non-production environment:
create/update/reopen through authenticated Local Play; exactly one final
calculation; unchanged snapshot retention after master changes; unavailable
pricing and recovery after configuration correction; stale writers and real
transaction rollback; direct snapshot tampering; submitted header/child locks
for both roles; and status-history ownership. Use accounts without System
Administrator to verify permissions. The simulated pipeline does not establish
live SharedVariables propagation, Dataverse rollback, authorization or transport.
Pricing formulas still need approved workbook golden-case reconciliation before
production use. Publish the frontend only after separate approval.

## Validation and rollout

Run `npm run validate` after each change: it builds, lints and runs both test
suites. `npm test` also runs both suites:

- `npm run test:unit`: Node's built-in test runner (Node 24+) checks role
  resolution, privilege-response validation, query selection/filtering/paging,
  user preferences, draft response contracts, errors and timeouts.
- `npm run test:responsive`: Playwright Chromium checks ten viewports from
  320px phones through 1440px desktops, including the 640/641px breakpoint and
  short landscape windows, in English/French and light/dark mode. Journeys cover
  the dashboard, paged request list, searchable branches, equipment/package
  results and selections, all five form stages, expanded review and retained
  inputs. Additional cases cover empty/error request lists and draft create,
  update/reopen, blocked writes, stale versions and uncertain-result recovery.
  Assertions check
  horizontal overflow, sidebar fit without independent scrolling, navigation
  placement, unclipped navigation labels and minimum navigation/header targets.

Install Chromium once with `npx playwright install chromium` after installing
dependencies. The suite starts and stops its own Vite server on port 5186; keep
that port free. Failure screenshots and traces are written to ignored
`test-results`. Browser tests use synthetic identity and Dataverse fixtures at
service boundaries, not live tenant data; they do not verify live authorization,
Dataverse writes, submission or pricing.

Before operational use, sign in through Local Play with separate accounts:

1. No app role: access message, no request queries or creation.
2. Estimator: permitted records only; no Admin navigation.
3. Admin: permitted organization scope; no implicit bypass of Dataverse.
4. Remove Read/Create or reference privileges and check explicit denied states.
5. Verify team-inherited roles, paging, search/status resets, mobile layout and
   EN/FR labels against live data.
6. Test backend denials directly, not only hidden UI buttons.

Live browser data access and role assignments have not yet been verified.

Microsoft documentation:

- [Dataverse integration](https://learn.microsoft.com/en-us/power-apps/developer/code-apps/how-to/connect-to-dataverse)
- [User context](https://learn.microsoft.com/en-us/power-apps/developer/code-apps/how-to/retrieve-context)
- [Dataverse actions/functions](https://learn.microsoft.com/en-us/power-apps/developer/code-apps/how-to/add-dataverse-action-function)
- [Role discovery](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/webapi/reference/retrieveaaduserroles)
- [Dataverse security roles](https://learn.microsoft.com/en-us/power-platform/admin/security-roles-privileges)
# Package equipment assignments and local preview

Selected packages now support actual-equipment checkboxes, defaulting to all units.
Each package's quantity drives its cost cards, saved totals, KONE package selling
contribution and stated-rate calculation. Custom lines and estimate additions
remain counted once. A separate local cost preview works without Account/Contact,
does not write Dataverse, and is not official pricing or CMII.

Deployment requires publishing the optional estimate-package Memo in
[package-equipment-schema.json](backend/package-equipment-schema.json) and deploy
both backend assemblies together before the app. This order was completed in Dev
on 2026-11-05; a real source-linked draft Save/Recalculate and saved assignments
were verified. The live sample uses one unit; the five-unit 4/3/5 case remains
local synthetic-test evidence, not a live five-unit certification.
See [app reference](Audit_Track/app.md), [plugin reference](Audit_Track/plugin.md)
and [Dataverse reference](Audit_Track/dataverse.md) for semantics and evidence.
