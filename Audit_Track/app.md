# Repair Estimator - frontend UI, controls and calculation reference

## 1. Scope and evidence

### PR #23 review fixes (local source; not deployed)

Changes in local source only. Nothing has been published or deployed.

- **Lead attribution:** Sales Lead/Rep requestor defaults apply only after a user
  selects that Lead Source, or while that selection's requestor profile is still
  loading. Opening or reloading a saved or submitted request keeps its saved
  lead name and email.
- **Pricing currency:** Page 4 pricing is current only when there are no unsaved
  input changes, the pricing row version matches the saved draft version, and
  the selling price matches. Both the Review gate and Continue use this check.
  For example, a failed tax/freight save keeps pricing stale.
- **Automatic save:** Page 4 makes at most one automatic save per request. If no
  calculation results, Save draft or Continue retries; nothing retries on its own.
- **Margin justification:** a negative CMII variance requires justification only
  on Continue/Submit. Save draft no longer requires it.
- **CMII validation:** Actual CMII and the 2026.16 suggested-price variance are
  compared as unrounded ratios within four-decimal rounding tolerance. This
  accepts negative midpoints rounded away from zero (sell 320 / cost 330 gives
  -0.0313).
- **Historical variance:** calculations before 2026.16 are still validated and
  labelled as variance against Recommended CMII, on Page 4 and in the PDF.
  Rows without a suggested price also use the recommended basis.
- **CSTM material amounts:** the native `min` on unit cost is now 0. Positivity
  is enforced with `setCustomValidity` on the full-precision value, so a valid
  precise cost below 0.005 that displays as 0.00 can be saved. Unit cost and
  unit sell price are normalized on blur only if edited during that focus,
  so focusing and leaving 7.73178 or 12.3456789012 no longer rounds the stored
  value.
- **Share wording:** after a share request, the message now says the estimate
  was queued for email (EN/FR). The app has only confirmed a Pending outbox
  row, not delivery.
- **Share dialog:**
  - Escape closes the dialog, except while sending.
  - Tab and Shift+Tab cycle within the dialog.
  - Closing it returns focus to the Share button that opened it.
- **e2e selectors:** navigation and submission use `.footer-next-action`; the
  default mock calculation version is `2026.16`.

Local evidence: `npm run lint`, `npm run build` and `npm run test:unit` (253
tests) passed. The full Playwright suite was run on Linux against a HEAD baseline:
147 tests fail at the baseline and 140 with these changes, and the 140 are a
subset of the 147. No test that passed at the baseline now fails. The seven now
passing were fixed by the selector update. The remaining failures predate this
change; many use mock CMII values that do not match the entered selling price.
The share tests now also cover Escape, focus restoration and Tab wrapping.
These are mocked browser tests and do not prove tenant behaviour.

### Request Details cloning (local source; not deployed)

The Opportunity details and contacts clone section now copies the saved Lead
Source, Lead Source Name, Lead Source Email, work-centre request, technician
count, National Account, emergency, subcontractor cost, customer budget,
paper type, consultant, competing bids and proposal language. `re_hasbeenapproved`
remains copied in existing-request clones. Selling Price and Stated Rate remain
intentionally reset; custom labor/material scope and billing/CTT notes remain
controlled by their separate clone checkboxes.

### Shared Across Package Labor & Material imports (local source; not deployed)

Labor and material Excel imports accept `Shared Across Package` in the
Equipment Number column. The value is case-insensitive after trimming and
loads as an empty equipment assignment, matching the app's existing "Share
across package" control. It applies the imported labor/material row to every
equipment number in the selected CSTM package. Exact equipment numbers remain
required for specific assignments. The downloaded templates explain the
accepted value and local unit coverage verifies labor and material parsing.

### Supervisor Name / ID field removed (local source; not deployed)

The **Supervisor's Name / ID** request control is removed from the Request details
step in English and French. It is no longer required, validated, cloned as an
opportunity preset field, or printed in estimate PDFs. Existing Dataverse data
may remain in `re_supervisor` for compatibility, but the app does not expose or
map it in the frontend. No Dataverse schema or plugin change is included.

### Lead Source name schema collision (local source; not deployed)

The user supplied Dev metadata showing `re_leadsourcename` is a read-only
virtual choice-label attribute, not the editable name. Local UI state, draft
payloads, validation, PDF and email mapping now use the proposed optional
`re_leadcontactname` text column (max 100). Labels and validation are unchanged.
The user supplied Dev metadata confirming the replacement is a writable String
and reported updating the Drafts assembly. On 2026-12-13 the user approved
publishing the full current build, and `pa app push` reported success to the
existing Dev app and solution. The live bundle and Save/reload behavior have
not yet been verified; the email flow remains undeployed. The reported clearing
loop has not been independently reproduced. The frontend
build, focused lint and 61 focused Node tests passed locally, including draft,
validation, clone, PDF and email mapping coverage.

After the Dev push, the user reported `RE-151|SUBMISSION_PDF_QUEUE_REQUIRED`
on Submit. The application reports that no submission was sent; this indicates
the delivery gate rejected the request, not that the Lead Source values were
verified on a reopened draft. The PDF queue and email flow remain unverified.

PDF-only submission (local source; not deployed): when workbook export is
disabled, the app still generates the PDF from saved data, but accepts a
Submitted response rather than requiring a workbook queue state. The signed
Drafts and export plugins must store the PDF atomically before status changes,
and the review flow must attach it. Enabled workbook export retains its
existing queued lifecycle. Source changes are not the deployed behavior;
submission remains blocked in Dev until coordinated rollout and acceptance.
The mocked browser submission scenario passed with a manually entered
Supervisor name and email and verified a PDF payload in the Submit request.
It does not verify Dataverse persistence, flow delivery or a real recipient.
The user approved rejecting legacy Draft Submit API calls without a PDF; the
local plugin returns an explicit error before writes. The app already supplies
the saved-request PDF. This API change is not deployed.

The user later reported `Unsupported saved input: re_leadcontactname`. This
message originates in the frontend saved-input guard, not the plugin's
`Unsupported draft field` error. Current local source accepts that field; a
read-only check of the localhost:5173 module also accepted it and the
draft-contract tests passed. The exact app instance that produced the error
and its loaded bundle have not been identified; stale frontend code is a
possible cause, not a confirmed diagnosis. The displayed operation error does
not establish whether preceding Dataverse writes succeeded. After refreshing
localhost:5173 and reopening the same draft, the user reported that Save draft
succeeded. Saved Lead Source values were not independently read back, and PDF
submission and delivery remain blocked.

### Lead Source Save in Dev (user-reported)

After the Lead Source choice was created, the user confirmed that the dropdown
loaded. The user then reported an in-place Drafts assembly update and a successful
Save draft/calculation in BLA-America CNO Dev. This is user-reported runtime
evidence, not independent verification of the deployed assembly or saved field
values. PDF submission and email delivery remain separately gated and unverified.

### Draft version in page footer (local source; not deployed)

The current Dataverse draft version is now shown immediately beside the
Continue/Submit action in the page footer, together with a working Save draft
button. Users no longer need to return to the top toolbar to save while moving
through the request. Unsaved new and clone workspaces show
**Not saved / Non enregistrée**; draft, existing, cloned-after-save and
submitted requests show their saved numeric `versionnumber`. The compact
two-line version badge remains visible on every step and wraps cleanly on narrow
screens for MKO, CKE and CKQ. It does not replace or alter the top status and
request-number indicator.

This is display-only and uses the existing `draftVersion` state loaded from the
Drafts API. No Dataverse field, save payload or lifecycle behavior changes.
The footer Save action is disabled for submitted/locked or busy requests. Local
browser coverage checks position beside the action and updates after save
across languages, markets and request states. Publication and tenant
verification remain pending.

### Two-decimal frontend display with precise backend values (local source; not deployed)

Every user-visible numeric amount and editable monetary/cost input now displays
two decimal places in MKO, CKE and CKQ, including CSTM unit cost, Unit Sell
Price, catalog MD04/VK13 amounts, master-data numeric values, PDF costs/prices,
request inputs and new/draft/submitted/clone/review surfaces. Focused inputs
start from the two-decimal display and allow normal editing; if the user does
not edit an existing precise value, its underlying precision is retained.

This is formatting only. Draft/API state, import values and plugin calculations
continue to preserve/round material prices and costs to ten decimals as
specified, while labor hours retain their two-decimal backend rule. Saving an
existing precise value without editing it does not replace it with the rounded
display. Local unit/browser coverage checks 2-decimal rendering and unchanged
precise persistence. No Dataverse schema, fields, formulas or plugin behavior is
changed; publication and tenant verification remain pending.

### Clone approval copy (local source; not deployed)

Every new existing-request clone copies the source `re_hasbeenapproved` value
for review in the cloned draft. The original draft/submitted request remains
unchanged, while pricing-specific fields such as selling price and stated rate
remain reset. Opportunity presets still omit the approval field; this behavior
applies only when cloning an existing request.

The rule is independent of market and applies to existing-request cloning for
MKO, CKE and CKQ, including drafts and submitted records. Local unit coverage
runs all six market/status combinations, with mocked browser coverage verifying
the copied control after cloning. No Dataverse field, schema or plugin behavior
changes; publication and live tenant verification remain pending.

### Share dialog layout and email formatting (local source; not deployed)

The PDF share dialog now uses explicit label/control rows instead of wrapping
each label around its input. Labels cannot overlap focused inputs at narrow or
desktop widths. The message field has a larger, vertically resizable area and a
short help line explaining formatting preservation. The same component is used
for MKO, CKE and CKQ, for draft and submitted estimates.

Before queuing, plain text entered in the message box is converted to safe email
HTML: blank lines and line breaks are retained, bullet lines beginning with
`-`, `*` or `•` become list items, and numbered lines become ordered lists.
HTML metacharacters are escaped so the message cannot inject mail markup.
The same converted HTML is stored in the existing `re_estimateexport` share
payload `message` and consumed by the existing Outlook action; no Dataverse
schema or flow connector changes are required. Local unit coverage verifies
paragraph/list preservation and escaping, and mocked browser coverage verifies
separate label/control geometry in all three organizations. The Code App must
be republished; live Outlook rendering and the currently deployed solution flow
remain to be tenant-verified.

### PDF display values (local source; not deployed)

Download/share PDF request details now resolve Branch, Province/state,
Equipment type and Job type to the entered Dataverse display values instead of
printing lookup GUIDs. The document also shows the Market code (MKO/CKE/CKQ),
choice labels without their numeric option values, localized custom-labor
role/time labels, friendly KONE/Non-KONE part types, and package numbers rather
than internal package IDs. Export fails with an actionable reference-data
message if one of the four lookup values cannot be resolved, rather than
silently writing an implementation ID.

The change applies to both draft and submitted PDF generation and therefore to
Download and the same PDF attachment used by Share. It changes presentation
only; Dataverse fields, formulas, permissions and persistence are unchanged.
Local unit coverage asserts that resolved labels are present and raw lookup,
choice, labor, and package identifiers are absent. This is not published or
tenant-verified.

### Page 3 tax and freight card (local source; not deployed)

Costs & scope (Page 3) now has a dedicated **Use tax & freight** card above the
Additional details input card for MKO, CKE and CKQ. The card contains only the
existing optional `re_usetax` and `re_freight` request fields; blank remains 0%.
The fields are no longer rendered on Page 4 and remain available on the same
Page 3 component when editing a draft, opening an existing request, or working
on a clone. The CSTM editor also keeps the card visible.

Review shows Tax/Freight in a separate read-only group. Saving uses the same
Dataverse fields and payload mappings, so no schema or calculation changes are
introduced. Local mocked coverage verifies card order, editability, persistence
and removal from Page 4 across all three organizations. This is source-level
evidence only; the change has not been published or tenant-verified.

### Pilot-readiness master check (local source; not deployed)

A full regression pass before pilot hand-over found and fixed:

- **Choice metadata configuration:** regenerating the Code App data sources had
  removed `re_choicemetadata` (StringMaps/GlobalOptionSet reads used by
  Dataverse choice loading) from `.power/schemas/appschemas/dataSourcesInfo.ts`.
  It is restored, and the abandoned `repairestimate_sharebyemail_v2_` Logic Flows
  connector entry is removed (sharing uses `re_EstimateExport`).
- **Draft save with blank selling price:** the Page 4 change had added browser
  `required` attributes, which blocked *Save draft* (for example on a fresh
  clone). Required-ness is again enforced only by app validation: a positive
  price is needed for Review and Submit, not for saving a draft.
- **Continue on Page 4:** typing a price and immediately selecting Continue now
  saves, recalculates and opens Review automatically once current pricing passes
  the gates; a negative variance without justification stays on Page 4 with the
  comment field focused. A progress status is shown while recalculating.
- **Misc/Permit/Expenses label:** also applied to the editable cost input, PDF,
  email templates and Excel submission script.
- **French dashboard actions:** the compact dashboard row shows Download and
  Share as 44px icon buttons (names kept in `aria-label`/`title`) so actions stay
  on one row aligned with the status badge; the Requests page keeps text labels.

Tests that assumed an unsaved draft after setup, Tax/Freight on Page 3, or a
required CSTM Unit Sell Price were updated to the approved behavior. Cloned
requests must answer the mandatory approval question again, by design.

### Page 4 selling-price recalculation and margin gate (local source; not deployed)

On Pricing & margin, Selling Price is now marked required and must be greater
than zero before Continue can open Review. Moving forward from Costs & scope
automatically saves the draft and runs Dataverse pricing, so the Pricing &
Margin Overview appears on Page 4 even before a selling price is entered. The
normal Calculate/Recalculate button is removed from Page 4 and Review; read
retry remains available after a failed pricing read. If an existing draft has a
version but no saved calculation, Page 4 automatically requests that one
base calculation. Submitted records with saved pricing load read-only without
writing. A valid entered selling price
automatically saves the draft and runs the Dataverse pricing calculation after
a three-second typing pause; the Pricing & Margin Overview then refreshes from the newly
saved version. The draft is not submitted, and Continue remains blocked while
the current pricing result is stale, unavailable or still loading.

The saved `re_cmiivariance` controls the second gate. Variance is measured
against the suggested selling price margin (shown as "Suggested price CMII"
next to Recommended CMII on Page 4 and in the PDF), so it is negative only when
the selling price is below the suggested price. A negative variance makes
Comments on booked vs recommended margin required and blocks Continue or Submit
until `re_margincomments` contains a non-whitespace justification. A fresh
non-negative result does not require the comment. Recalculation deliberately
allows an empty comment so a user can improve the selling price and replace an
old negative result; the gate is then re-evaluated against the fresh result.
Fields, labels and errors are presented in English and French, with focus sent
to the invalid field.

Billing plan is required before Continue can leave Page 4. It remains optional
for Save draft, so a partially completed draft can still be persisted, but a
blank `re_billingplan` now shows its inline Page 4 error and keeps focus on the
control instead of allowing Review and failing only at Submit. This applies to
new, draft, existing, submitted/read-only and clone flows in MKO, CKE and CKQ.

Affected frontend-to-Dataverse mappings are unchanged: `re_sellprice`,
`re_cmiivariance` and `re_margincomments` retain their existing definitions.
No columns, backend formulas, submission payloads or client-side pricing
calculations were added. Local evidence covers production build, focused
frontend lint, and mocked Page 4 Playwright scenarios for English and French
blank-price blocking, automatic recalculation, stale-result blocking, negative
variance justification and a fresh non-negative result. This source change has
not been published or verified against a live tenant.

### Unified request control styling (local source; not deployed)

All MKO, CKE and CKQ request, draft, submitted and clone surfaces now share one
control system: 12px form-card corners, 8px inputs/selects/textareas, consistent
48px control height, 24px horizontal grid spacing, aligned helper text and
matching textarea padding. Clone cards and clone-section controls use the same
border and radius tokens. Labels, values, validation and Dataverse mappings are
unchanged. Responsive layouts still collapse to one column on narrow screens.
The frontend build and the three-market consistency browser scenario passed, and
the Code App was published to the Repair Estimator solution. Live visual
acceptance across draft, submitted and clone records remains pending.

### Page 4 miscellaneous label (local source; not deployed)

The Additional details cost card on Pricing & margin (Page 4) labels the saved
`re_additionalmiscellaneous` amount **Misc/Permit/Expenses** in English and
**Divers / permis / dépenses** in French. The same label is now used by the
editable cost input, the PDF export, the source email templates (`email.html`,
`email.fr.html`) and the Excel submission Office Script; the earlier change had
only updated the cost card. Deployed flow/Office Script copies keep the old
label until they are redeployed from these sources. Only the display label changes; the
Dataverse field, calculation, formatting, validation and persistence remain
unchanged. This has not been published or tenant-verified.

### Required Repair request details (local source; not deployed)

The Repair request details section requires Supervisor's Name / ID, Work-centre
request, Number of technicians, approval, National Account, Emergency,
Customer budgeted, Paper type, Consultant involved, Competing bids and Proposal
language. Subcontractor cost and Stated rate cost remain optional. Supervisor
must contain a non-whitespace character and is limited to 100 characters;
technicians must be a whole number from 1 through 3. Other required values are
live Dataverse choices. Missing or invalid fields are marked in English and
French and block Next, Save and Submit; Calculate also requires completion.
Existing drafts can be opened but must be completed before these actions.
Account/Contact remain exempt from first-step navigation as before.

This is frontend validation only; the Drafts API and Dataverse schema are not
changed, so other clients are not guaranteed to enforce these requirements.
The local build, focused lint, Node unit suite, 30 mocked bilingual
required-field scenarios and selected navigation/customer scenarios passed.
Two customer-free preview scenarios reached the preview but failed an existing
unrelated expected-total assertion: expected 2,628.00, actual 2,400.00.
No app publication or live tenant validation has been performed.

### Optional CSTM material selling prices (2026.16, local source)

The new Materials workbook matches the submitted source layout: Description is
followed by two blank spacer columns, then Vendor, Part Mfg, Part #, Quantity
and Unit Cost. A separate Source Total Cost column is ignored; Unit Sell Price
is a different, editable column. Existing seven/eight-column templates remain
supported, but their Unit Sell Price column is interpreted as a price: remove
any Total Cost mistakenly pasted there. Imported unit costs are rounded to ten
decimal places, with midpoint rounded up; amounts must remain positive and at
most 1000000000.

Unit Sell Price is optional for every CSTM material row. A blank field displays
zero and is saved as no override; it is not used as a zero selling amount. Only
a positive edited value is saved and used as an override. Non-KONE without an
override retains the cost/margin formula. Catalog KONE continues to use its
separate read-only VK13 source amount; manual KONE without an override uses the
regular margin route rather than a special KONE selling contribution. Historical
unclassified and package-priced references retain their existing contracts.
An unmatched KONE part can be imported as manual without a selling price;
description, part number, quantity and positive unit cost remain required.
Catalog errors and ambiguous matches still block import. Existing locks and
confirmation-before-replacement remain unchanged.

The merged Materials template also has optional Unlisted Part after Unit Sell
Price. Yes imports a manual KONE row without catalog lookup and requires
description and cost; Unit Sell Price is optional. Non-KONE accepts Yes or blank. Older
seven- and eight-column workbooks remain supported. Manual Non-KONE selling
prices are accepted; the earlier blank-only restriction below is superseded.
The merged source passed the build, focused lint, 16 Excel unit tests and two
mocked English/French import browser tests. This is local source only, not
deployed or tenant-verified.

Labor Excel import now accepts excess precision and rounds hours to two
decimals, midpoint away from zero (for example 15.125 becomes 15.13).
Entered hours normalize on blur; Drafts Save enforces the same rule.
Positive hours rounding to zero are rejected rather than silently omitted.
Material unit costs and positive entered unit selling prices round to ten decimals on
import/blur and Save. Raw values outside the existing bounds remain errors:
hours up to 100000; material amounts up to 1000000000, positive after rounding.
Whole-number quantities, currency totals (two decimals), catalog evidence and
intermediate pricing formulas are unchanged. Focusing/blurring a catalog price
default does not create a custom override.

Local validation passed: build/lint, the complete Node suite, the Drafts
harness, 173 pricing/integration cases and seven targeted mocked CSTM browser
scenarios across
English/French and phone/desktop layouts. Cases cover the supplied labor-hour
pattern, entered/imported precision, required manual price, catalog defaults,
Save retention and completing a historical classified row before saving.
Expected behavior matched these local checks. These are source/test results,
not tenant acceptance; unclassified historical rows remain a compatibility
exception to the new selling-price requirement.
The frontend and both assemblies are not deployed; production behavior and
recalculation of existing estimates remain unverified.

### Pricing overview before proposal inputs (local source)

On the Pricing & margin step, the saved Pricing & Margin Overview, including
Calculate/Recalculate, appears above the Proposal pricing inputs and entered
selling price. The local cost preview remains below the inputs. The Review
step, saved values, validation and calculation behavior are unchanged. Local
build/lint and four browser cases covering layout and recalculation passed;
this change has not been published or verified in the tenant.

### Required Job Type (local source)

Job Type on the first request step is marked required in English and French.
Next, Save and Submit highlight and focus the missing field; Calculate requires
it as well. Existing drafts without a Job Type can still be opened, but must be
completed before saving, calculating or submitting. Opportunity presets may
still omit Job Type and then require selection in the request. The coordinated
Drafts API check and existing `re_repairestimate.re_jobtype` mapping are
documented in the Dataverse and plugin references. Local frontend build,
seven focused browser cases, 79 synthetic pipeline cases and the Drafts
harness passed; these do not establish deployment or tenant behavior.

### Single optional Tax/Freight pair (pricing 2026.14, local source)

Tax and Freight now appear once on Page 4, Pricing & margin, and are optional.
Blank values are serialized as zero and therefore mean 0% rather than falling
back to a Branch, Province or Pricing Parameter value. Page 3 Costs & scope no
longer shows duplicate Tax/Freight inputs, and package/additional-detail cards
show the resulting amounts without repeating editable percentage fields. The
same request-level percentages apply once to eligible standard, CSTM and
additional material; package-priced KONE retains its approved no-extra-tax/no-
extra-freight route. The custom-material entry page no longer initializes
5%/10% and a new standard estimate no longer initializes 5%/14%.

The frontend, Drafts persistence and Pricing 2026.14 loader/engine use the same
optional rate contract. Local build/lint/unit tests, 164 pricing/integration
tests, the Drafts harness and 19 focused EN/FR browser workflows passed. No
frontend, Drafts/Pricing deployment, historical recalculation or live tenant
acceptance was performed; older deployed versions retain their previous
standard 5%/14% and duplicated-field behavior until the coordinated rollout.

### Approved workbook calculation updates (pricing 2026.13, frontend consumption)

The frontend continues to display only saved server pricing; it did not add a
client-side copy of the pricing engine. With Pricing 2026.13, suggested prices
for CSTM Non-KONE material use the material margin floor, AM/BD totals honor the
$75 inclusive $500–$5,000 minimum for positive payouts, and stated-rate custom
labor cost uses each saved labor-line rate. Recalculation, reopen, review, and
export surfaces therefore display the changed server values without changing
their controls or layouts. The frontend's indicative package/material previews
remain cost previews and are not the authority for suggested price. Local
pricing and integration tests passed; no frontend or plugin deployment and no
live UAT verification was performed.

### 2026-11-19 local UAT release candidate

The full source verification passed for the frontend and backend release
candidate: production Vite build and lint passed, all 221 Node unit tests
passed, all 163 .NET pricing/integration tests passed, and the Drafts console
harness passed its field, metadata, equipment, package/KONE, contract, catalog,
snapshot, stale-write, customer, currency and all-six-labor-rate scenarios. The
full Playwright run exercised 354 browser scenarios and completed 352 in the
parallel run; the two failures were 60-second navigation/pointer timeouts. Both
passed with the three related layout scenarios when rerun serially (5/5),
leaving no reproducible assertion or workflow defect.

Covered UAT flows include Admin/Estimator mocked role behavior, request
creation, billing validation, package/equipment selection, CSTM labor/material
imports, standard and custom drafts, reopen/update/stale handling, cloning,
pricing recalculation/error retention, responsive EN/FR UI, master data,
ownership, submission locking, and equipment spreadsheets. These are local
source/browser checks with mocked Dataverse responses. No live tenant record
was created, changed, submitted, cloned or emailed, and separate Admin and
Estimator account acceptance, deployed plugin/version proof, mail/export
delivery and original-XLSM parity remain pending.

**Shared-browser live rerun:** Cold reload in the authenticated Local Play app
completed access initialization and loaded the MKO Admin dashboard with 63
visible estimates; the earlier "Checking your Power Apps identity and
Dataverse access" screen was transient, not reproducible as a stuck state.
The New Request workspace also loaded against live Dataverse at 390px and its
Customer Details controls stacked without clipping or sidebar overlap. This
confirms the two browser symptoms shown during the parallel test run in the
current Admin session, but does not verify the French billing-plan save path
with a live write. The host logged generic 403/404 resource messages during
load; neither prevented authentication, data loading, navigation or rendering.

### CSTM labor-or-material validation (local source; not deployed)

Each selected CSTM package must have at least one assigned labor or material
line; it no longer requires both. Every entered labor line still needs positive
hours, and every entered material line still needs its required description,
positive quantity and valid pricing. The frontend shows
“Please enter either Labor or Material. At least one is required.” only when a
package has neither line type. The backend enforces the same rule.

Affected Dataverse tables/columns: existing estimate package, labor-line and
material-line records only; no columns or UI-only fields changed. Local
validation evidence: focused unit/backend tests, type-check and lint passed.
The supplied workbook could not be inspected because Windows denied access to
its file. No app/plugin deployment or tenant verification was performed; the
published app may continue to show the old both-required message until updated.

### Manual Non-KONE part numbers and CSTM validation feedback (local source; not deployed)

Non-KONE Part # accepts a typed number even when it is absent from the catalog;
the user must still enter a description, positive quantity and positive unit
cost. KONE parts remain catalog-selected. The CSTM validation message now
describes invalid entered lines without implying both line types are required,
and the same validation is rendered only once.

Affected Dataverse tables/columns: none. Local unit tests cover an unlisted
manual Non-KONE part and incomplete material diagnostics; UI behavior remains
local source only. The screenshot's `part-1` is acceptable as a manual
Non-KONE number, but the blank description/unit cost shown there cause the
validation. No app publication or live tenant verification was performed.

### CSTM required-field highlighting (local source; not deployed)

After Next is attempted on the CSTM step, invalid required controls are outlined
in red and the browser focuses/reports the first invalid field. Labor hours,
material description, part number, quantity, unit cost and package assignment
are associated with their field-level checks; highlights clear as fields are
corrected. No Dataverse columns or UI-only persisted fields changed.

Local type-check, lint, unit tests and production build passed. No published-app
or tenant verification was performed.

### Customer detail row alignment (local source; not deployed)

The customer form keeps the documented desktop pairings: Account number with
Account name, Contact name with required customer email, and customer phone
with Functional Location Description. Account-default loading, error and
selection messages remain full-width but no longer occupy an empty grid row
between Account and Contact. This fixes the displayed alignment without
changing field order, validation, customer selection, persistence or pricing.

Affected Dataverse tables/columns: none. No UI-only or persisted fields were
added; existing Account, Contact, email, phone and location fields and their
limits are unchanged. Expected behavior is the three aligned rows above;
before this correction, the defaults-status container separated the Contact
row even when it had no visible message. Local evidence: both English and
French geometry regressions passed, the 20 selected browser regressions and
four fresh-request cases passed, the full responsive suite completed with exit
code 0, production build and ESLint passed, and all 218 frontend unit tests
passed. No deployment or live tenant UI/non-admin verification was performed.

### Material source evidence presentation (local source; not deployed)

The custom material grid keeps its existing nine-column, horizontally
scrollable layout, but the KONE markup is now a compact label/value with a
short explanation. Detailed catalog source values and warnings open in a
viewport-sized, read-only dialog instead of expanding inside the narrow unit
cost cell. The dialog groups values into responsive cards, shows an issue count
beside the entry point, and supports the native close/Escape interaction.
Source evidence and estimate completion requirements remain available; no
pricing, validation, save, or catalog behavior changed.

Affected Dataverse tables/columns: none. No UI-only or persisted fields were
added. Expected behavior is a compact material row and readable, viewport-fit
source details at small and desktop widths. The user reviewed the local UI and
reported that it looked perfect. The existing wide material grid still requires
horizontal scrolling; converting the full grid to responsive cards is outside
this targeted correction.

Local evidence: production build/type-check passed, ESLint passed for the
changed TypeScript and browser test files, and six focused responsive browser
cases passed in English and French at 320px, 589px and 1366px. These checks and
the user's visual feedback do not establish tenant behavior. No app publish,
Dataverse schema change, tenant write, or authenticated live acceptance was
performed.

### Complete and transparent part selection (2026-11-17, local source; rollout required)

The approved catalog version 2 browser exposes every Spare Parts record under
either user-selected KONE or Non-KONE type, without excluding inactive, expired,
future or incomplete rows. Empty search browses the catalog; number/description
search and deterministic 20-row pages with Load more keep the entire catalog
reachable without rendering all records at once. The last read-only Dev/source
reconciliation matched 37,461 valid source identities; the 12 source-error rows
remain quarantined, not newly imported by this change.

The user's selected type controls the estimate classification, independently
of the displayed master type. KONE markup is fixed at 10% of the effective
selling price, never of internal cost; Non-KONE has no KONE markup. Switching
type retains the selected part, original source evidence and manual completion.
Editable historical KONE selections adopt 10% locally and need Save/recalculation;
submitted/export-locked snapshots retain their historical values.

Every result can display its source classification, state, validity, source
context/version, raw cost/VK13, currency, pricing unit, descriptions/UOM and
converted amounts, with explicit missing/invalid/inactive/expired/future reasons.
Unusable cost, missing description and missing UOM enable estimate-only entry.
Selling price is editable even when source VK13 is zero or missing. A positive
effective cost and selling price, description, UOM (20 characters) and whole
quantity are required before Save/Calculate. Monetary completion is in estimate
currency, positive through 1000000000 with at most ten decimals; descriptions
remain limited to 2000 characters. Source zero stays zero and missing stays
unavailable; entered values never masquerade as original VK13. Source records
are neither activated nor updated. Existing manual Non-KONE and historical
package-priced references remain separate supported paths.

Server-generated diagnostics persist in optional material
`re_catalogdetailsjson` (Memo, 20000 characters), alongside existing trusted
source snapshots and effective entered fields. Save verification checks retained
manual completion as well as selling overrides, including server-assigned IDs.
Existing catalog rows without detailed diagnostics stay readable; reselection
explicitly refreshes source data. Ordinary saves preserve frozen source values.

Deployment is not complete: read-only Dev verification found the deployed
capability available but without `catalogVersion`, and the new Memo absent.
The new client deliberately rejects that older filtering API with an explicit
schema/backend update instruction rather than silently reverting to hidden
parts. Publish the Memo and release Drafts, pricing 2026.11 and frontend together.
No schema/assembly/app deployment or business/master write was performed for
this change. Non-admin and published-tenant acceptance remain outstanding.

Local evidence: 53 focused Node contract/completion/clone/import cases, the
Drafts catalog executable, three pricing integration cases, production
build/type-check and changed-source lint passed. Fourteen mocked browser cases
passed, including EN/FR at 320px/1366px, manual completion and saved-source
evidence, both selected types, full continuation, old-API rejection and existing
selling-price/manual-entry regressions. Browser checks caught and corrected a
changing accessible select name and duplicate alerts. These local checks do
not prove tenant rollout or exhaustive catalog enumeration in the published app.

### Compact review-email detail tables (Dev flow updated, ON)

In English and French, equipment, packages, labor and materials each use one four-column table with a shared header and one row per saved record. Related fields share cells so narrow screens do not need a separate column for every price or attribute. Empty lists show a single localized row. All former card fields remain, including the package cost preview; the pricing summary and other sections are unchanged.

With ten synthetic records per section, the four sections together fell from 15,004 to 2,712 px at 1366 px wide in local Chromium, and from about 25,000 to 6,200 px at 320 px wide in both languages. Thirteen local renderer/contract tests and four browser layout cases passed. On 2026-12-07 only the table rendering was patched into the already-running Dev `Send an Email Estimate` flow, preserving its live-only recipient, Cc and package-rate edits. Readback confirmed the update and that the flow is still Started (details in the Dataverse reference). No test email was sent; actual Outlook rendering is unverified.

### Review-email readability (Dev flow saved, OFF)

The AM and BD incentives were removed from both local review-email templates and from the saved Dev flow's English and French email segments and header mappings. Readback confirmed the changes and that the flow remains Stopped; no test email was sent. Incentive calculation and other outputs were not changed.

The English and French review templates now use the available message width rather than a fixed 640-pixel container. The header, blue section bands, card accents and white-on-deep-blue price tile use the app's blue palette (`#1450f5` and `#0c42d9`); principal colors are inline with table `bgcolor` fallbacks for email clients. Review-inspired cards emphasize estimate, customer, site and opportunity, with entered selling price, saved suggested price, total true cost and pricing state at the top. Customer, request, equipment, package, labor, material, costing and billing details use two-column form-style fields with labels above values instead of long inline label-value lists. Two-column cards stack at narrow widths in email clients that support the media query; table-based markup retains a two-column fallback where it is stripped. Request conditions remain separate, and guidance distinguishes package previews from saved totals and the entered price from an approval or customer quotation. Other detailed saved pricing and billing values remain; repeated summary values come from the same saved header fields, not new calculations. No UI inputs, Dataverse fields, recipients, trigger or flow behavior changed.

The supplied secondary palette is used for the four overview card backgrounds (light blue `#D2F5FF`, sand `#F3EEE6`, green `#AAE1C8`, pink `#FFCDD7`) and the yellow `#FFE141` price-card accent. These are decorative, not status or approval signals; the blue header and price tile remain primary.

The redesigned English and French templates have been saved into the existing stopped Dev flow. It selects the saved proposal language and executes only that language's email segments and repeated-row templates. This removes unused rendering work, but actual run time has not been measured. The supplied KONE logo image is not included: no hosted URL or inline-image delivery method was selected, so the existing text wordmark remains.

Generated-flow synthetic tests cover both languages, selected and skipped language branches, summary order and values, escaping and repeated rows; local browser checks exercise full-width desktop and stacked mobile cards with synthetic long text. Readback verified the saved definition and stopped state. These checks do not prove Outlook/mobile mail-client rendering, flow run time or live delivery. A safe end-to-end flow test and production routing remain outstanding.

### Material selling-price save verification (local source; publication unconfirmed)

The client previously matched every returned material selling price by the client row ID. Drafts source assigns a new server ID to new material rows, so a correctly saved override could trigger the reported "server did not retain selling prices" error. Existing saved rows still require their own ID and exact price; new rows are checked one-to-one against returned catalog, package, equipment, quantity, type and markup with the exact override. Matching indistinguishable duplicate new rows verifies the multiset of prices, not an individual identity. Dropped or changed overrides remain errors, and the message now asks for administrator investigation rather than assuming a plugin deployment is the remedy. Save and Calculate share this verification. This does not establish whether the reported live draft actually retained its prices or whether deployed pricing uses them.

The interrupted Dev frontend push has no running push process. Read-only app metadata reports app version `2026-11-12T06:11:08Z` and last publish `2026-11-12T06:14:07Z`, but does not identify its source assets; the interrupted push's outcome and the CSTM publication state remain unconfirmed. The subsequent selling-price fix is local source only and has not been published. The affected user's on-screen edits were not reloaded or modified. A safe, authorized live Save/Load/Calculate acceptance and independent verification of both deployed assemblies are still needed.

Local unit cases cover new/server IDs, reordered and duplicate rows, existing IDs, changed/dropped prices and assignment mismatches. Mocked browser cases cover retained, dropped and changed responses, preservation of displayed edits on error, subsequent saves and Calculate; these are not tenant evidence. Build and lint passed.

### CSTM equipment selection and catalog availability (source / Dev schema)

The local frontend removes the package-level "Customize equipment" selector for CSTM and states that CSTM applies to all selected equipment; standard packages keep their selector. Existing per-equipment cards and labor/material assignments remain. When an editable saved CSTM has an explicit subset, opening it expands the local selection, marks the draft unsaved and shows a bilingual instruction to save and recalculate. Opening alone does not write the record. Submitted or export-locked records retain their historical assignments; no data migration is performed. Saving an expanded draft uses the existing all-equipment contract. Whether this behavior reached the published app remains unconfirmed.

The Dev catalog-unavailable error was traced to the missing optional material selling-price schema prerequisite, not a confirmed issue with every catalog request. The column has now been created and published in Dev, and the deployed `partcapabilities` operation returned available for all three markets. This supersedes older statements below that the Dev column is absent. Live catalog search, saving a material line, other users' permissions and end-to-end recalculation remain unverified.

Local evidence: 200 Node unit cases, the build and lint passed; five mocked browser cases passed for bilingual CSTM selection, legacy subset reload/save and standard assignment retention/outdated-backend detection. These do not prove tenant behavior, locked historical record handling in the published app, or exhaustive coverage of every feature. Frontend publication status and business-user acceptance remain unresolved.

### Submitted-estimate HTML review email (Dev definition saved, OFF)

The existing solution flow `Send an Email Estimate` (`dcae3756-54d7-f111-a05d-00224809bc74`) now prepares the full `email.html` / `email.fr.html` review message after an existing estimate is updated to Submitted. Submit updates `re_estimatestatus`; creating an ordinary draft is not the event. The definition is saved in BLA- America CNO Dev but deliberately **Stopped**, addressed only to the requesting user's selected test mailbox through flow configuration. Central Tendering production routing and actual delivery remain pending. No attachments, workbook generation, approval decision, app publication or backend deployment were added.

`automation/build-estimate-email-flow.mjs` compiles all 111 matching bilingual tokens, repeats every saved equipment/package/labor/material row, escapes dynamic text and preserves multiline content. French follows saved Proposal Language, with bilingual lookup/choice labels (published English fallback when a French choice label is absent), package French fallback and intentional-clear flags. Header saved costs/prices/CMII remain authoritative; package cards are component-based previews, not extra totals. Account numbers remain strings with leading zeros; zero rates remain zero; absent results are explicitly unavailable. Billing uses integer-cent down payments and the remainder, and custom plans say to consult notes. The final identity heading is Estimator / salesperson: the saved salesperson is not asserted to be the principal who clicked Submit.

No new UI-only or persisted fields were introduced. Existing Account/Contact, site and request inputs, exact equipment assignments, snapshot texts, labor rates/costs, material precision/VK13/effective selling price, pricing metadata and billing/partner notes are mapped to existing Dataverse fields. The optional material `re_sellingprice` column was absent in live metadata; all-column retrieval permits its future value without selecting a missing column, while the current email falls back to saved VK13. This does not deploy the missing override schema or the pending 2026.10 rate fix, and it does not repair previously calculated totals.

Nine local synthetic renderer/contract cases passed, covering EN/FR, all 111 tokens, HTML/multiline escaping, exact identifiers, six labor combinations, 25 material rows without truncation, package cost isolation, billing cents, missing-data rejection, expression syntax/length, globally unique action names and stored solution aliases. Offline FlowAgent validation and both Connected reference checks passed. Live save initially exposed duplicate nested names missed offline; unique-name enforcement was added. Generic writer connection-format failures required the existing solution clientdata format; the successful ETag-conditional definition/binding update preserved the owner and solution membership, and readback confirmed Stopped. This is definition deployment, not a successful triggered run or Outlook rendering/delivery test. Large-message client clipping and possible duplicate delivery on resubmission/ambiguous send outcomes remain acceptance risks; Outlook automatic send retries are disabled, not an exactly-once guarantee.

### Editable existing Additional Details tax/freight (historical 2026.10 source; superseded by pricing 2026.14)

The existing Use tax (%) and Freight (%) controls in Additional Details are editable for standard estimates; no new controls or columns are added. New standard requests still start at 5% and 14%. Entered values, including zero, remain in the draft payload and survive Save/Load instead of being forced back to defaults. Existing 0-100% validation, required-field handling and review/submission/access locks remain. Help text explains that these rates apply to additional costs, not the standard package subtotal: standard package previews retain fixed 5% tax and 14% freight. Additional labor is not taxed; additional material and miscellaneous amounts use the edited rates. Total estimate cost/pricing can therefore change while the standard package subtotal does not.

CSTM behavior is unchanged: its existing shared rates still apply to custom package/material costs as well as additions. This change does not introduce independent CSTM/additional rates. The existing material-editor controls remain synchronized. Backend Drafts and pricing 2026.10 plus frontend publication are needed; older backend versions overwrite/ignore standard-estimate edits. No deployment, tenant writes or live acceptance were performed.

Local evidence: production build/type-check and changed-source lint passed; 28 preview/contract tests and 58 pricing-engine/integration cases passed. Six focused mocked browser cases passed across EN/FR standard-package displays and 320px/1366px editable/reload flows. With 8% tax/20% freight, the browser package subtotal remained 259.50 while the combined preview became 378.70; Save/reopen retained both rates. Initial browser input automation appended digits during focus formatting; explicitly focusing before filling corrected the test interaction. These are local/synthetic checks, not tenant acceptance.

### Central Tendering HTML email design (initial template evidence)

`email.html` (English) and `email.fr.html` (French) provide the full internal review email design: customer/Account/Contact/location, opportunity, branch/market/province, request choices, equipment, packages/scopes/assignments/cost previews, individual labor role/time/hour/rate/cost lines, materials including catalog VK13/effective selling price/markup, cost/pricing inputs, all saved PricingSummary monetary/CMII outputs and calculation metadata, entered selling price, billing/payment details, partners, margin/CTT notes and estimator details. Source coverage is based on `RequestFields`, the draft contract, `PackageCostDetails` and the pricing contract. Inline styles, presentation tables, a 640px Outlook conditional wrapper and fluid mobile cards avoid congested wide tables. There are no external images, scripts, attachments or approval buttons. This contains internal costing/margins and must not be sent as a customer quotation or approval confirmation.

Both variants share named text placeholders. HTML comments delimit repeat blocks for every equipment/package/labor/material row; one example block of each is present in the static design. The integration above repeats all rows, covers all six labor role/time combinations, keeps exact identifiers, resolves choice labels and localized package text, and shows explicit empty/not-applicable/unavailable states. Tokens remain design inputs, compiled into Power Automate expressions by the generator. Dynamic text is escaped before multiline conversion; internal recipients are configured outside the templates. Saved results are distinguished from package previews; tax/freight must not be counted twice, subcontractor cost is captured only, and total selling price is the entered quote price. Do not send the unresolved static design. No recipient addresses or business records are embedded. Complete messages can become long; actual mail-client clipping/size limits and multi-row Outlook rendering still need acceptance.

The initial template-only change introduced no navigation, submission/export lifecycle, schema, persistence or approval-state changes. Existing workbook/export functionality is not removed or replaced. Local Chromium checks passed for both variants at 320px and 1366px, including synthetic long text without page overflow, three equipment/package/material blocks and six labor rows, all 111 matching bilingual placeholders, required request/pricing field coverage and no scripts/external resources. Browser preview and email-client acceptance are separate: actual Outlook/mobile email rendering and delivery remain pending. No email was sent or app published; the later stopped-flow integration above supersedes the earlier template-only delivery status.
### Supervisor label (local source)

The optional `re_supervisor` input label is now “Supervisor's Name / ID” in
English and “Nom / ID du superviseur” in French. Its optional behavior, 100-
character limit, persistence mapping and API remain unchanged. Source only; no
publication or tenant verification.

### Stated rate cost label (local source)

The `re_statedlaborrate` input label is now “Stated rate cost” in English and
“Coût du taux indiqué” in French. Its optional numeric validation, persistence
mapping, calculation semantics and field key are unchanged. Display-only source
change; no publication or tenant verification.

### National Account dropdown options (local source)

The National Account dropdown displays only Yes and No; the published
`Unknown` option is filtered from this field’s UI. The underlying Dataverse
choice and saved values are unchanged. A focused choice test verifies both
options and confirms other fields using the same choice set retain their full
option list. Local source only; not published or tenant-verified.

### Opportunity Name placeholder (local source)

The Opportunity Name input shows a localized example placeholder in English
and French. The placeholder is not a value or default; the field remains empty
for new requests and retains the existing required validation and 100-character
limit. An E2E assertion was added, but browser execution is unavailable locally
because Playwright is not installed. No publication or live UI verification.

### Customer phone input validation (local source)

The editable manual phone field accepts digits with an optional leading `+`,
spaces, parentheses, hyphens and periods. Alphabetic characters, punctuation-only
values and whitespace-only values show a localized inline error and block Next,
Save, Submit and Calculate. Blank remains valid because phone is optional.
Linked Contact phone values remain source-authoritative and read-only; they are
not rewritten by this validation. The error appears while invalid text is being
typed, before any action is attempted. The message is a block element between the
label and the input (`.field-label > .field-error` in `App.css`); previously it
was inline with the label and wrapped over the input in the customer section.

Seven focused phone/request unit tests and the backend fake-pipeline phone
selector passed. An EN/FR browser regression was added but could not run because
Playwright is not installed locally. Changes are source-only, not published or
tenant-verified.

### Whitespace-only required text validation (local source)

Opportunity Name, customer name and customer email now show a dedicated
localized error when the entered value contains only whitespace. Save, Submit
and step navigation continue to reject these values before any write. Empty
values retain the existing required/invalid-email messages; meaningful text,
optional blanks and numeric fields are unchanged. The backend already rejects
whitespace-only required values.

Six focused unit tests pass for EN/FR messages and whitespace variants. An EN/FR
browser regression asserts the visible error and no draft call, but could not be
run locally because Playwright is not installed and installation was not
authorized. No publication or live tenant verification occurred.

### Market switching clears current request data (local source)

MKO, CKE and CKQ remain selectable while the market control is idle, including
when a saved draft is open. Changing market in the estimator workspace asks for
confirmation when the current request is saved or has entered data. Confirming
discards the active workspace state and starts a fresh unsaved request in the
selected market; canceling preserves it. This clears branch, customer,
location, equipment, packages, custom lines, request fields, pricing inputs,
and the active saved-draft identity from the workspace. It does not update or
delete the previous Dataverse estimate. Branch remains locked on a saved draft
until the user changes market to start a new request.

The E2E regression covers clearing and cycling through all three choices, but
could not run locally because Playwright is not installed and installation was
not authorized. Node syntax validation and editor diagnostics passed; ESLint
could not run because it is not installed locally and package installation was
not authorized. This is local source only; no frontend publication or tenant
UI verification occurred.

### Competing Bids choices (local source)

The Competing Bids dropdown no longer offers the published `Unknown` choice
(value `126110003`). `None`, `Known` and `Suspected` remain selectable. This is
a display-only filter: Dataverse choice metadata and previously saved values
are not rewritten; an existing `Unknown` value remains detectable as a saved
value until the user selects another option.

The focused draft-choice suite passed all eight tests, including a regression
that verifies only Competing Bids is filtered and source choice data remains
unchanged. No schema, API, backend validation, permissions, tenant data or
published frontend changed. This is local source only; deployment and live UI
verification remain pending.
### Unlisted KONE material entry (local source, not deployed)

Material Breakdown shows a highlighted, non-interactive banner below Part # for confirmed unlisted KONE rows and for Non-KONE rows with a part number but no catalog selection. The banner uses the Equipment selector’s icon-and-label layout, shows the part number, and links the localized status to the input. It does not change validation, catalog lookup, saving, or pricing. This styling change is local and not deployed.

The local build and lint passed, along with seven focused browser tests covering the two unlisted states and existing catalog and save workflows.

Non-KONE rows without a catalog selection show localized guidance below Part # only while the part number is blank. Once an unlisted number is entered, the card replaces the guidance; clearing the number restores it. The input describes the visible guidance or card, not both. Catalog selection, manual entry and validation are unchanged. This UI change is local and not deployed.

Non-KONE searches that finish without an exact match offer **Add as unlisted Non-KONE part** in the same position as the KONE action. Choosing it closes the picker and shows the card without changing the row's data or validation rules. The existing manual-entry path still works without the catalog. This UI change is local and not deployed.

The KONE guidance below Part # now tells users to select a catalog part from the list or enter an unlisted KONE part if there is no exact match, and to provide the required details. The existing message area, display conditions and validation are unchanged. This copy update is local and not deployed.

In Material Breakdown, select KONE and search by part number. After a successful search with no exact match (including remaining pages), **Add as unlisted KONE part** enables manual description, whole quantity and positive Unit Cost in estimate currency. Unit Sell Price is optional; blank displays zero and is not used as an override. Vendor remains optional. MD04 and VK13 show Not applicable. Unit Sell Price is before the fixed 10% markup when entered. The confirmed part number stays fixed until the user returns to catalog search. Catalog errors do not enable the action, and legacy package/aggregate KONE pricing cannot coexist with itemized KONE. Existing Non-KONE entry and Excel upload rules are unchanged. See the [plugin reference](./plugin.md) for calculation/persistence and [Dataverse reference](./dataverse.md) for rollout.

Local checks: production build and focused lint/unit tests passed. Mocked English and French browser tests verified the exact-match guard, required-field feedback and Save; the catalog outage, lookup retry and both Excel imports passed regression checks. Live tenant acceptance remains pending.

### Separate catalog and editable estimate amounts (historical; superseded by 2026.16 above)

The Material Breakdown now shows read-only **MD04 Unit Cost** and **VK13 Unit Price** separately from editable **Unit Cost** and **Unit Sell Price** for catalog-matched rows. Catalog columns use the frozen catalog amounts in estimate currency; the existing source-details panel shows the raw source amounts and currency. Unit Cost prefills from catalog data. Unit Sell Price displays zero unless an explicit positive estimate override is present; the catalog VK13 remains separate and read-only. The app highlights invalid entered values and verifies saved overrides in the response. Older catalog lines without source-detail snapshots must be reselected before editing Unit Cost. Unlisted Non-KONE and legacy package-priced KONE are unchanged. This source update is not deployed; see the [plugin reference](./plugin.md) for the persistence contract.

The Materials Excel template adds optional **Unit Sell Price** after **Unit Cost**. For KONE catalog rows, either amount may be blank for the Dataverse default or entered as a positive override in estimate currency (maximum 1000000000, up to ten decimal places). The seven-column format is still accepted, including zero as a KONE cost placeholder when **Unit Sell Price** is absent. A KONE cost override requires catalog details. Non-KONE rows still import as manual materials and require a positive cost with up to two decimals; leave **Unit Sell Price** blank. MD04 and VK13 are not upload columns by design (read-only Dataverse catalog values; files containing them are rejected as unexpected columns). The template's Instructions sheet (English) and the upload panel's rules text (English and French) now say so explicitly. Local source change only; not deployed. Upload validates the entire file before replacing this package’s lines on confirmation; it does not save the draft. Labor Excel is unchanged.

The Materials template adds an optional **Unlisted Part** column (Yes/No dropdown) after **Unit Sell Price**; the seven- and eight-column formats are still accepted and blank behaves as before. **Yes** matches the grid's "Add as unlisted part" action. KONE + Yes skips the catalog lookup and imports a manual KONE line (fixed 10% markup, no catalog link) that requires Material Description and a positive **Unit Cost**; Unit Sell Price is optional. Non-KONE rows are always manual, so Yes or blank is accepted and **No** is rejected. Blank/zero Unit Sell Price means no override; a positive entered value is retained. Any other value is rejected, and KONE rows with No or blank still require a catalog match. Not deployed or tenant-verified.

Local browser checks cover both languages at phone and desktop widths, reopening saved overrides without changing the displayed catalog amounts, missing catalog values, Excel imports, and Save responses that omit or change submitted amounts.
Bulk Excel checks verify legacy workbook parsing, rejection of invalid amounts without replacing rows, and saving two rows for the same catalog part with independent defaults and overrides in English and French mocked flows.

Editing **Unit Cost** or **Unit Sell Price** in Material Breakdown shows localized inline feedback for invalid amounts. Unit Cost still rejects zero/negative/cleared values. Unit Sell Price accepts blank/zero as no override and rejects negative, nonfinite or out-of-range positive values. Positive overrides save successfully. This frontend change is local and not deployed.

#### Earlier selling-price rollout (historical)

The material grid now adds read-only VK13 Unit Price and editable Selling Price columns after Unit Cost (nine columns total, superseding the seven-column layout below). A catalog line with a positive VK13 snapshot displays Selling Price defaulting to that saved price. Users can change it without changing VK13, unit cost or the Spare Parts master. Both KONE and Non-KONE catalog parts are included, as explicitly approved; manual and package-priced rows show Not applicable. Values must be positive, at most 1000000000, with up to ten decimal places; invalid values block Save with localized feedback. Inputs honor existing edit/Review locks, and mobile scrolling stays inside the grid. Existing material cost totals remain cost-based.

Draft material `sellingPrice` is an optional estimate-only override; null/omitted defaults visually to `unitPrice`. Choosing another part/type resets the override to its new catalog default. Explicit overrides survive Save/Load, clone and catalog refresh; users can enter the displayed VK13 value to reset the effective selling amount. A backend dropping a submitted override raises an explicit retention error while preserving local edits. Imports retain their existing seven-column template and default new catalog rows to VK13; no new spreadsheet selling input is introduced.

Server pricing uses the effective selling price for itemized KONE with the existing fixed markup. Pricing 2026.13 supersedes the earlier catalog-selling treatment for Non-KONE: all explicit or classified CSTM Non-KONE landed cost is repriced at `1-max(MATERIAL_MARGIN_FLOOR,recommended CMII)`, including manual Non-KONE. The Non-KONE `re_sellingprice` remains visible/persisted source data for the line but does not replace its cost-based contribution. This affects suggested pricing, not true cost or the user-entered estimate Sell Price; actual CMII still uses that quote value. No tenant publication or live calculation acceptance is claimed.

Local evidence: build/type-check and changed-source/test lint passed; 45 selected material/contract/clone/workbook-source cases passed across the focused runs; six mocked browser cases passed across EN/FR at 320px/1366px and imports, verifying default price, editable override, unchanged VK13/cost, submitted Save values and page-width containment. Relevant backend formula/persistence/frozen-export evidence is recorded in the plugin reference. These are local/synthetic checks, not production acceptance.

### Latest Dev publication and optional-location backend alignment

After the user reported Calculate rejecting a blank Functional Location Description, the user approved the full latest backend deployment. The selected Dev environment now has the latest Drafts/pricing assemblies, both French-clear markers, the material-equipment lookup, and optional Location Description metadata. The updated backend accepts blank location, keeps its 300-character limit, and retains required email. Existing API dispatch and UI behavior are unchanged by this deployment itself; earlier source changes are now published.

The current frontend build was successfully pushed to existing Code App `57cf4aaa-7af2-4a3d-9a44-ef067d0b44d1` in solution `RepairEstimatorApp`; built entry is `index-Du74UYJS.js`. No sharing/permissions change or new app was requested. A fresh browser verification attempt was blocked by the Microsoft sign-in redirect, so served bundle identity and the user's actual Calculate outcome are not claimed verified. Reload the draft in a freshly refreshed app before retrying after the previous error. No draft was overwritten for acceptance testing.

Production build passed; 31 focused contract/matrix/workbook-source tests passed. Twelve focused backend cases and two intentionally rejected, nonpersisting live location probes are documented in the plugin/Dataverse references. Existing workbook scripts are not published by the app push; Office Script rollout and non-admin end-to-end acceptance remain pending, with export automation left disabled. This supersedes older local-only statuses for the published frontend/backend/schema, not the remaining export/browser acceptance gaps.

### Catalog KM-prefix classification data correction (2026-11-10)

The selected Dev catalog was corrected so Part Numbers beginning with KM (case-insensitive, without rewriting identifiers) belong to KONE; all other nonblank numbers belong to Non-KONE. Final full-catalog tenant readback verified 9,104 KONE and 28,357 Non-KONE records with zero classification mismatches. Existing type-filtered catalog searches use those corrected master values on subsequent requests; this is a catalog data update, not automatic type guessing from text in the editor. Existing estimate material snapshots, entered fields, default row type and KONE/manual pricing safeguards remain unchanged. No frontend code or bundle deployment is part of this correction. A fresh lookup/reload may be needed to discard already-loaded search results. Full live correction evidence is recorded in the Dataverse reference; published-app browser acceptance remains unverified.

### Always-editable screenshot-layout cost grids (local source, not deployed)

Expand/Collapse controls, summary/detail rows and cost-line paging have been removed. The labor table now matches the supplied column structure: Equipment, Mechanic (ST/DT), Helper (ST/DT), Adjuster (ST/DT), Total Cost, followed by a totals row. All six hours cells are directly editable; total cost is read-only, using saved line rates or unique available Branch role/time rates, with each line rounded to cents as in Draft Save. Missing rates show Unavailable rather than a fabricated zero. ST/DT remain localized through surrounding labels/help.

The material table has exactly seven columns in order: Equipment Number, Material Description, Vendor Name, Part Mfg, Part #, Quantity, Unit Cost. Inputs remain visible within cells; there is no separate row expansion or extra action/package/total column. Remove actions and the package selector (when reviewing more than one package) sit in the equipment cell. Catalog lookup stays in Part #, manufacturer/type in Part Mfg, and required KONE markup/read-only selling-price information remains in Unit Cost. Catalog-owned description/cost/vendor are not manually overwritten; manual Non-KONE fields remain editable. Existing Excel panels/templates, replace confirmation, package text, optional vendor, numeric/text validation, pricing safeguards and Save locks remain.

`laborGridRows` combines distinct role/time snapshots for the same package and exact equipment number into a six-cell UI row; duplicate role/time entries remain separate so saved IDs/rates are not overwritten or silently combined. Editing a populated cell retains its line ID/rate; a new positive cell creates only that role/time snapshot. Clearing a cell removes that snapshot if other hours remain; an entirely cleared row retains one visible zero-hour placeholder and must be completed or explicitly removed before Save. Reassigning/removing a matrix row affects all its underlying cells, never another package. No API payload shape, backend formula, persisted field or new schema is introduced by this UI change. English headers match the images; French headers use existing localization conventions.

All rows are rendered within horizontally scrollable table regions, preserving usable cell widths on mobile rather than compressing seven/eight columns into narrow fields. The scroll regions also contain positioned accessible labels; otherwise hidden labels in offscreen columns can enlarge the page on mobile. Local evidence: production build/type-check and changed-source/test lint passed; 60 selected unit/contract/parser/clone/documentation tests passed, including six new matrix cases. Twenty focused mocked browser cases passed across EN/FR, desktop/mobile and light/dark, covering catalog/manual/KONE safeguards, exact column groups/order, no Expand/Collapse controls, imported six-cell grouping, sequential decimal typing without focus loss, row/grand totals, Save/Review/reopen, package isolation and more than ten rows. Four catalog-material cases passed after the final label styling. The final French mobile import recheck exposed page overflow from positioned labels; containing them in the scroll regions fixed it, and both enhanced EN/FR import cases then passed, including Review page-width assertions. Screenshots were inspected; offscreen columns require horizontal scrolling by design. No deployment, tenant writes or live app verification; previously documented import lookup/coordinated-deployment prerequisites still apply.

### CSTM material/labor section layout (2026-11-18, local source)

Expected and implemented order: Material Breakdown, Import Materials from Excel, Labor Hours Breakdown, Import Labor from Excel. Each Add material/Add labor control stays inside its matching breakdown; its Excel panel follows that breakdown. English import headings use the requested title case; French copy remains localized. Only component grouping/order and heading presentation changed. Existing scrollable cost grids and stacked import panels remain responsive. Validation requirements, calculations, import parsing/replacement, API payloads, and persistence are unchanged; affected Dataverse tables/columns: none.

Local evidence: production build/type-check, ESLint, and all 219 unit tests passed. A focused source regression test passed, plus four mocked Playwright cases verified order, adjacent import panels, nested add controls, and no page-width overflow at 320px and 1366px in English and French. The shared Power Apps page could not verify access during this session; no tenant data was read or changed. Deployment and published-app behavior remain unverified.

### CSTM validation feedback (2026-11-18, local source)

The existing CSTM validation already rejects missing material descriptions and invalid/unassigned CSTM package IDs. After a user attempts to continue or calculate a preview, a blank Material Description is marked `aria-invalid`, gets the existing red invalid-field outline and a field-specific message; an unassigned CSTM package selector is similarly identified when that selector is shown. The duplicate copy of the aggregate CSTM validation message is suppressed. A blank Equipment Number is intentionally valid: “Shared Across Package” means the line is allocated across the package, and helper text now clarifies this rather than marking it invalid or making it required.

No business validation rule, calculation, persistence or Dataverse mapping changed; affected tables/columns: none. Local evidence: build/type-check, ESLint and all 219 unit tests passed; ten mocked Playwright cases passed at 320px/1366px in English/French, covering section order, description highlighting/clearing, optional package-shared equipment, and existing Excel import flows. No tenant data was accessed or changed; deployment and published-app behavior remain unverified.

### Estimate labor time in the CSTM editor (local source, not deployed)

A reference clone without copied custom costs can leave the estimate's Labor time category blank. Previously the CSTM editor hid that field, and Calculate and return to packages could report a missing/ambiguous labor rate even with valid branch data. The CSTM editor exposes the existing estimate-level selector separately from line-level ST/DT hours. Calculate marks and focuses the required field if blank; it does not assume Straight Time or bypass rate validation. No Dataverse schema, mapping, pricing formula, or persistence changed.

Read-only inspection of the local preview's live Dataverse connection confirmed six valid role/time rates for the reported branch. The mocked clone regression covers an empty category, field feedback, and successful return to packages after selection without saving the clone. The affected live draft was not changed and the fix was not deployed.

### Equipment-specific CSTM Excel imports (local source, not deployed)

Each open CSTM package now has separate labor and material Excel panels, matching the equipment-import layout: Download Excel template, Upload Excel file, format/rules and explicit feedback. Material Breakdown appears first, followed by Import Materials from Excel; Labor Hours Breakdown follows, then Import Labor from Excel. Add controls are inside the corresponding breakdowns. Templates have a blank entry sheet plus an Instructions sheet with synthetic examples and the package's eligible equipment numbers. Labor columns are Equipment Number, Mechanic ST, Mechanic DT, Helper ST, Helper DT, Adjuster ST, Adjuster DT; positive cells expand into individual role/time rows, blanks/zeros are skipped. Material columns are Equipment Number, Material Description, Vendor Name, Part Mfg, Part #, Quantity, Unit Cost. The template headers remain English in either UI language; notices, errors and confirmation are EN/FR.

Uploads replace only the currently open package's corresponding line type after confirmation. Other packages and the other line type are preserved. Invalid files, cancel, unavailable/ambiguous KONE catalog matches or changed draft state leave existing lines untouched. Files must be .xlsx, at most 5 MB, with one data sheet (Instructions is ignored). Headers, plain scalar cells, exact selected-package equipment identifiers including zeros, expanded labor counts, text/numeric bounds, full UTF-8 request size and create/update/delete operation budget are checked before replacement; formulas, dates, links and errors are rejected. Labor hours: positive, at most 100000 with two decimals; material quantity: whole 1..100000; manual unit cost: positive, at most 1000000000 with two decimals; description/optional vendor/part limits: 2000/100/100. Equipment numbers are at most 20 characters without whitespace. Vendor remains optional, matching manual entry.

Part Mfg accepts KONE or Non-KONE. Non-KONE imports are manual snapshots; KONE imports require blank/zero workbook cost and an exact unique approved catalog part. Catalog description, costs, selling price, markup and UOM are resolved before replacement and revalidated by the backend on Save; workbook prices never become trusted KONE prices. Labor rates and totals remain server-derived. Both editable grids show equipment numbers and allow reassignment or explicit clearing to package-shared scope. Equipment cards assign linked hours/costs to the exact unit and share only unassigned rows; estimate/package totals and existing KONE exceptions are unchanged. Review hides import panels and keeps equipment selectors read-only. Save checks returned equipment associations and retains edits with an explicit error if an old server drops them.

Persistence requires the existing labor equipment lookup and the new optional material equipment lookup in `backend/custom-material-equipment-schema.json`; no Equipment master writes. Full clones preserve number-based links and refresh rates/catalog prices; excluding equipment clears line links. Both export paths retain exact equipment numbers from frozen snapshots. This supersedes older equal-sharing-only/UI-only descriptions below.

Local evidence: production build/type-check and changed-source/test lint passed; 74 parser/template, contract, clone, allocation, workbook and documentation tests passed. Coverage includes explicit-zero identifiers, six-column expansion, cancellation, invalid-file nonmutation, manual and approved KONE import. Twelve focused backend cases passed, including three new equipment-link cases; six focused mocked browser cases passed (EN/FR imports, existing 320px/1366px cost carry-forward and EN/FR equipment allocation), with both import cases rechecked after final template changes. Desktop and French mobile import screenshots were inspected; panels stack without page overflow. Initial browser fixtures incorrectly assumed an already saved draft and that Save switched to Review; fixtures now use selected equipment and navigate explicitly. No tenant schema verification, data writes, deployment or published-app acceptance. Publish the optional lookup and coordinate both assemblies/frontend/Office Scripts before production use.

### Intentional location and French clears (PR #9 correction, local source)

Location initialization now belongs to the draft workspace rather than the step component. User edits and loaded/preset/clone values, including blank text, count as initialized; sole-source autofill only applies before initialization. Switching Branch or clearing/changing an existing Account resets initialization. Leaving/returning to Opportunity Details and Save/Reload must not reinsert a deliberately cleared location. Choosing the empty linked-location option explicitly clears both the selected pair and description.

CSTM French empty strings are distinct from missing translations throughout editing, Review, clone and both workbook exports. Two additive Estimate Package Boolean markers preserve clear intent when Dataverse normalizes empty text to null; missing historical translations still fall back to English. Publish `backend/custom-translation-clears-schema.json` before the updated Drafts assembly, frontend and Office Scripts.

Local evidence: production build/type-check and changed-source/test lint passed; 54 selected unit/contract/clone/workbook/documentation tests, nine backend cases and ten mocked EN/FR browser cases passed. Tests cover clearing/revisiting a sole linked location, saving/reloading that blank, clearing a selected dropdown option, French text clear/reload/restore, missing-translation fallback, cloning and both export templates. No deployment, tenant writes or production verification; existing previously cleared French nulls cannot be distinguished retrospectively and are not backfilled.

### Expandable CSTM labor/material grids (2026-11-10, superseded by direct-edit grids above)

Labor and material editors now sit inside separate labelled table grids. Summary rows show labor package/role/ST-DT/hours/saved rate and material description/vendor/part/quantity/unit cost/pre-tax-freight total. Each row has a keyboard-operable expand/collapse button with accessible expanded state; Expand all / Collapse all controls affect the relevant section. Rows initially expand for entry, newly added rows expand, and existing editors, paging, catalog/manual/KONE safeguards and removal actions remain. Collapsing does not remove values or reset editor state; Review retains disabled inputs while still allowing row expansion. Invalid native controls request expansion. Desktop uses spaced columns; narrow screens scroll only the grid horizontally and expanded editors retain container-width responsive fields. Empty sections show a short prompt rather than unused spreadsheet rows.

This is presentation only: no new equipment assignment, six-column hour matrix, pricing formula, persisted field, API/backend or Dataverse mapping changes. Saved rates remain labelled as saved, not newly calculated prices; package-priced KONE reference rows do not multiply their package amount.

Local validation: production build/type-check, changed-source/browser-test lint, three material-total tests and five documentation checks passed. Six distinct mocked browser cases passed, covering desktop/mobile cost carry-forward and EN/FR/light/dark mobile mixed-package entry, keyboard row toggling, bulk collapse/expand, retained inputs, Save/Review/reopen and unchanged custom-name retention errors. The two desktop/mobile cases also passed a screenshot recheck; expanded mobile and collapsed desktop screenshots were visually inspected for spacing and grid-only scrolling. The existing ExcelJS chunk-size warning remains. No tenant acceptance, push or deployment; local source only.

### Estimate-only CSTM name and scope (2026-11-10, local source)

The Custom costs editor now includes Custom package name (500 characters) and multiline Custom scope of work (10,000 characters), above tax/freight and labor/material lines. Each selected CSTM package has its own text; editing uses the current UI language's existing name/scope snapshot without trimming away spaces/newlines during typing. Review displays the same fields disabled. Save/Load and cloning preserve the customized text while pricing still uses trusted master rates/costs. These fields are optional; clearing English text returns an empty string in the draft response. Standard/T&M packages are not editable through these controls. No shared package-catalog writes occur. A server response that drops custom text produces an explicit error and retains the user's text on screen, rather than claiming successful retention.

Local validation: production build/type-check, changed-source/test lint, 38 selected contract/clone/export/documentation tests, nine focused backend cases (five CSTM snapshot/limit cases plus four optional-location regressions), and four mobile mixed-package browser cases across EN/FR/light/dark passed. Browser checks cover incremental multiline typing, Save/Review/reopen and an incompatible-server response; backend checks cover trusted CSTM-only overrides, unchanged master names, clearing and exact text limits. Earlier selected legacy custom-path backend tests remain blocked by missing Account fixture data and were not altered as part of this change. Local/fake-pipeline evidence does not prove tenant behavior. Source only, not pushed/deployed or tenant-verified; frontend and Drafts plugin must be deployed together.

### Customer details paired rows (2026-11-10, local source)

Opportunity Details now shows Account number / read-only Account name in the first two-column row, Contact name / required customer email in the second, and customer phone / optional Functional Location Description in the third. Salesperson / Building province/state also share a two-column row below Equipment type / Job type. Customer rows stack at 640px and below; Salesperson/province follows the existing opportunity-grid breakpoint of 820px. Stacked fields keep the same reading/tab order. Account/default-status messages remain full-width; linked Contact choices and help stay with Contact name, and location choices/help stay with Location Description. Existing account search, source/manual fallback, single/multiple/missing-location controls, validation, locks and values are unchanged; Salesperson stays read-only and province/state remains disabled and derived from Branch with its help/error message. No data mappings, limits, backend behavior or Dataverse schema changes.

Local validation: production build/type-check, changed-source/browser-test lint and all five documentation checks passed. All 21 selected mocked browser cases passed, including EN/FR geometry checks at 1366px and 390px, paired Salesperson/province controls, populated Contact/location dropdown/custom-entry states, manual fallback, optional-location lifecycle, mandatory email and popup dismissal. An initial geometry assertion incorrectly assumed offscreen fields had nonnegative viewport coordinates; the test now compares relative positions and passed the recheck. The existing ExcelJS chunk-size warning remains. Local source only; not pushed or deployed, with no tenant reads/writes or published UI verification.

### Optional Location Description, required email (2026-11-10, local source)

Functional Location Description no longer has a required star, HTML/accessibility required indication or blank-value navigation/Save/Calculate/Submit validation. Both the free-text input and multiple-location dropdown may remain empty; existing source autofill, selection, custom text and 300-character limit remain unchanged. Customer email remains mandatory, with its red star, required indication, inline missing/invalid-email errors and backend validation; this does not change the existing customer-free Next navigation policy.

Draft and preset validation now accept a blank location. Saving empty/whitespace text clears `re_repairestimate.re_buildingname`, and draft responses normalize absent Dataverse text to an empty string so reopening/cloning remains valid. Location is also optional in preset JSON; email remains required. Province/state and all other prerequisites remain unchanged. Earlier mandatory-location statements below describe superseded behavior.

Local validation: 14 focused mocked EN/FR browser cases passed, covering blank-location Save/Calculate/Reload/Submit, empty dropdown navigation, unchanged single/multiple/missing-location controls and mandatory-email errors. All 37 selected frontend contract/clone/export/documentation tests and 11 focused backend cases passed, including clearing a saved location, 300/301-character limits, preset validation and blank export output. Production build/type-check and changed-source/test lint passed; the existing ExcelJS chunk-size warning remains. Mocked cases do not prove published behavior.

Source only: no push, frontend/plugin deployment, tenant data/schema changes or live verification. The updated Drafts assembly and frontend must both be deployed before this behavior is available in the published app; any tenant-level required-column rules or external automation must be independently verified.

### Teammate integration (2026-11-09, local merge)

The latest `feature/optimize-equipment-pricing` changes are integrated with the local source-exact Account-number import/repair and single/multiple/missing-location controls. Both change histories and documentation are retained. The combined UI keeps free-text Opportunity Name, click-time mandatory errors, linked-Contact fallback and responsive Change Contact spacing; it also includes equipment/customer-default/saved-pricing read reuse, explicit Retry/invalidation, privacy-safe timings, Billing Plan required indication and repeated-error/dropdown focus fixes. A single or incomplete sole location still uses an input, multiple pairs use a dropdown and missing names permit free text.

Integration evidence: production build/type-check, full lint, all 162 frontend unit tests and all 100 Python automation tests passed. Across the focused browser run and isolated recheck, all 102 distinct mocked browser cases passed, including 34 required-field variants and two new EN/FR regressions combining cached defaults with incomplete-single/multiple/missing locations and manual Contacts. One existing pricing regression was updated to assert cached navigation followed by explicit Reload version-mismatch detection and Retry recovery; the old expectation of a new read on every step return no longer matches the intended caching contract. The initial browser run also hit a local dev-server connection-refused failure loading the workspace; that case passed the single-worker recheck without a production-code change. Build retains the existing large ExcelJS chunk warning.

This merge is local only: no GitHub push, frontend/plugin deployment, tenant reads/writes or new production verification is part of the integration. Mocked cases do not certify live latency, user permissions or published behavior. Earlier tenant correction and deployment evidence below remains separately scoped.

### Exact Account numbers and location control selection (2026-11-09, local source)

Location Description now uses an input for one available source value or missing data, and a dropdown only for multiple verified number/name pairs. A complete sole value autofills a blank input; an incomplete response retains warnings and requires explicit use of the linked value rather than guessing a sole default. Missing data permits a free-text description (existing 300-character limit). Multiple choices retain SAP pair identity, custom-entry support and saved/manual text preservation. No account-number padding is performed in the frontend.

The Account/Contact Excel readers now preserve source-defined leading zeros in numeric AccountNumber / Account.AccountNumber cells using explicit all-zero Excel number formats. Text is preserved exactly; General-format numbers are not arbitrarily padded. Ambiguous formats, formulas and unsafe numeric precision are rejected. This fixes a reproduced synthetic reader defect, not proof that every reported tenant mismatch came from number formatting.

Local evidence: 100 Python automation tests and 10 focused mocked EN/FR browser cases passed; frontend build/type-check, changed-source lint and Pylance syntax checks passed. The user subsequently chose the Equipment export's Account.AccountNumber matched by Account.Id as the correction authority. A complete source scan found 428,400 Equipment rows, 101,841 Account IDs and no conflicting numbers per ID. Read-only comparison scanned 441,206 tenant Accounts: 64,447 covered Accounts were already exact, 36,215 had missing source-confirmed leading zeros, and 1,179 source Accounts were absent. All 36,215 approved number corrections were applied with identity/ETag guards and individual readback. A subsequent independent full source/tenant audit found 100,662 covered Accounts exactly matching and zero remaining eligible corrections. Accounts outside source coverage were not inferred or padded. Location UI remains local source only, not published. No source-file edits, app/plugin publication or production UI verification occurred; tenant data correction is distinct from app deployment.

### Equipment-cache invalidation and overlapping failures (local source only)

The equipment cache key now resets before checking for an empty selection.
Changing Branch A to B and back to A without selecting units in B therefore
requires fresh details in A. The active detail load retains selected cached
promises before awaiting new batches, plus all newly requested promises;
evicting a failed cached request cannot turn that failure into partial success.
The existing visible error and Retry action remain available.

Five mocked browser tests passed for Branch round-trip invalidation, an older
unit failing while a newer unit loads, retry recovery, incremental/reselection
reuse, Save/Reload refresh and batches exceeding 50 units. Build/type-check,
changed-source lint and diff checks passed. Sequential batches, obsolete-effect
guards and backend behavior are unchanged. No publication or tenant writes;
local mocks do not certify deployed behavior.

### Responsive Change Contact spacing (local source only)

The selected Contact email/phone and Change Contact button use a wrapping row
with a 16px horizontal and 8px vertical gap. The button follows the actual text
width when both fit and moves below when space is insufficient. Long contact
text wraps within the available width; the button retains its touch target.
English/French labels and contact-change behavior remain unchanged. No
publication or tenant changes are included. Six mocked browser tests passed at
320/768/1366px in English/French for short/long text, minimum gaps, no page
overflow, 44px-or-larger targets and unchanged contact switching. Build/
type-check, changed-source lint and diff checks passed.

### Performance timings and Account/location reuse (local source only)

**What changed**

- Returning to the customer step reuses the current Account/Branch/market
  defaults, including an in-flight request. This avoids repeating the backend
  equipment scan and source-location metadata parsing for the same context.
- Save/Calculate/Reload, changed Account/Branch/market and Retry fetch fresh
  defaults. Clearing Account/Branch or closing the workspace discards the cache.
  Only one defaults response is retained, in component memory. Failures are
  evicted; existing visible errors, retry and stale-response guards remain.
- Browser User Timing entries cover session startup, Account/Contact search,
  customer defaults, equipment search/details, saved pricing and draft
  Save/Submit/Load/clone-source operations. Calculate uses the existing Save
  operation, so its backend duration appears as `draft-save`.

**How to measure**

In browser developer tools, clear the `repair-estimator:` measures before a
representative workflow, then inspect them in the Performance panel or console:

```js
performance.getEntriesByType('measure')
  .filter(entry => entry.name.startsWith('repair-estimator:'))
  .forEach(entry => performance.clearMeasures(entry.name))
// Perform the workflow, then inspect only data-free metrics:
console.table(performance.getEntriesByType('measure')
  .filter(entry => entry.name.startsWith('repair-estimator:'))
  .map(entry => ({
    operation: entry.name, milliseconds: entry.duration,
    outcome: entry.detail.outcome
  })))
```

Entries contain static operation names, durations and completed/failed outcomes
only: no IDs, query text, customer/equipment data, pricing, payloads or error
messages. Nothing is transmitted or persisted. Retention resets per operation
after 100 recorded entries; counts are not lifetime totals. Nested
`power-apps-request` entries count timed SDK/context promises, not raw HTTP
requests; a fulfilled SDK error envelope is completed at that layer but failed
at the validated operation layer. Use the browser Network panel for actual HTTP
counts/throttling. Session startup measures identity/access loading, not total
page paint or dashboard readiness. Operation durations exclude debounce and UI
validation; existing SDK timeouts do not cancel underlying requests.

**Evidence and limits**

Local mocked checks verify one initial defaults request, zero additional
requests on repeated step returns, and one fresh request each after Save and
Reload, in English desktop/French mobile. In-flight sharing, failed-refresh
Retry, Account isolation, ambiguous/truncated defaults and manual edits during
pending reads remain covered. Real repository adapters with mocked services
verify timing entries, SDK-call counts, scoped/escaped equipment queries and
unchanged explicit errors. Unit checks cover bounded retention, data exclusion
and preserved timeout/error behavior.

Validation: 17 focused mocked browser cases, all 162 unit tests, production
build/type-check, changed-source lint and diff checks passed.

No backend query, scan/result limit, source parser, authorization, formula or
snapshot changed. Existing 2,000-row/20-location limits and source-data gaps
remain; this does not make the first location scan cheaper. Account-search
queries remain unchanged. Local evidence is not a live latency benchmark or
permissions certification. No tenant reads/writes or app/plugin deployment
were performed for this change.

### Billing Plan required marker (local source only)

Billing Plan now displays the existing red required star in English and French,
and its choice control exposes `aria-required`. It remains required only for
Submit; saving/calculating a draft without a Billing Plan remains allowed.
This corrects the missing visual indicator, not the validation rule.
Validation and deployment evidence is recorded after local checks; no
publication or tenant writes are part of this change.

### Equipment and saved-pricing read reuse (local source only)

**What changed**

- Equipment details are reused within the open estimator workspace. Adding a
  matched unit reads only missing numbers; removing/reselecting a cached unit
  does not reread it. In-flight requests are shared. Missing batches remain
  sequential, with at most 50 numbers per request. Obsolete effects cannot
  update the UI or issue subsequent batches after their current batch finishes.
- Pricing and Review share one saved-pricing request for the current estimate
  ID, saved version and draft-read revision. Changing steps no longer rereads
  the same saved results.

**Refresh and limits**

Equipment cache resets on Branch change, Retry or application of a saved/
reloaded draft. Saved-pricing cache refreshes after Save/Calculate/Reload and
explicit Retry. Failed requests are evicted and errors remain visible. Both
caches live only in component memory and disappear when the workspace closes
or a different estimate opens. Unsaved inputs still mark saved pricing stale;
this does not introduce browser-side pricing or change saved snapshots.

Bulk equipment matching and richer detail loading remain separate reads for
new units. No timed expiry, parallel batch loading, account-search optimization
or backend calculation changes are included.

**Evidence and deployment**

26 targeted mocked browser cases passed, including incremental detail reads,
removal/reselection, Save/Reload invalidation, equipment/pricing Retry, failed
pricing navigation recovery, in-flight pricing sharing, Save/Submit and stale
update regressions, bulk lists exceeding 50 numbers and English/French
equipment/pricing display at mobile/desktop widths. Request-count checks show
one added unit reads only that unit, reselection adds zero reads and Pricing/
Review navigation retains one saved-pricing read. Local build/type-check,
changed-source lint and 24 related unit/documentation tests passed.
No published-app latency measurements, tenant writes, schema/plugin
changes or publication were performed; these mocks do not certify live speed,
permissions or production behavior.

### Linked-location and repeated-error focus corrections (2026-11-09, source only)

Required-field focus resolves enabled input/select/textarea controls by their
ID or exact error token in `aria-describedby`. Multiple linked locations use
the location dropdown, not the absent manual-input ID; loading/disabled controls
retain the focusable-error fallback and do not steal focus after user navigation.
Each accepted Save/Calculate/Submit attempt advances a UI-only counter so an
identical synchronous error on the same step focuses the operation banner again.
Required-field checks and all persistence/submission rules remain unchanged.

Eight focused mocked browser cases passed, covering English desktop/French
mobile dropdown focus on repeated Save and Next, repeated stated-rate failures,
correction/save and existing hidden-step/Billing Plan/server-error regressions.
All 34 required-field-category browser cases passed again; build/type-check,
changed-source lint and 10 validation/documentation unit tests passed.
These close variants not covered by the earlier 34-field-category checks.
No Dataverse data/schema/plugin changes or frontend publication were performed;
published-client/non-admin behavior is not verified by these local tests.

### Submission validation focus and errors (2026-11-09, local source)

Submit still requires a positive selling price and Billing Plan; no submission
or pricing rule changed. Failed required-field validation now focuses the first
invalid control after changing steps instead of subsequently focusing the step
header. If a choice is still loading, its error receives focus until the control
becomes available; user-initiated focus changes are respected. Missing Billing
Plan has a specific English/French instruction. Save and Submit operation errors
appear and receive focus beside the workspace footer, including on mobile; submit
server details are not prefixed by an unrelated deployment/permission diagnosis.
The existing reload action and server error details remain available.

Required-field coverage was then checked individually with 34 mocked browser
cases: all 17 prerequisites in English desktop and French mobile. These cover
Opportunity Name, Branch, Account, Contact name/email, location description,
equipment type, province, currency, proposal language, equipment, packages,
time category, CSTM tax/freight, selling price and Billing Plan. Each case
verifies visible error text, invalid-control/error association, focus and no
Save/Submit API call. Disabled saved-Branch/province controls focus their error
instead. This does not certify field-level highlighting for conditional
server-only business rules; those continue to use the focused operation error.

Read-only inspection of the reported CKE draft confirmed that its saved Billing
Plan is blank and its selling price is positive. It remains a draft; unsaved
browser inputs, the exact published client bundle and any later server-side
blockers were not verified. Local mocked browser tests cover required focus,
English/French, submission confirmation/success and a server rejection. Build
and lint were run locally. This change is source-only, not published or verified
in the tenant; no business record, plug-in or schema was changed.

### Freestyle names, unobscured locations and click-time validation (2026-11-09, local source)

Opportunity Name is now an initially empty, free-text 100-character field. Clearing it stays empty rather than regenerating a `Repair - ...` title; Account changes do not replace entered names. New drafts, clones and preset-created requests require their own name, while reopening retains the saved name.

When a complete defaults response has no eligible Contacts, Contact name is a plain text input with no search dropdown or repeated no-match panel. Linked/ambiguous/truncated Contact lists retain search and selection; available selected master values remain read-only and missing details remain editable estimate-only snapshots. Contact results close when focus leaves the Contact field or on Escape (without the native search-input clear action reopening them). Customer result panels now occupy normal layout space instead of covering the following Functional Location Description label/input. Missing source Location.Name still requires manual entry; this fix does not manufacture source data.

Next, Save draft and Submit are clickable with missing fields. Clicking shows localized red required/invalid-email messages beside the relevant labels, marks controls with accessible errors and focuses the first editable invalid field. Save/Submit return to the earliest step with missing data and do not call the persistence API. Messages clear as values become valid; a new draft resets attempted-validation state. Existing busy/import, access, submitted/export locking and server validation remain in force. Next retains the existing customer-free local browsing policy: step 1 checks name, Branch, location description and equipment type; step 2 checks equipment, packages and assignments. Account/Contact/email, proposal language, province/currency and cost requirements remain mandatory for Save; Submit additionally checks positive selling price and billing plan. Local previews and authoritative pricing prerequisites are unchanged.

Local evidence: build/type-check, changed-source lint and frontend unit suite passed. Across focused mocked browser runs, 33 distinct cases passed, including English/French mobile/desktop inputs, no-match blur/Escape, required messages/reset, hidden-step Save/Submit errors, manual/partial Contact Save/reopen, linked location/Contact controls, stale location responses, local browsing, clones/presets, aggregate VK13 and CSTM guards. Initial failures required preventing native Escape clearing/reopening the search and explicitly focusing the formatted numeric input before clearing it in the test; both corrected cases passed. Two later mobile cases exceeded the 60-second timeout during a concurrent build/lint run, then passed in an isolated single-worker rerun without source changes. This is local source/mock evidence only: no publication, tenant write, schema/API/plugin change or live/non-admin verification was performed for this fix. Source gaps and prior tenant/deployment evidence below remain separately scoped.

### Single-column customer controls (2026-11-07)

Customer Contact and Location Description now appear vertically in one column instead of parallel source/manual columns. Contact name uses one combobox: a uniquely eligible fetched Contact is filled directly; multiple linked Contacts are available in its dropdown, with name/email search for larger lists. If no match exists, the same field accepts an estimate-only custom name. Selected nonblank master name/email/phone values remain authoritative; missing values are editable. The separate Dataverse Contact search/manual-name inputs are removed. Manual names entered during a pending lookup are not overwritten by automatic Contact selection.

Location Description uses only one control at a time: an editable input for a complete sole default, missing data or existing/custom descriptions; a dropdown for multiple or uncertain fetched location choices, with an explicit custom-entry option. SAP numbers are supplementary text, not a second input. Saved/custom descriptions are preserved, and users can switch back to linked locations. Same-name SAP pairs remain distinct. Contact email/phone also stack vertically. Required values, lengths, Account/Branch filtering, backend persistence and master-write restrictions remain unchanged.

Validation: 16 focused mocked browser cases passed across runs (15 initially, then the corrected layout selector plus two expanded unified-field cases passed). Coverage includes English/French desktop/mobile, one/multiple/missing Contacts and locations, manual/partial Contact Save/reopen, dropdown-to-custom switching, equal-name SAP pairs, keyboard access, stale responses and manual edits during lookup. Six contract and five documentation tests, final build/type-check and changed-source lint passed. This UI-only change needs no plugin/schema deployment; it does not fill missing source records or remove truncation/eligibility guards.

PAC published the frontend into Dev `RepairEstimatorApp`; the verification tab initially showed the previous bundle, then after refresh loaded `index-D58AHTms.js`. Read-only unsaved UI verification confirmed fetched Contact name and source Location.Name in one control each, one-column layout and no duplicate manual-name/location inputs. No business Save/Submit, master writes, new plugin deployment or teammate/non-admin acceptance occurred. Existing cached tabs must refresh to use this publication.

### Account-based source Location.Name selection (2026-11-07, source correction)

Deployment update (2026-11-07, approximately 07:01 +05:30): the latest workspace frontend was published to the existing Dev app in `RepairEstimatorApp`, together with the matching signed Drafts assembly. The npm `pa app push --solution-id` reported success, but the initial verification tab still loaded the older `index-e-uRi3hk.js`; a subsequent explicit PAC publication with environment and solution name was followed by fresh-tab verification of `index-eXQteb7d.js`. This records observed results, not a proven root cause for the earlier stale bundle. Read-only Dataverse verification confirms the app is a solution component (type 300).

The published UI fetched one SAP-number/source-name option from a live MKO Account/Branch and autofilled the blank description on step 1 before Equipment selection. The deployed API's pair matched independent native source-metadata reads. No Save/Submit or business/master writes occurred. Teammates must use the published app URL, not `/a/local`/localhost; their permissions and individual cached sessions were not tested. Eight focused mocked browser cases, six contract cases, changed-source lint, documentation checks and build/type-check passed; an additional missing-source-warning browser case and exact-2,000-row backend boundary check passed. The unrelated full legacy executable harness failed in `TestChoices` because its fixture omitted the now-required Account; focused customer defaults passed. Full-suite/non-admin acceptance remains outstanding.

Location is chosen on Opportunity details before Equipment selection. The Account-master number resolves an imported Account GUID; the defaults API reads active Equipment linked to that Account and the selected Branch to recover the exact source `Location.Functional_Location_SAP_Number__c` / `Location.Name` pairs from import metadata. Location Description now uses **Location.Name**, not Equipment Description or billing address. Repeated Equipment rows deduplicate by the exact number/name pair; different SAP numbers with the same name remain separate dropdown options labelled `number - name`.

A complete sole valid location autofills only a blank description. Multiple locations require dropdown selection, which copies the source name into the existing editable 300-character description field. Existing/manual descriptions are preserved. Missing names, inconsistent source-versus-typed numbers, overlong names or incomplete reads prevent inferred autofill and show an explicit warning; malformed metadata produces a retryable API error, never a fallback to Equipment Description. Leading zeros are preserved.

At most 20 location choices are returned after paged scans of at most 2,000 matching Equipment records. Missing imports and unresolved Equipment relationships can still omit locations; this is not a complete independent location directory. The dropdown pair identity is UI-only; only the existing description snapshot is persisted. Reopened descriptions cannot identify a unique SAP location when different locations share that name. Equipment selection remains Branch-scoped and is not filtered by the chosen location in this change.

Predeployment local evidence: six customer contract tests, signed Drafts/test build and focused backend defaults cases passed, plus frontend build/type-check, changed-source lint and five documentation checks. Eight mocked browser regressions passed across English/French desktop/mobile: sole-location autofill before Equipment selection, multiple/equal-name SAP choices, manual edits, stale Account responses, incomplete/overlong results and explicit read-error retry. A fresh read-only tenant sample found source Location.Name and matching raw/typed SAP numbers in all 25 MKO Equipment rows; 24 names differed from Equipment Description. This sample confirms source availability, not every-row accuracy. No import/master write, schema or permission changes. Subsequent coordinated deployment/UI evidence is recorded above.

### Account input and Contact mapping: fresh read-only audit (2026-11-06)

Current Account lookup expects the imported Account-master number/name prefix, then explicit Account-option selection; typing a number alone does not resolve a Contact relationship. Contact parent relationships use the source Account ID mapped to its Dataverse GUID, not email or a copied Equipment account-number string. A fresh 25-Account/25-Contact sample passed 1,175 mapped-field comparisons and all parent/number/market checks. Ten live app lookup/default API cases matched direct Dataverse queries: one allowed automatic Contact selection, nine required choosing linked Contacts under the existing sole/unique-primary policy. This is read-only sample/API evidence, not every-row certification, a UI Save/Submit test or non-admin acceptance.

The private full mapping audit covers 105 source columns and separates source/payload checks, prior import-time readbacks and fresh tenant samples. It found 12,737 Equipment account-number copies differing only by leading-zero formatting; three live prefix-search samples found the intended Account with its Account-master number but not the Equipment-source variant. Existing lookup does not normalize those identifiers. Eight MKOF Equipment rows with CKE Account parents are separately flagged as invalid MKO defaults context; no automatic correction was made.

At that audit's deployed version, Account + Branch defaults fetched linked functional-location numbers and Equipment Description, not Account billing address or source Location.Name. The subsequently deployed correction above replaces that description mapping. Account selection does not automatically select Equipment: the step-2 Equipment picker remains Branch-scoped by Equipment number/name, while the defaults query is separately Account-and-Branch-scoped.

### Imported equipment detail display (2026-11-06, source correction)

Read-only checks of the three equipment rows in the reported screenshot found blank legacy `re_equipmentname`, `re_oem` and `re_equipmentage`, but populated imported `re_description`, `re_manufacturer` and integer `re_constructionyear`. The UI had queried only the legacy columns; this was not evidence that imported source details were lost.

With user approval, equipment browse/search and selected cards now show imported Description, Manufacturer and Age alongside the existing functional location. Description remains explicitly labelled, not relabelled as equipment name. Manufacturer uses the imported value, falling back to legacy OEM. An existing nonnegative legacy age is retained; otherwise age is current calendar year minus a valid positive integer construction year, including zero years for current-year construction. Missing/future/invalid years show no invented age. Existing legacy equipment names remain visible.

Matched selected equipment details are loaded read-only in bounded Branch-scoped batches, including reopened/bulk selections. Errors are explicit with retry; stale responses are ignored. These are transient display details, not manual inputs or changes to pricing inputs, saved equipment snapshots, master records or persisted financial bands. Location retains the functional-location identifier; no address/name substitution is inferred.

Validation: three display-helper tests, four bulk-planning tests and five documentation checks passed, plus build/type-check and focused lint. Seven mocked browser cases passed: English/French at desktop/mobile verify dropdown/cards, Save/reopen and unchanged financial snapshots; existing bulk and typed-list click/keyboard cases passed. PAC publication to Dev succeeded; a separate verification tab loaded `index-e-uRi3hk.js` and showed Description, Manufacturer, calculated Age and Location in both a live Equipment option and its unsaved selected card. No business Save/Submit or master write occurred. Age reflects the stored source year, not certified installation history; missing/correctness of source data remains a master-data concern.

### Dev deployment and page-placement correction (2026-11-06)

The accumulated customer fallback, CSTM equipment previews, additional-cost summary and new material defaults were published to Dev. A separate verification tab loaded `index-BVY7Cdit.js`; read-only Contact search succeeded. Pricing and Drafts signed assemblies were updated in place with hash readback and existing type identities preserved. Earlier source-only statements below describe predeployment validation, not current deployment status. No real business Save/Submit, email, financial recalculation or non-admin acceptance was performed.

Correction: the additional-details card and combined estimated total belong **only on Pricing & Margin (step 4)**. Additional Details (step 3) retains package summaries and existing input controls; step 4 derives its card from those same inputs, including after back-navigation edits and Save/reopen. Review retains its existing package/pricing summaries without this extra card. No duplicate inputs, formula or persistence changes. Four focused mocked browser cases passed across successful runs (English/French edits, native negative-input navigation guard, Save/reopen and mobile/desktop mixed-package totals); 15 cost/documentation checks and build/type-check/lint passed. PAC published the correction to Dev; a separate verification tab loaded the new `index-Cpj6WZd4.js` bundle. This is published-bundle verification, not real tenant Save/Submit acceptance.

### New CSTM material defaults (current source)

New material lines start with quantity 1 and part type KONE in both languages. Selecting a catalog part preserves the entered quantity. Users can still explicitly choose Non-KONE/manual entry. Existing saved and cloned line quantities/types are not overwritten; no price, markup, validation or calculation formula changes. Regression coverage checks the defaults for successive new lines, catalog selection, manual override and saved non-default quantities in English/French at mobile/desktop widths. Deployment and validation evidence is recorded separately below when completed.

### Additional details cost card and combined total (current source)

Pricing & Margin shows selected package cards, a **Package subtotal**, an **Additional details cost** card, then **Total estimated cost**, using values entered on Additional Details. The additional card uses the same bordered-card styling and itemizes additional labor hours, branch mechanic role/time rate, labor cost, additional material, miscellaneous, tax/freight rates and amounts, and additional subtotal. The final total adds package subtotal and additions once. Package-specific CSTM lines remain in package costs and are not repeated as additions; these are cost previews, not selling prices or CMII.

The shared additional-cost helper is also used by the local Calculate cost preview action to prevent formula drift. Blank optional additions are zero; negative/nonfinite inputs, missing/ambiguous labor rates or invalid percentages make the additional/combined preview explicitly unavailable. Existing fields and Save/reopen persistence remain unchanged. Ten cost tests, five documentation checks, production build/type-check and changed-source lint passed. Five mocked browser cases passed: English/French card ordering, breakdown, invalid-input recovery, local-preview reconciliation and Save/reopen, plus mobile/desktop mixed-package carry-forward and CSTM validation. Saved mock package snapshots differ from unsaved catalog values; combined totals correctly use the returned saved values. No frontend publication, tenant write, backend formula change or production/non-admin acceptance is claimed.

### CSTM equipment cards include entered hours and costs (current source)

The zero-hour/zero-cost cards used only predefined CSTM master values, while entered custom lines were already included in package summaries. Equipment cards now use the same validated package-total calculation and divide entered package-specific hours/labor/material/tax/freight equally across that package's assigned Equipment count. Predefined costs remain per-unit; other packages' lines and estimate-level additions are excluded. Changing hours, rates, material, tax/freight or assigned Equipment count updates the displayed shares. Custom entries are still charged once: no multiplied charges or changes to saved financial formulas.

CSTM cards label their weighted hourly cost as a blended rate because role/time categories and saved line rates may differ. Package-priced KONE amounts remain once per unit, without extra tax/freight; separately entered manual materials retain applicable tax/freight. Missing/invalid CSTM entries or rates show an explicit unavailable error instead of a misleading zero. Display amounts use existing two-decimal formatting; rounded individual shares may differ from the unrounded package total by rounding cents.

Local evidence: nine package-cost tests, three material tests and five documentation checks passed, including three/many-unit reconciliation, subsets, package isolation, saved/mixed-role rates and mixed KONE/manual materials. Seven focused browser cases passed across targeted runs: English/French CSTM hour edits and assigned-equipment shares, mobile/desktop carry-forward totals, standard cards and missing-rate recovery. Production build/type-check and changed-source lint passed. Tests use synthetic/mocked data; this is source/local evidence only, not app publication or tenant/non-admin verification. No backend/schema, master values, saved estimates or import contracts changed.

### Missing customer details: estimate-only manual fallback (current source)

This supersedes earlier mandatory-Contact/read-only-only descriptions below. An imported Account is still required. Available Contact name/email/phone values are autofetched and read-only; missing values can be entered manually (name/email 100, phone 50 characters). When no eligible Contact exists, a separate manual Contact-name field is shown alongside the optional Dataverse search. Required name and valid email remain Save/Submit gates; local review navigation remains possible without completed customer details. English and French helper text distinguishes estimate-only entry from shared master writeback.

Account/Branch changes clear old Contact/manual values. Explicit Contact changes clear manual details; delayed automatic defaults preserve entered missing fields. Save/load, clone and preset payloads retain the Account, optional Contact and estimate snapshots. The additive `contactMaster` response distinguishes available master values from manually completed fields so missing values remain editable after reopening. No Account/Contact master is created or edited. Existing submitted/permission/busy locks still apply.

Validation evidence: production build/type-check, changed-source ESLint, 30 customer-contract/clone cases, five documentation checks and 11 browser cases passed. Browser coverage includes missing/partial Contacts in English/French, save/reopen/update, invalid email, Account-change clearing and existing autofetch/stale-response behavior. Thirteen focused backend cases passed, covering Save/reload/update/submission and master-validation gates. These are local/mocked tests, not tenant acceptance. This is local source only, not a published app or deployed API. Tenant/non-admin Save/Submit acceptance remains outstanding; both the Drafts assembly and frontend need coordinated deployment. No pricing formulas or import workers changed.

### MKO master-data priority (2026-11-06)

Email/template flow work is paused in favor of all MKO master imports. User approved making valid effective refined MKOM parts available through the existing catalog and correcting existing MKO package names/scopes from the supplied source, without changing financial values or GUIDs. Catalog search/effectivity, positive per-unit KONE pricing requirements and saved-line snapshot preservation remain unchanged; zero/non-unit source records stay inactive instead of causing catalog errors. Long/missing source fields and unresolved Equipment mappings are not guessed. No frontend publication or business Save/Submit is part of this import. Source/local tests, native Dataverse readback and browser/non-admin acceptance remain distinct; completion is recorded in [dataverse.md](dataverse.md).

All 280 MKO package source texts/provenance are now verified natively with unchanged financial fields/GUIDs and unchanged CAD masters. The parts continuation checkpoint reached 12,500 newly verified rows and is paused; this is not the final catalog total. User approved exact MKO Equipment plant-to-Branch-number mapping, source SAP functional-location numbers and eight-decimal coordinates with raw originals preserved; only verified source Account parents may be linked. The completed bounded Equipment pilot created and readback-verified 64 records while preserving 186 conflicting native records unchanged. Existing account/branch Equipment filtering remains unchanged, so new valid relationships can become eligible through existing reads. Cached catalogs/saved snapshots are not automatically refreshed; published-browser/non-admin behavior remains unverified.

Subsequent remaining-data continuation supersedes the paused checkpoints above: user approved safe API continuation; parts and Equipment writers resumed while the customer writer remained active. At a later checkpoint, parts reached 14,500 verified and Equipment reached 3,425 verified with 1,075 native conflicts preserved. The attempted dataflow source connection was blocked by a popup error and its unpublished wizard was cancelled before parts resumed; there is no parallel dataflow refresh. These are master-data readback results, not frontend publication, automatic snapshot refresh or complete source import. Exact Branch-name/SFDC labor comparison found 1,308 existing rate amounts agreeing at cent precision; no rates or UI pricing logic were changed. See [dataverse.md](dataverse.md) for unresolved contexts and evidence limits.

The generated import checklist now incorporates current MKO reports and full package completion evidence instead of fixed "not imported" parts text and an Equipment-only historical checkpoint. It explicitly separates source candidates, quarantines, native conflicts and incomplete runtime acceptance. A temporary private refresher keeps reporting current while cached import writers continue; brief stale intervals between refreshes are possible. This is reporting-only: no frontend controls, calculation/display behavior, access, saved snapshots or publication change. See [dataverse.md](dataverse.md) for report inputs and verification limits.

Account/Contact import scheduling now supports concurrent per-dataset batches under one exclusive orchestrator; Contact linkage still requires exact source parents already verified. This is master-data ingestion only: no changed Account/Contact selector behavior, auto-save, permission, formatting, pricing or frontend publication. Preflight/reconciliation and measured native readback remain separate from local tests; see [dataverse.md](dataverse.md).

### New internal-submission PDF template source (2026-11-06)

The separate [v2 workbook generator](../automation/build-submission-template.cjs) and [FillSubmission Office Script](../automation/office-scripts/FillSubmission.ts) implement a new Letter-portrait summary inspired by the supplied layout, not a modification of the legacy v1 templates. Summary includes customer/Account, opportunity, location, packages, scope, saved costs, selling/suggested prices, CMII, incentives, billing plan and CTT notes. A Details continuation preserves every supplied non-null payload field, equipment, package assignment, scope and custom labor/material/cost row. Long summary fields explicitly refer to Details instead of silently clipping; absent optional amounts remain blank. The artifact is an internal submission, not a customer proposal. It contains no sample business/contact records.

The script consumes saved values only, uses ISO currency supplied by the flow, formats fractional CMII as percent and variance as percentage points, and never calculates workbook prices. It refuses unavailable/missing pricing, duplicate rows/keys, missing anchors, previously filled templates and invalid payloads. Scope and notes continuation is UTF-16 safe; formula-like strings are escaped. Local new/legacy export and documentation tests and the standalone strict script type-check passed. Isolated desktop Excel PDF rendering of blank/synthetic workbooks is local evidence only; SharePoint upload, Office Scripts connector execution, cloud PDF conversion, flow mapping and email delivery are not deployed/verified. No frontend UI, Save/Submit or pricing behavior was changed by this template addition.

### Finance calculation audit and configuration errors (2026-11-06)

The source pricing engine now rejects ambiguous matrix/redundancy rules and duplicate incentive thresholds rather than choosing a row by retrieval order. Submission errors for the three new `RE-117` keys have English/French administrator-remediation messages while retaining original diagnostics. Draft pricing failures retain the existing unavailable state and cleared outputs; the UI must not substitute a local preview or stale saved totals. No frontend pricing formula, input default or automatic Save changed. Local engine version is `2026.8`; this change is not published/deployed by the audit.

The independent mixed-cost decimal fixture and mocked Draft recovery/submission tests are local evidence. Read-only Dev inspection separately found no current ambiguity in the three audited effective configuration tables and reconciled five cost/hour fields for one existing standard CAD sample on deployed `2026.7`. This is not all-request, CSTM, currency-conversion, workbook-parity or non-admin certification. The displayed captured-only subcontractor field remains excluded from authoritative totals pending any separately approved rule change.

### Multiple linked Contact availability (2026-11-05)

Read-only diagnosis confirmed that a reported single Account has two source Contacts, not two person-name Account records. One Contact was missing from the incomplete import. A scoped exact-source import corrected that missing record; native-table reads and the published defaults API now return two eligible Contacts with neither marked primary and no truncation. The existing Account selector therefore shows both Contact choices without guessing, and the selected person's details populate email/phone. Existing saved Contact choices are preserved; use Change Contact to select another linked person. No frontend or server behavior change, auto-save, contact merging or master writeback. Full Contact import remains incomplete; live UI rendering is not claimed by native/API verification alone.

### Pricing conflict resolution for itemized KONE / aggregate VK13 (2026-11-05)

The reported missing overview was a failed Save/Calculate: the server rejected simultaneous itemized KONE material and positive legacy aggregate VK13. Pricing cards require successful saved calculation and are not fabricated on rejection. Frontend now detects that same conflict before Save/Submit and shows an actionable Pricing warning with an explicit Clear aggregate VK13 price button. Clearing changes only the local aggregate field; it retains all material lines and does not auto-save, submit or choose a price silently. Users can instead remove itemized KONE references to retain aggregate pricing. Busy/submitted/export locks remain respected.

The shared guard covers catalog/itemized KONE and package-priced KONE references with positive aggregate amounts; manual non-KONE plus aggregate remains allowed by this guard. Backend double-counting validation and pricing formulas are unchanged. Saved-data validation and subsequent calculation remain authoritative.

Five focused validation unit tests, production build/type-check and changed-file ESLint passed. The focused mocked browser regression passed conflict visibility, disabled Save, explicit clearing without a service call and subsequent Save retaining itemized KONE while omitting a positive aggregate. The initial regression failed only because the mock call counter was undefined before the first Save; its assertion now correctly treats no calls as zero. Frontend Dev publication succeeded with built entry `index-s31LQpTJ.js`. Live user-request recalculation and served-browser version are not claimed; no real estimate Save/Submit or backend/schema deployment was performed.

### Full CAD package catalog availability (2026-11-05)

The package dropdown already pages through all eligible Dataverse results and exposes local matches beyond the first 50 with More results. Its active/country/currency/effective-date filters remain intact; USD prices are not exposed as CAD. Read-only diagnosis found only three CAD masters versus 280 USD masters, explaining the Canadian catalog gap rather than a UI paging cap. User approved importing the full 280-package CKE/CKQ CAD union, including CSTM/T&M, with declared two-decimal monetary rounding and raw source provenance.

Import completed with independent full-field/provenance readback of all 280 CAD masters and unchanged USD verification. A separate native query confirmed exactly 280 active effective CAD packages for either Canadian Branch context, no duplicate IDs/numbers, one CSTM and one T&M; the currency-filter unit contract passed. Search and More results cover the loaded catalog; imported CSTM uses the existing separate custom editor. Existing selected/saved snapshots are not silently refreshed or rewritten. A newly loaded request/app session fetches the expanded catalog; an already cached catalog may require a safe reopen/refresh after preserving work. No UI filter bypass or frontend publication was needed for these master changes. Published-browser rendering/non-admin evidence remains unverified; native eligibility does not prove a cached browser refreshed. See [dataverse.md](dataverse.md).

### Additional details independent of CSTM (historical 2026-11-05; rate behavior superseded by pricing 2026.14)

The Additional details page now permits estimate-level additional labor hours, material, miscellaneous and scope for standard-only as well as CSTM requests. The former frontend-only CSTM gate on the three numeric additions and its misleading help/heading were removed. Package-specific labor/material still use the separate CSTM editor; entering the same work twice remains incorrect. Standard package tax/freight remain fixed at 5%/14%, custom-rate rules remain unchanged, and review/submitted/busy/export locks are retained. Existing persistence and server formulas already support these estimate-level additions independent of CSTM. This changes input availability, not pricing formulas or Dataverse mappings.

Local evidence: build/type-check and changed-file ESLint passed. Four focused desktop/mobile browser cases passed standard additions editability, exact cost preview (259.50 + 100 + 15 × 1.19 = 377.35 in synthetic fixtures), saved fields/reopen and the separate mixed-package CSTM editor. Submitted locking and French dark mobile full-form cases passed. French light mobile initially failed before reaching Additional details after an unexpected navigation; its isolated rerun passed without a source change. All browser services are mocked, not tenant financial acceptance. Frontend push to the existing Dev app/solution succeeded with built entry `index-BYC_bpNr.js`; published-browser served-version verification remains unclaimed. No backend/schema deployment or real business Save/Submit/email.

### Account required-marker alignment (2026-11-05)

Account number label text and its decorative required asterisk now share one inline wrapper within the field's grid label, instead of becoming separate grid rows. The input remains programmatically required and its label association is unchanged. This is presentation-only, with no Dataverse/backend or validation changes. Both desktop English and 320px French browser tests passed marker/label geometry assertions alongside customer autofetch checks; services were mocked. Production build/type-check and changed-file ESLint passed. Frontend publication to the existing Dev app/solution succeeded with built entry `index-DHYkxiiQ.js`; live browser served-version verification is not claimed. No business record writes or backend deployment.

### Account-linked location descriptions (2026-11-05)

This supersedes the earlier manual-only description limitation below. The user confirmed `re_equipment.re_description` as the authoritative description source. Selecting an Account number reads active Equipment under the exact selected Account and Branch. A complete list with one distinct nonblank description autofills the existing Functional Location Description only when it is blank. Multiple values appear in a labeled Dataverse dropdown for explicit selection; the input remains editable. Saved/manual values, including edits made while the request is in flight, are preserved. Changing an existing Account/Branch clears stale values through the existing handlers, and canceled responses cannot overwrite a new selection.

Description candidates use the existing 300-character `re_buildingname` limit without source truncation. The bounded read probes 21 described Equipment records and returns distinct usable descriptions from the first 20, with independent incomplete-list and overlength warnings. Neither condition permits a unique automatic default. Users can choose a shown description or enter/confirm a compliant missing value. Functional-location numbers remain separate read-only context; billing address, Account generic Description and Plant Section Description are not substitutes. No automatic Save, master writeback or pricing/submission-rule change.

Local validation: production build/type-check, changed-file ESLint, 27 customer/draft/clone unit tests, signed Drafts customer-defaults executable and seven focused browser scenarios passed. Browser coverage includes desktop/mobile EN/FR, automatic unique descriptions, explicit multiple-choice selection, 300-character contracts, incomplete/overlength warnings, account-switch and delayed-response protection, manual-value retention and saved Contact persistence. Browser services are mocked. Read-only Dev native queries found two distinct within-limit Equipment descriptions for the existing source-backed sample, so that sample requires dropdown selection, not automatic guessing. Five documentation-guard tests also passed.

Dev publication: the signed Drafts assembly was updated in place and its hash/identities independently verified; the live defaults API returned descriptions/flags exactly matching a native-table query. Frontend push to the existing Code App/solution succeeded with built entry `index-CL4ZeH40.js`. Published-browser verification is still pending; a push/build is not proof that a cached browser serves the new version. No business record Save/Submit/email or import restart was performed.

### Opportunity-page autofetch correction (2026-11-05)

The published external JPG URL was observed failing to load in the Power Apps runtime. The existing supplied logo is now bundled inline, without an external asset request. New unsaved opportunities receive an editable generated label (`Repair - market/account name - draft ID prefix`, at most 100 characters); this is not the authoritative Dataverse request number. Generating that label alone does not mark a pristine workspace dirty. Saved titles and user edits are retained.

Account selection appears directly after Branch, with explicit read-only Account number and Account name. A read-only Draft API request loads eligible Contacts under that Account and distinct functional-location numbers from active Equipment linked to both that Account and Branch. Only a sole eligible Contact or unique primary in a complete result is preselected. Its name/email/phone populate the existing read-only fields. Multiple choices are shown without a second search; manual name/email search remains available. Functional-location numbers are displayed separately as read-only context; they are not building descriptions and are never copied into the required description field. Authoritative site-description mapping remains missing, so that field must still be confirmed/entered. Billing addresses are never substituted for building names. A manually entered description before the first Account selection is retained; changing/clearing an existing Account or Branch clears stale customer/location values. Superseded responses cannot populate a newly selected Account.

Currency can display before Branch only when all accessible branches in the selected market agree on the same currency lookup; after selection it always uses the Branch's Dataverse currency. Province still comes from Branch and salesperson from the signed-in session. No user-to-organization/branch mapping is inferred. Accounts remain market-scoped (not restricted to the partially imported Equipment population); National Account classification is not inferred from free-text customer type. Missing Contact/Equipment imports or relationships cannot be fabricated. Missing/ambiguous values and truncation are explained; failed reads have an explicit Retry. Save/Submit/customer/currency/locking checks remain unchanged. No master writeback, schema change or automatic Save is introduced.

Validation: production build/type-check and changed-file ESLint passed (existing Vite chunk-size warning remains). Thirty-one focused customer/draft/clone/documentation contracts passed; the final customer/documentation selector passed all eight again. Nine final browser scenarios passed, including desktop/mobile EN/FR, logo loading, generated title, read-only Account name, eligible Contact defaults, separate location-number display, missing-description validation, superseded-response protection, manual-title retention, truncation/error/retry and persisted customer references. Four focused clone scenarios also passed before the final presentation-only separation of location numbers and description. These browser tests mock Dataverse and are not tenant acceptance.

Final Dev publication succeeded. After refreshing the host's cached version, the runtime loaded `index-BV0r7lbE.js`. The existing real-source draft was reopened without Save and its saved title retained. A fresh unsaved request was then prepared by selecting the same real Branch and searching/selecting its Account number: Account name, Contact email/phone matched the saved source-backed sample exactly; generated opportunity label, CAD, province, salesperson and the inline logo were present. The linked functional-location number appeared separately while the description remained blank rather than being fabricated. Save stayed disabled for incomplete required inputs, with no UI alert or horizontal overflow. No new draft Save, Calculate, Submit or email was performed. The signed Drafts read enhancement was deployed and independently reconciled against native-table reads; see [plugin.md](plugin.md). This is admin Dev evidence only; full imports, authoritative building-description mapping, signed-in organization/branch mapping and non-admin acceptance remain incomplete.

Follow-up user-approved demonstration used a separate browser tab to preserve the user's current workspace. Selecting the verified sample Account populated Account name, Contact name/email/phone and functional-location number without manual Contact searching. The saved validation draft was then opened read-only at Pricing: four cards, composition and gauge rendered with CAD 3,714.80 true cost and CAD 9,818.08 suggested price; Recalculate was enabled and there were no UI alerts. Missing entered price and actual CMII remained dashes. No Save/Calculate/Submit was clicked. The screenshot showing only the heading/Calculate button is the uncalculated state, not evidence that the new dashboard was absent; incomplete customer/location prerequisites still correctly disable Calculate. A different selected Account was independently found to lack Contact/Equipment data even in supplied source files; see [dataverse.md](dataverse.md).

### Pricing dashboard redesign (2026-11-05, source and Dev publication)

The Pricing & CMII summary on Pricing and Review now follows the supplied dashboard reference: four colored price cards, Price Composition with a cost breakdown, CMII semicircle with target/recommended/variance cards, and AM/BD incentive tiles. Existing shell/navigation and Calculate/Recalculate/Submit rules are unchanged. Values still come from the version-checked saved Dataverse pricing response; missing optional amounts show a dash, never invented zero.

The composition chart is explanatory UI only. It splits total cost into package estimated cost, custom labor, custom material and **other additional costs** (saved additional costs minus custom labor/material). The reference illustration's additional-cost figure already includes custom costs, so using it as a fourth additive slice would double count. The table retains the original saved additional total and all six cost rows. Incomplete, negative or inconsistent component data hides the chart with an explicit explanation; saved totals remain visible. Zero cost has zero shares. Gauge arc is clamped to 0–100% only for drawing; actual CMII text remains exact, including negative or over-100% values, with an explanatory note. Missing actual CMII is not drawn as zero.

EN/FR, light/dark and narrow layouts are supported. Review now uses the same full-width layout as Pricing, with its informational aside below rather than compressing the dashboard. Charts have text equivalents, decorative icons are hidden from assistive technology, and stale/loading/unavailable/error/retry/submitted states remain intact. No new Dataverse field, write, pricing formula or plugin change.

Validation: build/type-check and lint passed (existing Vite chunk-size warning remains). Four presentation unit tests and five documentation guard tests passed. Fifteen focused browser scenarios passed across runs, including the reference amounts, desktop four-card/two-panel geometry, 320px layout, French dark mode, correct non-overlapping cost composition, null/negative/over-100% CMII, stale values, save errors, retry, saved CAD/version isolation and mocked submitted locking. Screenshots were inspected at desktop/mobile sizes. These local tests use mocked services, not live financial acceptance.

Dev publication succeeded. After refreshing the Power Apps host's cached version, the runtime loaded matching entry asset `index-DkGDpMaF.js`. The existing real-source Dev draft was reopened read-only and the new summary rendered four cards, a reconciled composition, CMII gauge and two incentive values with saved CAD/version2026.7 and no alerts/overflow. Missing KONE price and actual CMII remained dashes; authoritative Recalculate was enabled. No Save, Submit, email, schema or assembly change was needed for this UI verification. Non-admin acceptance and other live contexts remain unverified.

Current real-data test changes: package catalogs and clone revalidation filter by branch currency as well as matching/global country. Currency is included in cache identity; incomplete context cannot issue a broad package query. No Save/Submit/customer or currency validation is removed. This is necessary for separately preserved USD/CAD records with the same Excel package number. Live sample/deployment evidence is tracked in [dataverse.md](dataverse.md).

Dev publication and admin browser verification (2026-11-05): production build/lint and 27 focused JavaScript contracts passed; the app push succeeded, and the running app loaded the matching `index-D6rakLHR.js` asset. A real source-linked draft was found by its generated request number, reopened and saved using the published Save button; the success status and independently advanced persisted version were verified. Three package customization disclosures retained their saved selections. The pricing screen displayed saved CAD costs, suggested price and version `2026.7`. Its enabled authoritative Recalculate button was clicked and completed with a saved status, refreshed calculation timestamp and no alert; it remains distinct from local preview. Full customer/currency checks remain enforced. The live sample uses one unit, not the synthetic five-unit 4/3/5 example. Final selling price/actual CMII remain blank because no selling price was selected. No Submit/email was attempted; non-admin acceptance and full master-import completion remain pending.

**Inspected:** 2026-11-04 local, including subsequent customer-master lookup source changes. This reference describes the checked-out application, **not a certified inventory of the currently published Power Apps build**.

Purpose: explain every functional control group, where it appears, what it does, what the frontend calculates, what comes from the server, and how to maintain this reference when app code changes.

| Label | Meaning |
|---|---|
| Source implemented | Behavior found in the checked-out code |
| Local validation | Tests/builds run locally; browser fixtures mock Dataverse |
| Server result | Value fetched from saved Dataverse/API response, not computed authoritatively by React |
| UI-only | In-memory display/input; not saved as an estimate field |
| Gated / missing | Depends on deployment/configuration, or requested feature not implemented |

The current change adds local Account/Contact lookup and persistence source behavior; it does not change pricing formulas or claim a published app/live record update. Related table/column/persistence details are in [dataverse.md](dataverse.md); deployment notes are in [README](../README.md).

## 2. Frontend structure and ownership

| Source | Responsibility |
|---|---|
| [main.tsx](../src/main.tsx) | React StrictMode entry, root styles, normal App or development-only material preview |
| [App.tsx](../src/App.tsx) | Shell/navigation, EN/FR copy, identity/access, market/branch context, draft state, dirty tracking, Save/Submit/load/clone, bulk equipment |
| [EstimatorWorkspace.tsx](../src/EstimatorWorkspace.tsx) | Five-step estimator journey, field placement, package previews, CSTM subflow, review |
| [LazyWorkspace.tsx](../src/LazyWorkspace.tsx) | Workspace loading boundary |
| [RequestFields.tsx](../src/RequestFields.tsx) | Shared request/cost/pricing/partner controls, live choices, numeric displays, payment split |
| [PricingSummary.tsx](../src/PricingSummary.tsx) | Saved pricing/CMII result loading, version matching, stale/unavailable/error states |
| [EstimateList.tsx](../src/EstimateList.tsx), [DashboardMetrics.tsx](../src/DashboardMetrics.tsx) | Request cards/filtering/paging and server-fed dashboard charts |
| [MasterDataWorkspace.tsx](../src/MasterDataWorkspace.tsx) | Read-only package catalog or admin master list/editor |
| [Settings.tsx](../src/Settings.tsx), [useUserPreferences.ts](../src/useUserPreferences.ts) | Language/theme and asynchronous user-preference persistence |
| [App.css](../src/App.css), [index.css](../src/index.css) | Layout, cards, focus/disabled states, responsive breakpoints, theme variables |
| [src/data](../src/data) | Query contracts, validation, browser preview arithmetic, formatting and transports |
| [generated SDK](../src/generated) | Dataverse service/model bindings; availability does not mean every service is used by a button |

App keeps one in-memory request workspace while switching views. Component-local state includes open dropdowns, active options, paging and loading/error results. API records are mapped back into App state after successful Save/load.

## 3. Shell and navigation: control inventory

| Location / control | What it does | Availability / data effect |
|---|---|---|
| Sidebar Dashboard | Switches to estimates dashboard | Reads metrics/recent estimates; no draft reset |
| Sidebar New Request | Opens/reopens current estimator workspace | Requires start permission; **not** the destructive New draft action |
| Sidebar Requests | Full request list | Reads/filter/paging; no Save |
| Sidebar Clone request | Opens private presets/clone workspace | Requires start permission; busy operations block it |
| Sidebar Packages | Package catalog | Read-only master workspace, not package selection into estimate |
| Sidebar Master Data | Admin master editor | Admin UI role only; Dataverse privileges remain authoritative |
| Sidebar Settings / header settings icon | Opens settings, remembers return view | Does not save/reset request |
| Header request search + Search submit | Sets request search and opens Requests | Preserves in-memory estimator; no discard prompt solely for search |
| Header market selector | Switches MKO/CKE/CKQ context | All three remain selectable while idle; confirmation clears current workspace data and starts a new unsaved request; saved Dataverse estimate remains unchanged |
| Settings language control | Updates user language/locale preference | EN/FR labels; preference save can fail visibly |
| User avatar/role display | Shows signed-in initials/role | Display, not selectable demo identity |
| Dashboard Start new / explicit workspace New draft | Creates fresh in-memory draft ID and clears workspace | Confirms discard if dirty; does not create Dataverse header until Save |
| Session/reference Retry controls | Retry specific failed loader | No estimate mutation |
| Global saved-draft Reload | Loads current saved ID | Replaces unsaved state only after applicable discard confirmation |
| Preference Retry | Retries failed pending preference save or reload | Does not retry estimate Save |

Source: [App](../src/App.tsx). Busy flags for draft, bulk equipment, cloning and master writes prevent conflicting actions where wired. Never assume a disabled button has the same rule as another button.

### Dirty tracking and navigation

- Request dirty comparison serializes branch/province/title/building/customer/type/market, selected Account/Contact IDs, request inputs, equipment/packages/labor/material against the last saved snapshot.
- Account/Contact selection is included in the draft payload and saved snapshot; changing either selection marks a saved draft dirty.
- Browser-leave warning considers draft changes, preferences, master changes and in-flight operations.
- Ordinary sidebar navigation preserves the workspace. Destructive New draft, loading another draft, cloning over current state and context changes have separate confirmation rules.
- Cancel on discard must preserve original data and allow returning to New Request. This was locally fixed/tested; published build still needs verification.
- Leaving a dirty admin editor has its own master-data discard confirmation; master writes block leaving while busy.

## 4. Five-step estimator and shared buttons

The stepper shows **Opportunity -> Equipment & packages -> Costs & scope -> Pricing & margin -> Review**. Its items are focusable programmatically for announcing the current step, **not clickable navigation buttons**.

| Shared control | Behavior |
|---|---|
| Save draft at top | Clickable with missing values; displays inline errors and returns to the earliest incomplete step before API calls; valid requests save/calculate, not submit |
| New draft | Explicit confirmed reset; disabled while busy or without create permission |
| Reload draft | Available for saved request; reloads server state with dirty warning |
| Back | Previous step; at first step returns to dashboard |
| Continue / Next equipment | Clickable with missing values; validates step-specific prerequisites with inline errors, advances locally, not a Save |
| Complete CSTM / return to equipment | Validates CSTM lines and package preview, returns to step2 |
| Submit on Review | Clickable with missing values; inline errors return to incomplete fields; valid requests submit after confirmation and lock when server confirms |
| Read-only submitted/export state | Inputs disabled through workspace/read-only surfaces; no ordinary draft edits |

First-step Continue checks opportunity name, branch, equipment type, job type and required Repair request details, but does
not require Account/Contact selections or Contact email. This intentionally
allows local testing of later steps while customer imports/search are unavailable.
An EN/FR status message explains that customer selections are still required
before Save/Submit, and the button references that message accessibly.
Step1 navigation skips only customer-email HTML validity; other mounted input
validation remains. It is **less strict than full Save**: province/remaining
inputs are checked later. Step2 Continue still requires equipment and package
selections. Enabled Continue is not proof the request can be saved/submitted.

Full Save completion requires title, selected Account, customer name and valid email (master or manually completed), province, branch, equipment type, job type, required Repair request details, equipment, package, time category, currency/references and valid CSTM associations. Contact lookup is optional. Additional HTML controls enforce required/type/range/step constraints. Source: [App](../src/App.tsx), [workspace](../src/EstimatorWorkspace.tsx).

## 5. Step 1: Opportunity detail controls

| Field / control | UI purpose / origin | Save behavior |
|---|---|---|
| Opportunity Name | Initially blank free-text title, maximum 100 characters; clearing does not generate a replacement | Required header `re_estimatename`; saved title retained on reopen |
| Market | MKO/CKE/CKQ context | Saved header context; saved branch/market fixed |
| Branch search dropdown/toggle | Local name/number filtering of fetched market branches | Sets branch; clears equipment/packages/lines/customer when changed |
| Province/state | Branch-derived, disabled display | Saved province lookup; server country/French validation |
| Currency | Branch currency reference display | Server context; user does not manually enter FX here |
| Requester (signed-in user) | Display label for the signed-in user or saved request salesperson | Existing salesperson value and new request server assignment are unchanged; not free text |
| Equipment type / Job type | Active reference dropdowns | Lookup IDs; job type can be empty |
| Functional Location Description | Manual text; renamed Building Name label | Same `re_buildingname` column; no authoritative building-master lookup |
| Account search | Searches active imported Accounts by number/name prefix, scoped to current market | `accountsearch`; selected GUID and displayed number/name enter draft and preset payload |
| Contact search | Searches active imported Contacts by name/email prefix under the selected Account, including missing-email Contacts | `contactsearch`; optional Contact ID is saved and available values are autofetched |
| Contact name / email / phone | Available selected Contact values read-only; missing values manually editable | Server validates required name/email, master relationship and field limits; manual values remain estimate-only |
| Supervisor | Required text, non-whitespace, max100 | Saved request field |
| Work-centre request / technicians / approved | Required live choice / whole technician count 1–3 / live choice | Saved inputs |
| National account / Emergency / Customer budgeted | Required live choices | Saved inputs |
| Paper / Consultant / Competing bids | Required live choices | Saved inputs used by server rules where applicable |
| Stated rate cost | Optional negotiated selling-rate input | Not the branch mechanic cost rate; zero or more |
| Subcontractor cost | Labeled **captured only** | Saved input; do not imply it is included in authoritative cost totals |
| Proposal language | Live choice; French requirement can constrain it | Saved choice |
| Save Opportunity details action | Opens preset/reuse surface for current details | Preset save is separate from draft save |
| Loader Retry | References/branches/location-choice failure recovery | Only retries reads |

Pricing 2026.14 does not initialize or consume Branch/Province tax and freight
defaults for a request; blank Page 4 fields serialize as zero. Time category
still defaults to the regular choice, and Province requiring French still forces
French proposal language. Adding a CSTM package does not initialize or override
Tax/Freight.

Account/Contact IDs and Contact details persist through the draft API; Account number/name are returned on load. The picker only exposes source-imported records; server validation checks that the Contact is active and belongs to the selected Account and that the Account matches the estimate market. Account and Contact search controls share a desktop row and stack on narrow mobile screens; read-only contact details remain aligned in their own row. Customer selection does not populate building/site information, which remains manual.

Reusable dropdown controls: [BranchSelect](../src/BranchSelect.tsx), [CustomerMasterSelect](../src/CustomerMasterSelect.tsx), [ChoiceSelect](../src/ChoiceSelect.tsx), [RequestFields](../src/RequestFields.tsx).

## 6. Step 2: equipment, packages and detailed cards

### Equipment controls

#### Planner Group equipment scope (local source; not deployed)

For a selected subbranch with one active Planner Group mapping, equipment
search and exact-number paste/import resolution include direct equipment on
the selected subbranch and its parent Branch, plus equipment linked to every
active subbranch Planner Group under that same parent. The mapping is
`re_branch.re_branchnumber` to `re_plannergroup.re_subbranchcode`; the parent
comes from `re_plannergroup.re_mainbranch`. Main-branch Planner Group rows are
not treated as subbranches. With no mapping, equipment remains limited to the
selected Branch. Conflicting parents, missing parent lookups, incomplete
family reads or invalid IDs surface an error instead of returning a partial
family.

The selected Branch remains the sole source for labor rates and all estimate
context; parent/sibling Branch rates are never merged. The picker remains
limited to 20 prefix results. Save revalidates active matched Equipment
against the selected Branch, parent Branch and same-parent Planner Group IDs.
Manual/unlisted equipment remains estimate-only.

The live `re_plannergroup` table was read-only verified in BLA- America CNO Dev
with `re_subbranchcode`, `re_ismainbranch`, and `re_mainbranch`; its Equipment
relationship is `re_equipment_plannergroup_re_plannergroup` (Equipment lookup
`re_plannergroup`). The table was added as a local app data source. No
equipment rows were queried for acceptance because the user reported the
Equipment Data load flow was still running; the flow was not changed or
restarted. Local scope unit tests and backend validation tests cover parent,
sibling, unrelated and ambiguous mappings. No publication, plugin deployment,
permission verification or live user acceptance is claimed.

| Control | Behavior / limits |
|---|---|
| Equipment search input/toggle | Active selected-branch server prefix search; mapped subbranches include parent and same-Planner-Group equipment; max20 results; keyboard select |
| Result selection | Adds matched equipment once; captures display fields, server revalidates on Save |
| Manual/unlisted option | Adds unmatched number with available entered details; no master creation |
| Paste multiple equipment numbers | Comma/semicolon/whitespace split; detects lists without treating ordinary multiword names as lists |
| Bulk add / result feedback | Resolves exact numbers in batches of50 using the same branch/Planner Group scope; distinguishes added, not found, already selected and over budget |
| Download equipment template | Browser generates `.xlsx` with five standard headers |
| Import Excel | Reads file locally, validates, resolves master matches and adds workspace equipment |
| Selected equipment Remove | Removes workspace row, later reconciled on Save; linked custom rows may need removal |
| Equipment Retry | Repeats failed search/reference load |

Excel template headers: **Equipment Number, Equipment Name, Age, Location, Manufacturer**. Max5MiB; first worksheet only with no additional populated sheets. Identifier max20, age whole0..200, optional name/location/manufacturer max100. Formulas/dates/links/errors rejected; conflicting duplicate details rejected. Plain text preserves IDs; safe numeric values with zero format retain padding. This is not the business Equipment Master upload format and not a Dataverse master import.

Sources: [EquipmentSelect](../src/EquipmentSelect.tsx), [upload UI](../src/EquipmentExcelUpload.tsx), [Excel parser/template](../src/data/equipmentExcel.ts), [paste planner](../src/data/equipmentPaste.ts), [App bulk handlers](../src/App.tsx).

### Package controls and card placement

| Control / card | Behavior |
|---|---|
| Package search/toggle | Filters loaded catalog by package identity/localized fields; selects/unselects |
| More results | Expands displayed local matches; not a new estimate row or Save |
| Package Retry | Reloads catalog failure |
| Select standard package | Adds workspace package and preview |
| Select CSTM package | Adds package and automatically enters its custom-cost editor in step3 |
| Selected package Remove | Removes selection; custom rows are not silently discarded |
| Edit CSTM costs | Opens corresponding package editor |
| Selected package cost card | Shows equipment count, hours, rate, labor, material, rates and total preview |
| Package per-equipment details | Grouped **under each selected package**, one card per equipment, highlighted estimated cost plus formula breakdown |
| Previous / Next detailed-card paging |20 equipment per page; package summaries also page20 |

Per-equipment cards show estimated cost, **not selling price**. Standard packages retain predefined one-unit costs. CSTM cards include predefined unit costs plus an equal display share of package-specific entered labor/material and applicable tax/freight across assigned Equipment. Estimate-level additions remain separate. Shares reconcile before display rounding to the package total without multiplying entered custom charges; this is not OEM-specific unit repricing.

Contract equipment card was removed. Retained contract helpers/API do not mean an active frontend button exists.

Sources: [PackageSelect](../src/PackageSelect.tsx), [PackageCostDetails](../src/PackageCostDetails.tsx), [EquipmentPackageCosts](../src/EquipmentPackageCosts.tsx), [workspace](../src/EstimatorWorkspace.tsx).

## 7. Step 3: Costs & scope / CSTM controls

| Control | Purpose / behavior |
|---|---|
| Time category | Live choice for branch labor-rate preview/server input |
| Additional labor hours / material / miscellaneous | Estimate-level numeric additions, not multiplied per equipment |
| Use tax / Freight | UI percentage0..100; exact entered3 means3%, not0.03% |
| Additional scope | Saved multiline text |
| Add labor | New local row with ID, role/time/hours/package association |
| Labor role / time / hours / package | Role/time selects; positive hours <=100000, step0.01; CSTM package required |
| Remove labor | Local removal; server reconciles after Save |
| Add material | Local row; current route supports manual non-KONE and package-priced KONE references |
| Material package / pricing source | Associates CSTM; source determines editable unit-cost/catalog behavior |
| Part number / description / vendor | Required part max100, required description, optional vendor |
| Quantity | Whole1..100000; duplicate quantities do not mean extra equipment |
| Unit cost / unit price | Manual entered cost or server-provided catalog amount; unit price is read-only |
| Tax/freight applicability | Material flags where supported; authoritative effect is server-owned |
| Material read-only total | Browser sum of visible material unit costs × quantities, before tax/freight |
| Remove material | Local removal; does not delete spare-part master |
| Labor/material Previous / Next |10 rows per page; active CSTM filtering applies |
| Complete CSTM | Requires each selected CSTM to have at least one labor or material line; both blank shows "Please enter either Labor or Material. At least one is required." Every supplied line must also be valid; returns to package selection |
| Selected package costs / combined total | Browser previews; sums selected package preview totals |
| Branch rate / catalog Retry | Specific failed read retry, not a Save |

The current custom UI uses fieldset/card rows, **not the requested new grid-table redesign**. Additions count once per estimate. Removing CSTM with remaining custom rows/VK13 blocks Save until explicitly resolved.

### Catalog-specific controls retained for existing/catalog rows

**Manual material entry (local source):** Both KONE and Non-KONE can use unlisted part numbers. Choose **Use manual entry without catalog**, then enter the part number, description, positive unit cost and selling price (both rounded to ten decimals), and whole quantity. VK13 is not applicable on manual lines; the fixed 10% KONE markup applies to the entered selling price, not to cost. Non-KONE uses the custom-price contribution without that markup. Local browser coverage verifies manual entry with an unavailable catalog and required selling prices. Pricing integration covers Save/Load, markup, unchanged true cost when selling price changes, and frozen export. The frontend and both plugins must be deployed together; this change has not been published or verified against a live tenant.

Part classification KONE/Non-KONE, catalog search/toggle/results/Retry, selected catalog unit-price/UOM display, manual non-KONE conversion action and KONE markup input0..100 step0.01 exist in [MaterialPartSelect](../src/MaterialPartSelect.tsx). Catalog lookup depends on valid enabled server configuration. Switching to manual clears catalog snapshot hints as wired; Save revalidates server data.

Package-priced KONE reference has zero unit cost and no extra per-part markup: amounts come from package. Legacy/catalog KONE requires a selected catalog part and markup. These paths are not interchangeable.

Source: [CustomCostLines](../src/CustomCostLines.tsx), [MaterialPartSelect](../src/MaterialPartSelect.tsx), [request validation](../src/data/requestValidation.ts).

### Request IDs and CSTM material type selection (2026-11-15, local source)

Dashboard recent requests and the full Repair Requests list display the existing Dataverse repair-estimate row ID (`re_repairestimateid`) under each estimate name, localized as Request ID / ID de la demande. No separate DraftID is shown, and no new field or Dataverse mapping was added; the list query already retrieves the row ID. CSTM material type selection now reflects the line's KONE/Non-KONE classification rather than its manual/catalog pricing source. The separate markup input remains KONE-catalog-only and applies to the VK13 selling contribution, not internal material cost. Package-priced historical KONE references retain their distinct display and no additional per-part markup.

Expected behavior is the same on Dashboard and Repair Requests, and for KONE/Non-KONE CSTM entries; actual behavior is implemented in local frontend source only. No Dataverse tables/columns, API operations, pricing formulas or persistence changed. Local Node unit tests, production build, changed-file ESLint and one focused responsive Playwright scenario passed. The focused responsive scenario directly asserted localized Request ID rendering on both Dashboard and Repair Requests; it did not directly assert the CSTM type selector. Frontend publication and tenant/browser acceptance are unverified.

## 8. Step 4: Pricing & margin

| Control / value | Origin / behavior |
|---|---|
| Entered selling price | User proposal price, saved input; not automatically copied from suggested price |
| KONE spares sales price VK13 | Not manually exposed in Proposal pricing. Frontend serializes the legacy aggregate value as blank and itemized CSTM KONE pricing is calculated by the server from saved material selling prices/parts; MKO, CKE and CKQ use the same layout. |
| Billing plan | Live choice; local payment split display |
| Margin comments | User justification; server requires for below-target submit |
| Calculate / Recalculate | Calls **Save draft**, then reads matching saved pricing; does not submit |
| Calculate help / disabled state | Full request required; busy label/status; submitted summary hides action |
| Save/validation failure alert | Inline next to summary in current local change |
| Saved-price Retry | Requeries saved-price read; does not recalculate/save |
| Stale notice | Dirty saved request: displayed server results are not current inputs |
| Unknown currency/unavailable/no saved calculation | Explicit state; do not manufacture zero/success |
| Cost / suggested price / margins / incentives | Saved Dataverse outputs, formatted locally |

Summary includes total true cost, entered/suggested selling price, optional suggested price with KONE material, package/custom/additional cost breakdown, base/recommended/actual CMII, variance and AM/BD incentives. A below-cost selling price displays warning. Reporting timestamp and calculation version explain result provenance.

Source: [PricingSummary](../src/PricingSummary.tsx), [pricing repository](../src/data/pricingRepository.ts), [pricing contract](../src/data/pricingContract.ts).

## 9. Step 5: Review and submission

- Read-only current Opportunity/partner/equipment/package/request/cost/pricing summaries; expandable detail sections are display toggles, not save operations.
- Saved-price summary remains separate from unsaved input summaries. Unsaved badge must not be interpreted as server verification.
- Account UI previews are not part of persisted Review/export contract.
- Submit requires positive selling price, complete request, valid CSTM and mounted control validity; confirmation warns about locking.
- Server decides acceptance and required billing/margin rules. Frontend checks server status/export response, not just transport success.
- Submitted estimate opens Review; queued export is Draft but edit-locked. Export delivery status is shown and periodically refreshed from server.
- In current source pending delivery polling schedules5-second refreshes, up to60 pending attempts. It does not continuously monitor forever.
- Current Submit saves first, builds a Submitted-marked PDF from the saved request and pricing, then sends that PDF with the submit request. The enabled export queue freezes it with the workbook snapshot; the review-email flow attaches the PDF. If PDF delivery is not enabled, submission fails explicitly rather than silently sending without the attachment. API submissions without a PDF use the legacy path only when export configuration is absent or disabled.
- The separate workbook delivery is unchanged; this change adds the PDF to the review email, not to the workbook-email attachment list. The export switch was read as disabled in the prior Dev audit and was not enabled here.

Source: [App](../src/App.tsx), [submission display](../src/data/submissionDelivery.ts), [workspace Review](../src/EstimatorWorkspace.tsx).

### Submit PDF attachment (local source; not deployed)

The Submit action saves current inputs, renders the PDF from that server-saved request and saved pricing, marks the PDF Submitted, and passes its filename/base64 in the submit request. Immediately after Currency code and before Market, Request details prints Requester (signed-in user), Repair Requestor Email, Type of Lead Source, Sales Lead/Rep Name, and Sales Lead/Rep Email, in that order. The lead source uses its choice label; name and email use the final saved request fields. Both email labels use the existing `re_leadsourceemail` value; no separate Sales Lead/Rep email field exists. Empty values display `—`, and the fields are not repeated in the later saved-fields section. The Drafts plugin validates the PDF and queues it with the immutable export snapshot; the generated review-email flow reads the linked export payload and attaches it as `application/pdf`. Missing PDF delivery configuration or a failed queue returns an explicit error and does not submit. API callers that omit a PDF use the legacy direct path only when export configuration is absent or disabled; enabled export configuration rejects a missing PDF.

No new Dataverse columns or workbook attachment behavior are introduced. Focused Node tests passed 44/44; the TypeScript build and changed-file ESLint passed; the backend pricing/plugin suite passed 179/179 and the Drafts console harness passed. Coverage includes saved-record PDF generation, request limits, queue persistence, configuration gating and generated email attachment mapping. No flow/app deployment, tenant verification or real submission email was performed for this change; the Dev export configuration remains a prerequisite.

The local PDF update preserves the existing request mappings and row formatting, uses the selected lead-source choice label, and confirms the existing name row rather than duplicating it. Its corresponding requestor and Sales Lead/Rep email labels intentionally display the same saved email per user confirmation. Empty lead values display `—`. Focused PDF tests passed 3/3, changed-file ESLint passed, and `npm run build` passed with existing dynamic-import/chunk-size warnings. No Dataverse columns or mappings changed. This is source-only; no production deployment or tenant verification occurred.

## 10. Other pages and controls

### Dashboard / Requests

- Refresh metrics re-fetches dashboard data; scoped to selected market and owner/access.
- Cards show total estimates(all statuses), Draft, Submitted and average actual CMII.
- Status donut uses Draft+Submitted only, excluding Pending. Job-type bars use total record count.
- Request list status filter, search and refresh reset/reload relevant pages.
- Open draft versus View locked/submitted record loads server request; Clone opens section-selection dialog.
- Download and Share are available on Draft and Submitted cards in both the recent dashboard and full request list. Each fetches the latest saved request and pricing and produces the same status-named PDF without changing the request. Share opens a professional recipient/message dialog and calls the authenticated Power Automate Logic Flows connector. The **Repair Estimate - Share by Email (V2)** flow sends the PDF through Office 365 Outlook. Recipient lists support semicolon/comma-separated valid email addresses, and invalid addresses block sending.
- Previous/Next uses server page tokens; dashboard recent list and full list are different surfaces.
- Empty/error/loading are explicit. Counts and average are API data, not arbitrary React sample data.

### Request-card PDF download (local source; not deployed)

Each Draft or Submitted request card has an accessible Download action. The action
loads the latest saved snapshot through the existing `re_DraftEstimate` load
operation, retrieves saved pricing and currency, and exports the request fields,
customer details, equipment, packages, custom labor/material lines and saved
pricing breakdown to PDF. Immediately after Currency code and before Market,
Request details lists Requester (signed-in user), Repair Requestor Email, Type
of Lead Source, Sales Lead/Rep Name and Sales Lead/Rep Email, in that order. Both
email labels use the same saved request email; empty lead values display `—`.
These fields are not repeated in the later saved-fields section. Draft PDFs
are marked `DRAFT`; filenames contain the
Dataverse request number (or record ID if no number is returned) and status.
Only one PDF generation can run at a time; completion and failures are announced.
Open draft, View estimate and Clone behavior is unchanged.
The adjacent Share action can be used before or after submission for manager
verification/approval. It sends the generated PDF, not a live Dataverse link.
The browser calls `re_EstimateExport` with operation `share`; it does not call
the Logic Flows connector. The plugin validates the recipients and PDF and
creates an immutable `re_estimateexport` share queue row. A solution automation
flow reads that row and sends through its own Office 365 connection. No
approval record is written, and ordinary app users do not need access to the
flow connection.

Local evidence: PDF creation/build tests cover Draft and Submitted records;
mocked browser coverage verifies recipient validation, draft/submitted sending,
attachment generation and one-operation busy handling. The queue flow definition was validated and started in BLA-America CNO Dev.
The original direct-invocation flow was replaced because its Logic Flows
connection ACL required every caller to hold a connection permission. Authenticated test run
`08584048065810122812075853667CU08` succeeded for both the Office 365 Outlook
send and Power Apps response actions; it used a safe text attachment sent to
the connected flow owner's address. A real PDF send remains a release
acceptance check. The first published app registration used the generic
Logic Flows connector without the flow-specific trigger body, so no user click
reached the flow. The connector was corrected with `pa app add flow` using the
generated `RepairEstimate_SharebyEmail_V2_Service.Run` contract, and the app was
republished successfully to solution `RepairEstimatorApp`; users must hard
refresh the player before retrying.
The Send action now converts `attachmentBase64` with `base64ToBinary` and sets
`ContentType=application/pdf`; run `08584047892097529730934551885CU19`
delivered a generated PDF successfully, and resubmission
`08584047881766537258587977933CU15` succeeded after the flow was added to the
`RepairEstimatorApp` solution. The Share dialog now presents the file as a
clear automatic PDF attachment, with recipient validation, contextual message,
inline delivery errors and responsive mobile actions. The direct Logic Flows
connector was removed entirely. The app now calls the Dataverse Custom API
to queue the share, and the existing solution-owned **Send an Email Estimate**
flow sends it with a service connection. The dialog uses a compact single-column
layout and maps server/permission failures to concise user-safe messages.

Affected Dataverse tables/columns: no schema or persistence changes. The feature
reads the existing repair-estimate snapshot and child records through the
caller-context Drafts API, saved pricing from the estimate record, and
`transactioncurrency.isocurrencycode`; choice labels use the existing choice
metadata service. No UI-only or persisted fields were added. Existing Dataverse
read privileges and row-level access remain authoritative; the card's owner
filter is not used as a permission substitute.

Expected behavior is that exported values reflect the latest server-saved
version and pricing, not unsaved browser inputs or browser-side recalculation.
Local evidence: production build/type-check passed, changed-file ESLint passed,
all 228 unit tests passed, and 8 focused Playwright scenarios passed. These
cover draft/submitted filenames, saved values, loading/single-download behavior,
notifications, recent-card layout at mobile/desktop widths, and existing Clone
regressions. Playwright mocks Dataverse and does not establish live tenant
permissions or data behavior.

Known presentation gap: branch, region, equipment-type and job-type references
are shown as their saved IDs because the snapshot does not contain their labels.
No live tenant verification, app publication or deployment was performed.

### Clone request / Opportunity presets

- Preset list Retry/refresh, Use saved details, Delete with confirmation.
- Current Opportunity preset name(max100) and Save details; separate from estimate Save.
- Find existing request opens Requests.
- Clone dialog section checkboxes choose reusable sections; Cancel closes; Open new copy disabled if no section chosen or busy.
- Clone validates current references and creates new unsaved workspace; existing source is unchanged.

### Packages / Master Data

- Packages is read-only catalog with search/status/paging/Details/Back/refresh.
- Admin Master Data has approved table selector, search, active/inactive filter, New record, Edit, field inputs, lookup search/select/Clear, Save, activate/deactivate and paging.
- Dynamic field types/ranges/required flags come from approved projection merged with live metadata.
- Save only when dirty. Activation disabled while dirty. Failed/uncertain write state requires reload before blindly repeating.
- No generic hard-delete button or tenant security-role editor.

### Settings

- Language EN/FR updates locale preference; theme System/Light/Dark follows OS when System.
- Return to workspace returns to remembered view.
- Preference busy/error/Retry states are in shell. Preferences persist through Dataverse, request fields do not autosave with them.

Sources: [list](../src/EstimateList.tsx), [metrics](../src/DashboardMetrics.tsx), [clone dialog](../src/CloneRequestDialog.tsx), [clone workspace](../src/CloneRequestWorkspace.tsx), [master editor](../src/MasterDataWorkspace.tsx), [settings](../src/Settings.tsx).

## 11. Frontend calculation dictionary: exact formulas and origin

### A. Predefined package preview (`packageCosts.ts`)

Inputs: `H` mechanic hours per unit, `N` package-assigned equipment count (all selected by default), `R` unique active branch mechanic cost rate for selected time, `M` material amount per unit, `T` tax UI percent, `F` freight UI percent.

```text
total hours = H × N
labor = H × N × R
material = M × N
tax amount = material × T / 100
freight amount = material × F / 100
estimated cost = labor + material × (1 + T/100 + F/100)
```

Standard package preview applies **tax5/freight14** regardless of entered custom rates. CSTM uses entered rates, except package-priced KONE predefined material uses material-before-markup with zero extra tax/freight. Invalid/missing/ambiguous rate, invalid percent or non-finite input throws and displays unavailable; no silent zero fallback.

Per-equipment cards call the same unit helper with `N=1`. UI rounds for presentation to two decimals, not authoritative currency accounting. Source: [package costs](../src/data/packageCosts.ts).

### B. CSTM package preview

```text
custom labor = sum(line hours × (saved line rate or unique branch role/time rate))
custom material = sum(line quantity × line unit cost)
hours = predefined hours + sum(custom line hours)
labor = predefined labor + custom labor
material = predefined material + custom material
preview total = predefined total + custom labor
              + custom material × (1 + entered T/100 + entered F/100)
combined package preview = sum(selected package preview totals)
```

Custom lines are added once, not multiplied by equipment count. Package-priced references contribute zero unit-cost subtotal, while package material amount scales by package-assigned equipment count; separate `koneFinal` preview is final package material amount×package-assigned equipment count.

### Package equipment customization and local cost preview

- Each selected package has an EN/FR **Customize equipment** disclosure with actual equipment-number checkboxes and assigned/total count. Default/all mode includes subsequently added units. Explicit subsets exclude subsequently added units. Removing a unit prunes explicit subsets; readding it does not silently reassign it. All equipment resets the package to default mode.
- An empty assignment disables step-2 Continue, full Save and authoritative Calculate/Submit, with an explicit error. Per-unit cards show only assigned units; every aggregate package view and CSTM completion uses that package's count. Custom labor/material entries and estimate-level additions retain their existing once-only semantics.
- Pricing and Review have a separate **Calculate cost preview** action. It uses fetched branch cost rates, package snapshots, actual subsets, CSTM entries and entered additional labor/material/miscellaneous, including applicable tax/freight. It does not require Account/Contact and never saves or requests Dataverse pricing. Missing/ambiguous rates, currency or invalid costs show errors instead of invented amounts.
- Local preview is visibly **not saved**, not selling price, CMII or an approved quote. Input/rate/currency/equipment changes hide stale amounts until recalculated. Official Calculate still saves a valid customer-linked draft; Save/Submit validation is unchanged apart from assignment validation.
- Assignments participate in existing dirty tracking, load/save and clone. Copying packages without equipment resets their assignments; copying both preserves subsets and revalidates master snapshots.
- Save verifies that the response preserves package subsets. An outdated server dropping them shows a deployment error, preserves on-screen selections and does not show a success notice; saved pricing is explicitly identified as not matching those selections.
- Deployment: published in Dev on 2026-11-05 after the assignment column and both signed assemblies. The running asset, real draft reopen/Save, persisted subset and authoritative Recalculate were verified; see section 1. This is admin sample acceptance, not full-production certification.
- Local validation: 12 focused Playwright cases passed (EN/FR 4/3/5 selection and exact 2,628.00 synthetic cost, empty-subset gating, removal/readdition, no customer/no writes, stale preview, default card paging/rate errors, CSTM additions counted once, save roundtrip and outdated-server rejection). Build/type-check and lint passed, with the existing Vite large-chunk warning. These mocked cases remain distinct from the smaller live sample.

**Important known limitation:** this browser preview aggregates custom unit costs uniformly with shared rates and does not fully reproduce server catalog unit-price/markup/applicability logic. It can show cost-basis package-priced preview separately from final KONE amount. Treat it as an explanatory preview, not the definitive CMII/cost/quote.

[PackageCostDetails](../src/PackageCostDetails.tsx) initially computes zero-rate CSTM cost to show base details even before valid tax/freight; total calls actual-rate helper and can be unavailable. [EquipmentPackageCosts](../src/EquipmentPackageCosts.tsx) does not allocate custom lines between equipment.

### C. Read-only material sum

`sum(unitCost × whole-number quantity)` for visible/active-package rows; no tax/freight. [customMaterialCosts](../src/data/customMaterialCosts.ts) requires part/description/positive finite unit cost. It intentionally refuses package-priced references because their cost is package-owned. Display can say unavailable even when a valid saved package-priced path exists.

### D. Billing payments

Choice values:126110000 ->50% down,126110001 ->60%,126110002 ->0%;126110003 Custom shows notes, not guessed amounts.

```text
total cents = round(selling price rounded to 2 decimals × 100)
down cents = round(total cents × down percent / 100)
final cents = total cents - down cents
display amounts = cents / 100
```

Invalid/nonnegative-range/safe-integer checks prevent incorrect amounts. Final payment is the remainder so rounded payments sum to rounded selling price. Payment amounts are **UI-derived**, not separately saved columns. Source: [billing helper](../src/data/billingPayments.ts).

### E. Dashboard charts / formatting

Server supplies counts/average; frontend derives donut share `count/(Draft+Submitted)×100`, cumulative segment offsets and job-type percentage `job count/total×100`. It sorts bars descending. Empty denominator handled in display. CMII averages are not recomputed from only visible request cards.

Money/percent use locale EN `en-US` or FR `fr-CA` per component. Saved CMII0.25 formats25%, while tax input25 already means25%. Decimal input formatting is display only. Timestamp formatting uses [reportingTime](../src/data/reportingTime.ts); number display uses [numberDisplay](../src/data/numberDisplay.ts).

### F. Authoritative Pricing / CMII is NOT a frontend formula

`getSavedPricing(id, version)` reads header results. Parser validates version, finite/core result shape. React displays saved cost, suggested price, CMII, variance and incentives. It does not independently calculate target margins, rule bands, approval or incentives. Calculate is a saving API operation. Backend Drafts can successfully save with cleared pricing and version `unavailable`; frontend must explain that.

### G. Development-only material preview

`?materialPreview=1` in **DEV only** selects isolated [MaterialCatalogPreview](../src/dev/MaterialCatalogPreview.tsx) with fixture data, not normal Power Apps workflow.

[partMaterials](../src/data/partMaterials.ts) preview calculates CAD unit cost as USD cost×FX×cost factor, but unit price as USD price×FX/pricing unit; its KONE contribution uses unit price, quantity, configured tax/freight/markup. The current server source applies approved uplift to CAD catalog price too. **This helper is not authoritative and not used by normal PricingSummary.** Do not present dev fixtures as customer/live results.

## 12. Errors, permissions, accessibility and responsive UX

- Identity requires linked Power Apps/Dataverse user; role and estimate read/create privileges gate screens. Development admin override is not a production permission mechanism.
- References/queries can fail from permissions, timeout, inactive/missing schema or ambiguity; explicit loader error/Retry is not a successful empty list.
- Save guards against overlapping operations; checks serializer budget and server response. Missing unmatched equipment detail preservation raises an explicit warning while retaining on-screen input.
- Invalid mounted control reports labeled browser validation message; some earlier wizard gates only check presence. Server validation is final.
- Dropdowns use combobox/listbox state, arrow navigation, Enter selection, Escape/blur close where implemented; do not assume a complete formal accessibility audit.
- Current-step focus, labeled fields, role=status/alert, aria-busy, descriptive Remove labels and disabled/read-only states are used.
- Responsive CSS includes desktop/tablet/mobile/short-height rules at1250/1100/1050/1000/820/640/430px and height thresholds. These are component-specific, not one universal layout breakpoint.
- Card/form layout, highlighted per-equipment amounts and paging avoid rendering all rows at once. Style-only changes still require this document.
- English/French copy is spread across App/components/helpers. Update both languages when UI behavior or error semantics change.

## 13. Expected versus actual / UX gaps

| ID | Expected | Current source / evidence | Follow-up |
|---|---|---|---|
| APP-01 | Cancel discard returns original workspace | Locally fixed navigation preserves in-memory request | Verify published build, retain EN/FR/mobile regression |
| APP-02 | Calculate shows values or actionable failure | Local inline feedback added; server unavailable state can still occur | Diagnose live backend cause; do not claim formula fixed |
| APP-03 | Account/Contact selection persists after save/reload | Local frontend/plugin source sends, validates and returns lookup references. The four additive metadata/estimate lookup schema components are now deployed and read-only rechecked in Dev. No master rows, updated plugin assembly or app bundle are deployed; the earlier 14 Account / 10 Contact eligibility counts are historical and have not been refreshed | Resolve source rejects and destination collisions, establish safe resumable import, then deploy API/app and verify non-admin save/load in Dev |
| APP-04 | Five equipment filter approaches | Number/name only; no account number/name/sold-to equipment filter | Business feature not implemented |
| APP-05 | New material/labor grid and removed classification/markup | Current fieldset/card UI and legacy/catalog controls remain | Separate approved redesign/calculation migration |
| APP-06 | Branch/account/site autofill reduces manual input | Account/Contact master search is wired in source; site/building remains manual and bulk master import is not verified | Do not infer installation location from customer billing data; complete import and deployment gates |
| APP-07 | Preview equals final pricing | Browser preview omits full server semantics; dev helper price conversion differs | Label previews; use saved versioned results for decisions |
| APP-08 | All length-valid UI inputs save | Backend/UI limits can exceed live name/phone/comment/location limits | Confirmed Dataverse mismatch; see DV-01/DV-02 |
| APP-09 | Continue means request fully valid | Wizard gates less strict than Save/HTML/server checks | Keep validation expectations explicit |
| APP-10 | All displayed text reflects new pricing sources | Some CSTM catalog/help and legacy no-email notes can be context-dependent | Review copy during next approved UI/export change |
| APP-11 | Documentation automatically reflects published UI | Source snapshot and CI presence guard only | Deployment verification/manual change log still required |

## 14. Validation and same-change maintenance

### Existing local evidence

Customer-master implementation local evidence is tracked in the current change log below. Browser tests use mocked data and do not prove tenant behavior. This document is source-derived, not a full acceptance test of the shared published browser.

Relevant focused test families: [tests](../tests) package-costs/custom-material/billing/payments/validation/Excel/clone/query contracts, [responsive browser suite](../e2e/responsive.spec.mjs), [Opportunity details flow](../e2e/tests/opportunity-details.spec.ts), [Equipment & packages flow](../e2e/tests/equipment-packages.spec.ts), [Costs flow](../e2e/tests/costs.spec.ts) (use the lean mock set in [mockApp.ts](../e2e/helpers/mockApp.ts)).

```powershell
node --test .\tests\dataverse-documentation.test.mjs
npm run test:unit
npm run build
npm run lint
npx playwright test -g "affected behavior" --reporter=line --workers=1
```

### Maintenance rule for every contributor

1. Read this file before changing frontend controls/state/calculations.
2. Update affected control inventory, formula/origin, validation/error/locking behavior, localization and persistence boundary in the **same change**.
3. Record tests and source/local/live status; keep unresolved IDs until verified.
4. If data/API/backend mapping changes too, also update [dataverse.md](dataverse.md).
   Backend/plugin changes additionally require [plugin.md](plugin.md); use it for authoritative formulas and registration rather than browser preview equations.
5. [Shared instructions](../.github/copilot-instructions.md) guide agents; [existing documentation guard](../automation/check-dataverse-doc.cjs) now checks both references.
6. App watch scope: all `src`(including CSS/generated/dev), public assets, e2e/tests, `.power`, package/lock manifests, entry HTML, Vite/TS/Playwright configs and guard/workflow/instructions. Broad scope is intentional; write "no behavior/persistence impact" with evidence when applicable.
7. [Workflow](../.github/workflows/dataverse-documentation.yml) runs on PRs/main pushes. The repository admin must require **Dataverse documentation / documentation** in branch protection to block merging a failed check. No GitHub setting was changed here.
8. Guard checks changed-document presence and rejects empty/deleted references; it cannot verify completeness or truth. Cosmetic edits alone are insufficient human-review evidence.
9. Published app changes outside Git are not monitored. Manual deployment entry is required; no automatic real-time rewriting is installed.
10. No credentials, personal/customer records or sensitive payloads in audit documents.

### Change log

| Change | UI / calculation / persistence impact | Evidence / deployment |
|---|---|---|
| Existing navigation fix | Sidebar New Request returns existing workspace; explicit New draft still resets | Local browser regressions passed; published identity unverified |
| Existing pricing feedback | Inline Save/HTML error and calculating states; no pricing formula change | Focused local tests passed; exact user's live pricing cause unresolved |
| Existing account inputs | Opportunity Account number/name preview; no API/persistence mapping | EN/FR regressions passed; UI-only by request |
| Customer master selection, current local source | Market-scoped Account search and Account-scoped Contact search; desktop pickers share a row and stack on phones; selected lookup IDs persist in draft and preset payloads; Contact details are read-only and server-derived | `npm run build`, `npm run lint`, `npm run test:unit`, and the three targeted Account/Contact Playwright regressions passed. Two metadata columns and both estimate lookup relationships are deployed and read-only rechecked in Dev; no plugin/API deployment, master-row import or app publication performed. Exact live values and runtime remain unverified |
| This reference,2026-11-04 | Added control/formula/source/gap inventory; extended same-change guard to app.md | Four guard tests passed, including real Git diff failure/success and empty/deleted documents;64 app links resolve; YAML/script syntax validated. No frontend/backend formula or live data changed |
| Plugin reference integration,2026-11-04 | Shared guard now checks plugin project changes separately; app requirement unchanged | Five guard tests passed; no UI/runtime behavior changed |
| Equipment & packages step spec, 2026-12-15 | Test-only: `e2e/tests/equipment-packages.spec.ts` with page object `e2e/pages/equipmentPackagesPage.ts` (extends `basePage.ts`, relative XPath) and four cases. `e2e/helpers/goToStep.ts` reaches the step by reusing step 1's `completeStep`. The spec runs serially on one shared page: step 1 is entered once in `beforeAll`, and `resetToEmptyStep` (Back to step 2, remove packages and equipment) runs in `beforeEach`, so no test re-enters earlier steps; shared valid data moved to `e2e/helpers/testData.ts` (also used by the step 1 spec). Positive flow: search and select one equipment and one package, Next reaches Costs (step 3). Negative flow: Next on an empty step shows "Required field." on equipment, then after selecting equipment shows "Required field." on package; each clears once selected. Package assignment ("Assign every package to at least one valid equipment unit.") is not exercised. Test 3 (2 equipment, 2 packages): reads the "Selected equipment" side-panel counter (2) and asserts each package's "Number of equipment" value and its "Customize equipment" tick boxes equal it (every package applies to every equipment). Test 4 (3 equipment, 3 packages): reads the "Selected equipment" and "Selected packages" counters (3 each) and each package's "Number of equipment" (3). `e2e/helpers/mockApp.ts` now returns three equipment (TEST123, TEST456, TEST789) and three packages (PKG001-PKG003) instead of one each. No UI behavior, calculation, Dataverse table/column or persistence change | Four mocked Playwright cases passed locally (Chromium, sequential); the step 1 spec also passed on the extended mock. Dataverse is mocked, so this does not prove tenant, plugin or pricing behavior. Not deployed |
| Costs step spec, 2026-12-22 | Test-only: `e2e/tests/costs.spec.ts` with page object `e2e/pages/costsPage.ts` (extends `basePage.ts`, relative XPath) and two cases. `goToStep(page, 3)` reaches the step by reusing the step 1 and step 2 positive actions once in `beforeAll` (serial, shared page); `resetToStep3` (Back to step 3, default time category, clear tax/freight/additional fields) runs in `beforeEach`. Test 1 (positive): default package card for one equipment (2.00 h, 100.00 rate, 200.00 labor, 50.00 material, 250.00 total), then Double Time, tax 10, freight 5, additional hours 3, material 20, misc 10 and scope text update the card live (175.00 rate, 350.00 labor, 407.50 total); Next reaches step 4 showing total additional cost 559.50 and total estimated cost 967.00. Test 2 (negative): tax and freight of -1 and 101 and negative additional hours/material/misc are rejected by native min/max validity and keep the user on step 3; invalid tax/freight shows "Enter valid tax and freight in Pricing & margin." with subtotal "�"; an empty Labor time category shows "Preview unavailable"; each recovers when corrected, then valid data reaches step 4. Known gap: Next on step 3 is not blocked by an empty Labor time category (required on Save/Submit only), so that is not asserted as a Next block. `e2e/helpers/testData.ts` gained `timeCategory` and `costs`; the mock's saved-draft snapshot in `e2e/helpers/mockApp.ts` now uses 2 h and 50 material so step 4 totals match step 3. No UI behavior, calculation, Dataverse table/column or persistence change | Two mocked Playwright cases passed locally (Chromium, sequential); ESLint and `tsc` clean. Dataverse is mocked, so this does not prove tenant, plugin or pricing behavior; step 4 pricing mocks are not extended. Not deployed |
| Create-estimate UI flow spec, 2026-12-14 | Test-only: `e2e/tests/opportunity-details.spec.ts` (step 1, Opportunity details) and `e2e/helpers/mockApp.ts` hold two cases ("test 1" and "test 2"; relative-XPath locators and actions live in `e2e/pages/opportunityDetailsPage.ts`, which extends the shared `e2e/pages/basePage.ts`; later steps will get their own page and spec files) inside one `describe` with `beforeEach` (open New request) and `afterEach` (hold Equipment & packages 3s); shared field data and helpers avoid duplicated steps. Positive flow: fills the Opportunity step, checks Lead Source name/email stay hidden until a source is chosen, then selects each source and asserts its labels and field state (Sales Lead Rep: "Repair Requestor Name/Email", read-only and pre-filled from the requestor profile; Technician: "Technician Name/Email"; Supervisor: "Supervisor Name/Email"; the last two empty and editable), enters valid data in Lead Source (with name and email) and all 13 other Repair request details fields (1.5s pauses), clicks Next to step 2 (Equipment & packages), then pauses 3 seconds. Equipment and package selection now belongs to the future step 2 spec and is not covered here. Negative flow: clicks Next on an empty Opportunity step and, for each field that blocks navigation (Opportunity Name, Branch, Equipment Type, Job Type), asserts the "Required field." message and invalid state, pauses 1.5s, enters valid data, asserts the error clears and pauses 1.5s; then clears Proposal language (defaults to the app language) and clicks Next, which shows an error on every required request detail. In order it asserts the message, pauses 1.5s, enters valid data and pauses 1.5s for: Lead Source ("Select a lead source."), Lead Source Name, Lead Source Email (empty and invalid), Supervisor (empty and whitespace-only), Work-centre request, Number of technicians (also rejects 0 and 5, allowed 1-3), Has it been approved?, National Account, Emergency, Customer budgeted, Paper type, Consultant involved?, Competing bids and Proposal language. Subcontractor cost (negative rejected) and Stated rate cost (inline message) stay optional but validated. Finally checks Next reaches step 2. Written against `feature/pilot-readiness` (merged into the Akshay_Automation_Test branch); the Next button selector is `.footer-next-action` and the mock adds `getRequestorProfile` and Lead Source choices. Optional `SLOW_MO` (ms) slows headed runs and raises the timeout to 600s; dropdowns are scrolled to the viewport centre before options are chosen. No UI behavior, calculation, Dataverse table/column or persistence change | Two mocked Playwright cases passed locally (Chromium). Dataverse is mocked, so this does not prove tenant, plugin or pricing behavior. Not deployed |
| Full-import presentation preflight,2026-11-05 | No frontend behavior or publication change; Option 1 remains a requested target, not live implementation | Read-only Dev/source audit found existing master data, 180,962 Equipment rows without Account lookups, unresolved employee/planner/site mappings and a missing referenced company/branch crosswalk. See [Dataverse readiness check](dataverse.md). No import, autofill implementation or published-app acceptance claim |
| Customer bulk pilots and runtime check,2026-11-05 | No UI controls, formulas, localization or frontend wiring changed by the importer; customer masters feed the already implemented local Account/Contact lookup source | Direct 10/500/1,000-Account batches passed exact read-back, yielding 1,511 verified Account source rows before the full Account/Contact run started. Full import and Contact live verification are not yet complete. Published `accountsearch` probe failed HTTP400/code `0x80040265`; deployed Drafts/pricing DLL hashes differ from local builds. No app/assembly publication. 33 importer and 5 documentation tests passed; these do not prove the live UI works. Sign-in organisation/currency/salesperson, organisation-filtered branch, planner/site and branch-to-Account/Equipment Option 1 autofill remains blocked pending authoritative mappings and coordinated rollout |
| Manual-completion target and import recovery,2026-11-05 | User approved autofetch plus editable missing values for all form/master fields, including explicit branch/organisation mappings; updates of existing shared values require confirmation | Requirement only, not implemented or published. Current customer fields remain read-only/imported-selection gated; do not claim the requested fallback works. Import reached 7,511 verified Accounts, then read-back failed HTTP401; renewing authentication verified the next 1,000 with zero additional writes (8,511 total). 35 importer tests passed, including read-only token recovery. Invalid source rows remain quarantined rather than guessed; source metadata must stay unchanged by future manual master edits |
| Import checklist and remaining Equipment preflight,2026-11-05 | No UI/data-wiring change; checklist is an external sanitized progress deliverable, not a new app control | Checklist updates after verified customer batches; 24,511 Accounts checkpointed at the live hook pilot, Contacts pending. All 60 Equipment source headers accounted for in read-only metadata preflight: 46 require typed validation, 5 raw preservation, 2 missing columns, 7 mappings to absent location/planner tables. No Equipment writes or app publication. 41 Python tests passed; full-source imports and approved editable writeback remain unfinished |
| Equipment staging and customer timeout recovery,2026-11-05 | No frontend control, formatting, validation or autofetch behavior changed | Full-source Equipment staging and bounded existing-record update source added; raw preservation does not make planner/site data available in the UI. New Equipment without an authoritative branch is deferred; existing branch/location preserved. Customer timeout reconciled 1,000 exact rows with zero writes, giving 31,511 verified Accounts; Contacts pending. Equipment preparation/schema/import outcomes must be recorded after execution, not inferred from implementation. Published app/manual master-writeback still outstanding |
| Equipment live preparation/schema/update evidence,2026-11-05 | No UI change or app publication; source metadata is not a new frontend data source | All428,400 Equipment source rows staged;320,030 passed and108,370 quarantined (numeric precision108,366; duplicate key4). Optional Equipment export-metadata Memo100000 and KOL String100 published and independently verified. Three existing-record batches verified45+50+25=120 rows with GUID/branch/location retained;45-row repeat read passed with zero writes.319,730 pending,168 missing-context and12 unverified-parent deferrals remain.53 Python tests passed. No claim that missing UI values, all Equipment, pricing/employees or manual writeback are now complete |
| Accelerated customer verification,2026-11-05 | No app control/data-wiring or publication change | Four bounded parallel read-only verification requests return the same source-mapped values; serial writes, identity/source guards and full read-back remain. Live500-Account read comparison8.67s versus3.54s is not a full-import ETA. Accelerated1,000-row pilot checkpointed38,511 total Accounts; Contacts pending.57 Python tests passed. Editable master fallback and updated lookup app/API publication remain unfinished |
| Further verified import batches,2026-11-05 | No frontend publication or UI change | Account report reached41,511 verified; ten further Equipment batches added354 verified existing rows (474 total), with branch/location/GUID retained and782 context/44 parent deferrals,318,730 pending and108,370 quarantines.58 Python tests passed. Contacts have no verified rows yet and are queued; checklist renderer now labels that explicitly when reloaded. All-data completion and published autofetch/edit/writeback remain unverified |
| Customer-independent local navigation,2026-11-05 | User approved Continue without Account/Contact while retaining Save/Submit requirements; branch/building/equipment type and step2 equipment/package gates unchanged | Five focused EN/FR Playwright tests passed, including reaching Review with blank customer email, retained inputs on Back, no draft writes, disabled Save/Submit and existing Account/Contact selection/read-only behavior. TypeScript/Vite build passed with existing chunk-size warning. Tests mock Dataverse; source change not published and no live-app acceptance claim. Importer contracts/master records unchanged; saved server pricing still requires a valid save |
| Required Lead Source header fields | Request step requires Lead Source, Lead Source Name and Lead Source Email. Name/email fields render after a source is selected; the English Sales Lead/Rep name label is “Sales Lead/Rep Name”; helper text explains this. Sales Lead/Rep uses authenticated caller `systemuser.fullname` and `internalemailaddress` as editable defaults; users may replace them. Defaults apply only after deliberate selection/profile resolution; manually edited fields survive pending profile resolution, and untouched fields still autofill. Supervisor and Technician require manually entered name/email. Lead-source values are cleared when switching to a manual source. Required-name and valid-email checks are unchanged. The shared saved-snapshot PDF template displays Requester (signed-in user), Repair Requestor Email, Type of Lead Source, Sales Lead/Rep Name, and Sales Lead/Rep Email, in that order, after Currency code and before Market. It resolves the choice label and uses final saved name/email, without repeating these fields later. Both email labels use the existing saved `re_leadsourceemail`; no separate Sales Lead/Rep email value exists. This applies to request-card PDFs and submission PDF attachments. The local choice loader maps `re_leadsource` to the verified Dev global choice `re_re_leadsourcechoice`. New requests and clones require a fresh selection; clones/presets intentionally do not reuse requestor-specific fields. | Local regressions verify prefill, the Sales Lead/Rep name label, editable controls, manual Save/Submit values, the exact PDF row order and values in the attached submission PDF, and preservation of an early edit while the profile is pending with autofill of the untouched field. PDF unit tests passed 3/3; focused browser regressions, production build and targeted lint passed; request-validation/PDF/email tests passed. Source only; no frontend publication or live UI/PDF/attachment verification. On 2026-12-14 both revised plugin assemblies were verified in Dev, but the corrected frontend mapping and PDF attachment flow remain undeployed. This is a partial, unsafe rollout: do not Submit until the coordinated flow and lock changes are reviewed and verified. Dev metadata returned English choice labels but no French labels. See `dataverse.md` and `plugin.md` for evidence. |