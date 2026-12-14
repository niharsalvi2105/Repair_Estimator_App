# Repair Estimator - backend plugins, calculations and registration reference

## 1. Scope and evidence

### PR #23 review fixes (local source; not deployed)

Changes in local source only. No assembly has been built for or registered in
any environment.

- **Single calculation handoff:** `DraftPlugin.Save()` no longer writes a
  trailing `re_calculatedon` marker. Execute's untagged `re_numberofequipment`
  update remains the only pricing handoff per save, which removes the duplicate
  full recalculation.
- **Zero catalog price:** `EstimateInputLoader` treats a catalog KONE row with a
  saved VK13 price of 0 and no selling-price override as having no unit selling
  price, so the engine uses the margin fallback. Previously it returned
  `PRICING_INPUT_INVALID`.

Local evidence comes from net8.0 copies of the net462 test projects, run
unsigned on Linux:

- All pricing tests passed, including the restored single-calculation counts
  (1/3/3, and 1 for custom lines).
- The new test `Catalog_KONE_with_zero_saved_VK13_and_no_override_uses_markup_fallback`
  fails without the loader change and passes with it.
- The Drafts suite passed after the save-marker assertion was updated to expect
  no marker.

### Partial Dev assembly rollout (2026-12-14)

The user reported updating both assemblies. Read-only Dev assembly-content
checks confirmed that `RepairEstimator.Drafts` and `RepairEstimator.Plugins`
match the current local Release DLLs. Both existing Custom APIs still point to
their respective plugin types in those assemblies. No ExportLockPlugin steps
were registered; the live review flow still has no PDF attachment or PDF
lookup, and the Share flow still subscribes to all export creates.

This is an incomplete rollout, not acceptance. A Submit using the newly
deployed PDF-only path may mark the request Submitted while the old review
flow sends an email without the PDF; it may also trigger the incompatible
Share flow. Do not submit requests or enable the workbook queue until the
coordinated flow, lock, app and permission rollout is reviewed and verified.
No live submission, new registration or flow update was performed by this
inspection. The user reported that nobody submitted a request after the
assembly update; this was not independently checked against business records.

With explicit user approval, both live flows were then updated surgically
after clean dry runs that showed no connection-reference changes. The Share flow
trigger now filters `re_outputmode eq 'share'`. The review flow gained four
actions: list the unique `submissionpdf` row, fail if it is not exactly one,
parse its payload, and fail if the PDF filename/content is invalid. The send
action attaches that PDF and the email body gains escaped Lead Source,
name and email. Recipients, Cc, trigger, connections and 27 other actions
were not changed. Both flows were read back as Started with the new trigger
filter and send dependency. This live patch intentionally omits the local
generator's estimate `re_exportrequest` expansion and queued-workbook branch,
because the workbook queue is disabled and that navigation name was not
verified. ExportLockPlugin steps remain unregistered; Submit does not depend
on them. No end-to-end submission has yet been verified.

The first live submission (request 0000000171) delivered an email with an
attachment that would not open: the stored payload was valid (`%PDF-1.3`),
but the send action received the base64 text instead of PDF bytes. The send
attachment was changed to `base64ToBinary(...)`, after a dry run showing only
that one changed field. With user approval, the request's run was resubmitted
and succeeded. Whether the resent PDF opens must be confirmed by a recipient.

### Lead Source name schema collision and PDF preparation history

Read-only Dev metadata confirmed `re_leadsource` uses global choice
`re_re_leadsourcechoice`. The local Drafts API and app mappings were corrected
from `re_leadsourcechoice`; the corrected assembly is deployed in Dev, but the
corrected app is not.
Metadata returned English labels only. The active export alternate key was
also read directly and contains `re_submissionkey`.
The local review-flow patch falls back to the English Lead Source option label
when French metadata is absent, consistent with the app and PDF; it has not
been applied to the live flow.
An in-memory preview against the current live review definition applied the
complete local operations to a copy: six added PDF actions and four changed
existing actions, with trigger and email parameters preserved and no
top-level dependency cycle. This is not a Power Automate validation or deploy.
Read-only Dev registration inspection found ten active synchronous
PreOperation Create/Update steps on the estimate, equipment, package, labor
and material tables, all at rank 1, and no ExportLockPlugin steps. Ordering
the proposed locks before these existing plugins requires a coordinated
registration plan; equal rank does not provide a verified order.

User-provided Dev metadata identifies `re_leadsourcename` as the read-only
virtual label of the `re_leadsource` choice. The local Drafts API now accepts,
validates and reads `re_leadcontactname` instead, as do the local app and
email flow mapping. The user supplied metadata confirming the replacement text
column is creatable and updatable in Dev. On 2026-12-13 the user reported
updating the existing Drafts assembly in place with the revised signed DLL.
The app push subsequently reported success; assembly identity, registration,
Dev record readback and the clearing issue have not been independently
verified. The email flow remains a separate deployment.
The local Release Drafts harness passed, including roundtrip and rejection of
the virtual field; 84 plugin integration tests passed. These use local fakes,
not the Dev service.

After the reported Dev assembly update, the user supplied a Submit error from
DraftPlugin, `RE-151|SUBMISSION_PDF_QUEUE_REQUIRED`. This is the fail-closed
path when a PDF is supplied but the export queue is not enabled. The response
reported that no submission was sent; no queue configuration was changed.

Read-only Dev flow inspection found the review email is triggered by Submitted
status and has no PDF attachment, while the Started share flow consumes export
row creation using a different payload. Local queue finalization is what
eventually sets Submitted, and its sending transition requires a workbook
URL. Queue activation alone cannot establish PDF delivery or finalization;
submission consumer, flow isolation, lock registrations and permissions are
still unverified. No activation or email was performed.

The user supplied Dev registration screenshots showing the
`re_EstimateExport` Custom API implementation under `ExportRequestPlugin`.
`ExportLockPlugin` has no visible child steps in that view; exact step
registration and enforcement remain unverified. Keep export disabled.
Subsequent read-only PAC FetchXML in Dev found the ExportLockPlugin type but
returned no `sdkmessageprocessingstep` records referencing it as event handler.
Its required lock steps are therefore a deployment blocker; no registrations
were changed.
The existing Share flow filter was previewed only, not applied. After a
browser metadata request returned HTTP 401, the user supplied a screenshot
showing the `re_estimateexport_submissionkey` key Active with a column
displayed as `submissionkey`; the column's logical name is not shown.
Read-only PAC metadata generation confirmed that the table contains the
String column `re_submissionkey`; key membership by logical name was not
independently queried.
An attachment-only surgical preview of the live review flow was also made;
it was not applied and does not yet include Lead Source email rendering.
A local surgical-operation generator now additionally prepares escaped
bilingual Lead Source details while preserving live routing and connector
aliases. Sixteen local flow tests passed; the generated operations have not
been applied or validated in the tenant.
A read-only connector invocation was denied for the agent user's missing
connection ACL. The user later reported that a manual test using the review
flow's same connection read zero matching export rows successfully; access to
an existing row and its payload has not been demonstrated.

PDF-only submission (plugin assemblies deployed; flows and app not deployed):
when workbook export is
disabled, Drafts validates Submit, invokes `re_EstimateExport` with
`submissionpdf`, then updates status in the same Dataverse transaction.
ExportRequestPlugin accepts this operation only as a nested Draft Submit with
matching estimate and PDF. It stores a PDF payload/hash under the existing
owner-scoped `re_estimateexport`, key `submissionpdf:<estimate-id>`, mode
`submissionpdf`, state `stored`, without linking the header or starting the
workbook queue. A duplicate key or invalid PDF fails closed. The review flow
source reads the unique stored payload and attaches it, while retaining the
linked workbook-queue path. The current live Share trigger must be isolated
to `re_outputmode=share` before any submission snapshot is created; live
review-flow edits must preserve its existing routing and connection bindings.
Registered locks, caller/flow permissions, existing-row payload access, data
retention, atomic rollback and end-to-end delivery remain unverified in Dev.
106 local export/integration tests, the Drafts harness and 46 focused frontend
and flow tests passed using fakes; no PDF email was sent during preparation.
Subsequent assembly deployment is recorded above.

After the corrected Lead Source choice mapping, the local Drafts harness,
87 plugin integration cases, 26 focused choice/email-flow tests, frontend
build and focused lint passed. These checks do not prove tenant behavior.

The user chose to reject all Draft Submit API calls without a PDF, including
legacy direct callers, rather than mark them Submitted without a deliverable
attachment. Local source now returns `RE-151|SUBMISSION_PDF_REQUIRED` before
draft writes regardless of workbook queue configuration; callers must supply
the PDF. The focused integration suite passed 87 cases with fake services,
including missing-PDF rejection for enabled and disabled queue configurations.
This is a breaking API requirement and is not deployed or tenant-verified.

### Lead Source Save in Dev (user-reported)

Dev returned `Unsupported draft field: re_leadsource` from the existing Drafts
plugin. Local source includes the field allowlist and validation. A signed
Release assembly was built locally using the existing key, and the Drafts
console harness passed. The user reported updating the existing assembly in
place and then successfully saving/calculating a draft. Assembly identity,
registration and saved values were not independently read back. The update
also contains pending PDF-submit logic; export plugin/flow deployment and
end-to-end PDF email delivery remain unverified.

### CMII variance measured against the suggested selling price (local source; not deployed)

Business decision (pilot): `re_cmiivariance = ActualCMII - SuggestedPriceCMII`,
where `SuggestedPriceCMII = Round((SuggestedPrice - TrueCost) / SuggestedPrice, 4, AwayFromZero)`.
Falls back to `Actual - Recommended` only when no positive suggested price exists.
Reason: the suggested price blends margins (labor/package cost at recommended
CMII, non-KONE custom material at its Unit Sell Price or material margin floor),
so comparing the whole job to recommended CMII produced negative variance even
when Sell > Suggested (e.g. Sell 420,000; Cost 213,802.14; Suggested 322,569.81;
Recommended 63.21% gave -14.12 pts; now +15.37 pts vs 33.72%). RE-101 margin
justification (PricingEngine.Validate and DraftPlugin.Submit) now applies only
when the selling price is below the suggested price. Only `RepairEstimator.Plugins`
changed (PricingEngine step 31); the Drafts assembly is unchanged. Local evidence:
177/177 pricing tests incl. a near-cost material scenario above/below suggested,
and the Draft harness. Existing saved rows keep old variance until re-saved.

### Coherent Draft pricing recalculation (local source; not deployed)

The Drafts Custom API suppresses pricing while it replaces header and child
snapshots, including the final tagged `re_estimatepath` update. It then writes
an explicit untagged `re_calculatedon` marker. This invokes the existing synchronous EstimateCalculationPlugin once at the final
coherent lifecycle point (in addition to any earlier batched attempt), so
`re_actualcmii`, `re_cmiivariance` and the displayed selling price always belong
to the same draft version.

This fixes stale margin results after a Draft Save, including the case where a
larger entered selling price and higher suggested price were displayed with
Actual CMII/variance calculated from the previous selling price. No formula
changes, API contract, schema, permissions, registrations or images change.
The signed Drafts assembly must be updated in place; the existing pricing
assembly can remain. Local Drafts harness coverage asserts one final
final coherent calculation per save, plus existing pricing-engine assertions
cover `Actual = (Sell - TrueCost) / Sell` and `Variance = Actual - Recommended`.
Source evidence does not prove deployment or live tenant behavior.

### Frontend-only two-decimal display

The UI now renders monetary/cost values to two decimals while continuing to
send and calculate with existing precise values. No plugin rounding, formula,
loader, snapshot or persistence contract changed: material prices/costs remain
ten-decimal capable and labor hours remain governed by the existing two-decimal
rule.

### Share message payload formatting (local source frontend; plugin unchanged)

The existing `re_EstimateExport` share command continues to require and persist
the same `message` string, unchanged by plugin validation or schema. The Code
App now supplies escaped email HTML for that string so the solution Outlook
flow preserves the user's paragraphs and lists. Raw text remains rejected when
blank or over 10,000 characters by the existing command contract. No API
dispatch, registration, permissions, locking, snapshot or export lifecycle
change is introduced.

### Optional CSTM material selling price (2026.16, local source)

Unit Sell Price is optional for CSTM catalog, manual KONE and manual Non-KONE
materials. Blank or numeric zero is normalized to no `re_sellingprice` override;
it is never used as a zero selling amount. A positive entered value remains an
override and is rounded to ten decimals. Catalog lines continue to use saved
VK13 through their separate source-price path. Manual/classified lines without
an override use the regular landed-cost/material-margin route; an itemized
manual KONE line with no selling price therefore does not receive a special
KONE selling contribution. An explicit positive override keeps the existing
itemized KONE 10% markup or the Non-KONE direct-price route. True cost never
uses the selling-price override. Output version is `2026.16`.

Excel import, UI blur and Drafts Save round entered material cost, cost override
and selling price to ten decimals, and custom labor hours to two decimals,
using midpoint away from zero. Normalization precedes child validation and
calculation; raw out-of-range values and positive values rounding to zero
still fail. Quantity, trusted catalog source/configuration values, formula
precision and two-decimal currency outputs are unchanged. The Drafts API
requires the existing precise-cost/selling-price decimal schema for manual
precision or price; no plugin registrations, images, permissions or locks
change. Local engine and synthetic pipeline tests cover source behavior, not
deployed behavior. Deploy the matching frontend and both signed assemblies
after verifying schema; existing estimates require explicit recalculation.
No tenant changes or deployment were performed. The labor change requires no
schema migration; existing `re_estimatelaborline.re_hours` retains two decimals.

Validation evidence: the full local Drafts harness passed, including blank and
zero optional selling prices, positive override retention, midpoint rounding,
hours, material costs and catalog overrides. All 173 pricing/integration cases
and seven focused CSTM browser scenarios passed. These checks do not prove
tenant schema, plugin registration or deployed runtime behavior.

### Required estimate Job Type (local source)

Drafts Save and Submit reject missing or malformed `jobTypeId` before writing;
the existing reference lookup continues to require an active `re_jobtype` row.
The `re_repairestimate.re_jobtype` lookup is unchanged, and legacy drafts can
still be loaded without a value. Direct Save/Submit callers must now supply a
valid Job Type. Pricing formulas, registrations, images and permissions are
unchanged. Synthetic pipeline tests passed; the Drafts assembly has not been
deployed or verified against the tenant.

### Request-level Tax/Freight contract (pricing 2026.14, local source)

Draft Save makes `re_usetax` and `re_freight` optional request fields. Omitted,
blank or null values are written as decimal zero; supplied values remain
percentage inputs in the Draft API and are divided by 100. Pricing 2026.14 no
longer falls back to Branch, Province or `DEFAULT_USE_TAX` /
`DEFAULT_FREIGHT`. It applies the persisted request pair to standard package
material, ordinary CSTM package material, eligible itemized material,
additional material and miscellaneous. Package-priced KONE keeps zero
additional tax/freight and aggregate KONE continues to use its dedicated
selling parameters. Standard 5%/14% constants were removed from true-cost and
stated-rate-material paths.

This changes Pricing Engine outputs and bumps `re_calculationversion` to
`2026.14`; no custom API registration, image, schema, permission or locking
change is required. Deploy the signed Drafts and Pricing assemblies together
with the frontend. Local evidence: 164 .NET pricing/integration tests, the full
Drafts harness, build/lint/225 Node tests and 19 focused browser scenarios
passed. No assembly deployment, historical recalculation or tenant acceptance
was performed.

### Planner Group lookup query type fix (local source, not deployed)

Draft Save's Planner Group parent filter now passes the raw branch `Guid` to the
Dataverse lookup condition instead of an `EntityReference`. The real Dataverse
SDK requires `System.Guid` for `re_mainbranch` comparisons and rejected the
previous value before the scope query could run. This fixes the reported
`expected argument(s) of type System.Guid but received
Microsoft.Xrm.Sdk.EntityReference` failure for mapped subbranch equipment saves.
The synthetic Drafts service now rejects EntityReference values for this specific
lookup filter so the test harness cannot hide the real platform type requirement.
No payload, formula, registration, permission, schema, locking or export behavior
changed. Local Planner Group and Drafts regression validation is required; no
plugin deployment or live tenant save was performed.

### Workbook policy corrections (pricing 2026.13, local source only)

Pricing 2026.13 implements three Finance-approved changes from the supplied
calculation reference: CSTM Non-KONE landed cost is repriced with
`1 - max(MATERIAL_MARGIN_FLOOR, recommended CMII)`, positive AM and BD payouts
from $500 through $5,000 use a $75 minimum, and stated-rate true cost uses each
saved custom labor line's rate while package/additional labor keeps the
estimate mechanic rate. The previously proposed 65% Escalator fallback was
explicitly retained as "current behavior": 65% is not hard-coded; the material
floor remains Dataverse data. SPIF and separate over-$5,000 incentive formulas
remain unimplemented because the source rows are not supplied. Focused local
pricing tests cover these three changed paths. No tenant calculation,
registration update, schema change or deployment was performed.

### Transparent catalog version 2 (2026-11-17, local source, not deployed)

`partcapabilities`/`partcatalog` retain their existing dispatch but now identify
`catalogVersion: 2`. Part search no longer filters master classification, state
or effectivity. Empty search is supported; number/description/name matching,
part-number/GUID ordering and 20-row paging use `partPage`/`catalogCursor` and
return `more`/`nextPage`/`nextCursor`. Invalid continuation/wildcards fail
explicitly. Effective, enabled, compatible market currency/conversion
configuration remains required; no exchange-rate default is invented.

Catalog results include nullable raw/converted values, server-generated source
details and diagnostic codes, rather than failing an entire search on an
incomplete row. Native GUID selection identifies the chosen record even when
source keys overlap. User-selected estimate KONE/Non-KONE no longer has to match
the master's classification. KONE markup is exactly 10% of effective selling
price; Non-KONE rejects markup. Existing package-priced/legacy aggregate
isolation, whole quantities, permissions and estimate locks remain.

Save permits estimate-only completion of unusable cost, missing description/UOM
and unusable selling price; completed pricing must be positive, bounded and
within precision. Trusted usable costs/descriptions/UOM still override client
values. Original zero/missing VK13 is retained separately from `re_sellingprice`.
Incoming `catalogDetails` is ignored; the server snapshots its own source
observations in new optional `re_catalogdetailsjson` Memo (capacity 20000).
Ordinary saves retain source evidence; reselection/clone explicitly refreshes.
Selected classification changes do not rewrite the Spare Parts master. Explicit
manual-to-catalog transitions clear the old material pricing mode.

Pricing 2026.11 accepts a positive completed catalog selling price even when
saved VK13 is zero/null and uses it for the selected KONE or Non-KONE selling
contribution. Internal costs are unchanged by markup. New diagnostic snapshots
require completed prices and fixed KONE markup; historical snapshots without
the Memo retain their existing calculation interpretation until explicitly saved.
Frozen exports capture the Memo through existing all-column snapshot capture;
no registration/images, API registration, privilege, lock or delivery change.

Rollout prerequisite: publish `backend/catalog-transparency-schema.json` and
release coordinated Drafts/pricing/frontend. The current Dev capability has no
version-2 marker and Dev lacks the Memo; the new client correctly refuses the
older API. No deployment, historical migration or master activation occurred.
Focused local Drafts catalog cases and three pricing integration cases passed;
the latter cover zero source VK13, completed price, cost isolation and frozen
diagnostic export. These are synthetic checks, not tenant acceptance.

### Planner Group equipment scope (local source, not deployed)

Draft Save now resolves the selected Branch's `re_branchnumber` against active
`re_plannergroup.re_subbranchcode` rows. A single `re_mainbranch` parent expands
the allowed matched-equipment scope to that parent Branch and all active
subbranch Planner Group IDs under that parent; equipment lookup validation
accepts either an in-scope `re_branch` or `re_plannergroup` lookup and still
checks active status and exact equipment number. No active subbranch mapping
keeps the existing selected-Branch-only rule. Missing branch number, multiple
parents, missing/inconsistent group rows or an out-of-scope Equipment record
fail explicitly. Existing labor-rate reads remain filtered to the estimate's
selected Branch.

Affected existing columns are `re_branch.re_branchnumber`,
`re_equipment.re_branch`, `re_equipment.re_plannergroup`, and
`re_plannergroup.re_subbranchcode`, `re_ismainbranch`, `re_mainbranch`.
`re_plannergroup` is a read-only scope source, not an estimate snapshot or
master-data write target. Draft API dispatch/payload, formulas, registration,
images, estimate locks, persisted schema and export lifecycle are unchanged.
The app user and Draft API caller need Read access to Planner Group and
Equipment; non-admin privilege coverage is not verified.

The live table/schema was read-only verified in BLA- America CNO Dev, and the
table is now included as a local app data source. Local tests cover parent and
sibling acceptance, unrelated equipment rejection, ambiguous mapping and
branch-only fallback. The user reported the Equipment Data load flow was
running; it was not inspected, modified or restarted, and no live equipment
selection was validated. No app publication or plugin deployment is claimed.
See the app and Dataverse references for the user-facing contract and exact
table mapping.

The local pricing integration-test fixture now seeds its synthetic Branch
with `re_branchnumber = SYNTHETIC`, satisfying the resolver's documented scope
prerequisite so unrelated integration assertions can run. This is test data
only; plugin runtime behavior and production Dataverse records/schema are
unchanged. The pricing VSTest project passed 157/157 tests, and the DraftTests
console harness passed. No plugin deployment or live scope verification is
claimed.

### Review-email design update (Dev flow saved, OFF)

The existing submitted-estimate flow now contains the redesigned bilingual HTML and renders only the selected language's template segments and repeated-row templates. This changes neither plugin code nor the Submit, pricing, snapshot, locking, registration or export contracts. The flow remains Stopped; actual run duration, email delivery and mail-client rendering have not been verified. See the app and Dataverse references for deployment and acceptance details.

### Estimate PDF sharing queue (local source and Dev API deployed)

`re_EstimateExport` now accepts operation `share` before the export automation
configuration gate. The caller's normal Dataverse access is used to load the
estimate, and only Draft/Submitted/active records are accepted. The plugin
validates semicolon/comma recipients, a PDF filename and valid PDF signature,
bounded subject/message/base64 payload, then creates a standalone
`re_estimateexport` row with `re_outputmode=share`, a unique submission key,
payload hash and Pending state. It does not set `re_exportrequest`, increment
the estimate lock, recalculate, submit, or change child rows. The outbox lock
plugin authorizes this trusted create through the existing `re_EstimateExport`
shared variable.

The existing solution flow **Send an Email Estimate** was converted to read the
queued payload and send its binary PDF through the verified
`re_sharedoffice365_16ea3` connection reference. This removes the app caller's
Logic Flows connection ACL requirement. The existing export lifecycle
transition API is not used for share rows. Local and Release 175-test
pricing/export suites passed. A real queued PDF caused solution flow run
`08584047822008724052513611117CU18` to succeed with an `application/pdf`
binary attachment. The standalone prototype flows were disabled; this email
flow remains Active in `RepairEstimatorApp`.

### Material row identity and selling-price verification

Local Drafts `BuildLines` preserves existing material row IDs but generates a new GUID for each new row; `Load` returns that server ID and `re_sellingprice`. The former frontend ID-only response check could therefore report a missing selling price even when a new row retained it. Local frontend verification now accounts for server-assigned IDs and still rejects mismatched prices. This identifies a source-level cause of false alarms, not the actual persistence result or deployed assembly revision for the reported live draft. No plugin code, registration, schema or assembly was changed for this correction; read-only capability availability does not prove saved prices or calculation behavior. See the app and Dataverse references for local tests, unknown frontend publication status and live acceptance gaps.

### Catalog prerequisite resolved in Dev; CSTM client change

The deployed catalog capability requires compatible `re_sparepart`, `re_partpricingconfiguration` and `re_estimatematerialline` schema, including the optional precision-10 Decimal `re_sellingprice`, plus an enabled market pricing configuration. The missing column caused the generic configuration-unavailable result. It has been published in Dev with the approved bounds; subsequent deployed `re_DraftEstimate` `partcapabilities` reads returned available for all three markets. This supersedes earlier statements below that the Dev column is missing. Search, material save and caller-specific access still need live acceptance.

No plugin implementation, formulas, registration/images, permissions, locks or API dispatch were changed or deployed for this fix. The CSTM package-level selector and normalization are frontend source changes using the existing all-equipment draft contract; historical submitted/export-locked assignments are not migrated. See the app and Dataverse references for expected behavior and deployment status.

For merged-code regression coverage, old synthetic backend fixtures were updated to supply a valid Account and to expect explicit zero tax/freight and the current missing-email error rather than obsolete defaults/messages. The existing required-Account validation was not bypassed. All 156 xUnit pricing/integration cases and the Draft service executable passed locally after those fixture corrections. Mocked tests do not establish which source revision is deployed or prove tenant calculations, and no existing estimates were recalculated.

### Submitted-estimate HTML review automation (Dev definition saved, OFF)

The existing solution flow `Send an Email Estimate` (`dcae3756-54d7-f111-a05d-00224809bc74`) now builds a complete EN/FR inline HTML email from saved estimate header/child snapshots, without workbook/file actions or attachments. It is saved but deliberately Stopped, with a requester-selected test mailbox configured outside source templates. No backend assemblies, API dispatch, formulas, loaders, locking, registration/images, permissions or schema were changed for this integration.

The existing Drafts submit contract is unchanged: Save persists header/children, Calculate stores pricing, and direct `Submit` validates the saved Draft and updates `re_estimatestatus=126110002` plus `re_submittedon`. The export configuration was read as disabled; it was not enabled or modified. The flow therefore subscribes to **Modified = 3**, status-column filtering and Submitted status, rather than assuming app submission inserts a new header. A later change to the export-enabled lifecycle requires separate trigger/duplication acceptance; this flow does not replace or activate export delivery.

Saved header prices/costs/CMII remain authoritative, even if an older deployed pricing assembly produced them. Package cards are saved-component previews with standard 5%/14% package isolation, current CSTM rates and KONE package-cost/final-price separation; billing uses cents/remainder. Missing pricing/incomplete child snapshots/retrieval/token failures terminate without sending. No error-contract or idempotency column was added. Status rewrites, redelivery and manual run resubmission can duplicate delivery; disabling automatic Outlook send retries is mitigation only.

Nine local synthetic renderer/contract cases passed, including all 111 tokens and EN/FR escaping/clears, exact identifiers, six labor combinations/25 materials, package/billing math, guards and unique action names. Offline validation and Connected Dataverse/Outlook preflight passed. Live save rejected an initially duplicated nested action name that offline validation missed; this is now guarded. Generic-writer reference-format failures were resolved with a validated, ETag-conditional clientdata-only update using the existing solution storage shape. Readback verified the saved definition, unchanged owner/solution membership and Stopped management state. No business estimates were submitted, email sent, app/plugin published or runtime delivery/client rendering established. Missing optional Selling Price schema and pending pricing 2026.10 deployment remain separate prerequisites, not resolved by this flow. See the app and Dataverse references for mappings, source commands and acceptance gaps.

### Standalone mailbox notification automation (Dev, trigger corrected)

The requested Inbox-to-Teams test flow was created in Dev and its membership in `RepairEstimatorApp` verified. Flow `c38153e4-bff7-472e-85d8-bee3dd650f71` uses Outlook V3 plus a Teams Flow bot chat, with new dedicated solution connection references. After the user's recurrence validation error, live connector metadata confirmed a notification-based trigger; a surgical edit replaced the incorrect scaffolded polling type and removed recurrence settings. Corrected validation/live save/readback passed and the flow was already Started by the user; no runtime email/delivery test was performed. Full behavior and deployment evidence are in the Dataverse reference. No plugin binaries, dispatch, registrations/images, permissions, pricing, locks or estimator export lifecycle were changed; existing export automation was not enabled.

### Standard-estimate additional tax/freight edits (historical 2026.10 source; superseded by pricing 2026.14)

Draft Save no longer replaces standard-estimate `re_usetax`/`re_freight` with 0.05/0.14 after writing packages. Existing validation still converts entered 0-100 percentage values to stored fractions and preserves explicit zero. The loader now resolves existing estimate/province/branch/parameter rates on both paths instead of forcing standard rates globally. Pricing 2026.10 uses those rates for additional material and miscellaneous costs; additional labor remains untaxed. Standard package tax/freight continue using the explicit fixed constants (5%/14%) in cost and stated-rate formulas, leaving their package subtotal unchanged. CSTM rate-sharing and KONE selling behavior are unchanged.

Affected outputs include additional costs, aggregate tax/freight amounts, true cost and consequent suggested pricing/CMII; package estimated cost for standard packages remains unchanged. CalculationWriter continues saving resolved rates in existing header fields/aliases. No schema, API dispatch, registration/images, permissions, lock or export lifecycle changes. Existing frozen snapshots capture the saved header rates/results without new export mappings. No historical recalculation or tenant deployment performed; coordinated Drafts/pricing/frontend rollout is required.

Local evidence: 58 focused pricing-engine/integration cases passed. The new fake-pipeline case Save/Loads 8%/20% and then zero through the real Drafts/loader/writer: standard package cost remains 319; with additional material 100 and miscellaneous 50, total true cost is 511 at 8%/20% and 469 at zero. A new engine case also verifies unchanged package/additional labor costs, changed additional totals and correct tax/freight deltas. An initial assertion held the fake pipeline's replaced header object; reading the current saved row corrected the test. Local mocked evidence does not establish deployed behavior.
### Manual customer phone validation (local source only)

`ResolveCustomerSelection` validates the manual phone fallback before writing
`re_customerphone`: a nonempty value must contain a digit and may contain only
digits, one leading `+`, spaces, parentheses, hyphens and periods, within the
existing 50-character limit. Null and empty remain valid because phone is
optional. A nonblank linked Contact telephone/mobile value remains
authoritative and is not modified or validated as user-entered data. Invalid
manual values fail the Draft API before estimate creation/update. No columns,
API payloads, lookups, permissions, registration, pricing or export behavior
changed.

The focused fake-pipeline test passes for alphabetic/punctuation-only and
whitespace-only rejection before Create, plus formatted-number persistence.
The local test used `SignAssembly=false` because the private key is absent; the
full legacy harness remains blocked earlier by its Account-less `TestChoices`
fixture. No signed build, deployment or tenant verification occurred.
### Unlisted KONE materials (local source, not deployed)

Drafts accepts `pricingSource: "manual"` with `partType: "kone"` for an estimate material without a catalog lookup, source snapshot or VK13 field. Positive `unitCost` and optional positive `sellingPrice` are limited to 1000000000 and ten decimal places; markup is exactly 10%. Blank/zero selling price is stored as no override and uses the regular margin route. A positive selling price affects the KONE suggested price, not true cost. Existing package/aggregate KONE exclusions still apply. Deploy the updated signed Drafts and Pricing assemblies with the frontend; no new API registration, permissions or metadata is needed where the pricing fields already exist. No tenant change performed.

The local unsigned integration test verified Save, Load, changing sell price without changing true cost, the 10% pricing contribution, and rejection of a snapshot carrying a catalog VK13 amount. The focused run passed 59 pricing and integration tests.

### Catalog selling-price overrides, pricing 2026.9 (local source, not deployed)

The current local Drafts API also accepts optional `unitCostOverride` for catalog material lines with server-owned details snapshots. It validates a positive amount up to 1000000000 at precision 10, persists the effective cost to existing `re_unitcostprecise` and updates existing money and extended-cost fields through the normal Save path. The catalog amount remains frozen in `re_catalogdetailsjson` and the raw source snapshot is unchanged. An omitted override retains the saved effective cost on ordinary saves; catalog reselection resolves current defaults, and the client retains an explicit cost override when cloning. Pricing already reads `re_unitcostprecise`; no pricing formula or loader change is required. The focused Drafts catalog executable tests source preservation, invalid override rejection, retention and reset. Deploy the updated Drafts assembly with the frontend; no registration or schema change for this feature, and no deployment or tenant write was performed.

Draft material input/output adds optional decimal `sellingPrice`, stored only in optional estimate material `re_sellingprice`. Trusted `re_unitpriceprecise` remains the read-only converted VK13 snapshot; source cost/price, currency, conversion and master classification ownership are unchanged. Only a selected catalog line with a positive trusted VK13 snapshot may receive an override, positive through 1000000000 with at most ten decimals. Legacy/unclassified, manual and package-priced lines reject supplied selling prices. An omitted/null value on the same saved catalog line preserves its existing override; a new/reselected line without an override defaults to its trusted VK13. Explicit override refresh/clone uses current catalog validation while keeping the entered override. Catalog schema capability checks now require the new Decimal at precision ten.

The estimate loader supplies override-or-saved-VK13 as the effective unit selling price. Pricing 2026.9 preserves true costs, median cost-based diagnostics, tax/freight cost amounts and quote actual-CMII semantics. Itemized KONE selling contribution uses effective price times quantity plus existing applicable tax/freight/markup. As separately approved, positive-priced Non-KONE catalog snapshots now replace their cost-based margin contribution with quantity times effective price plus applicable tax/freight, without KONE markup; mixed KONE/Non-KONE contributions are counted once. Manual Non-KONE and legacy aggregate/package KONE behavior remain unchanged. Previously saved Non-KONE catalog records with positive VK13 change suggested pricing on an explicit recalculation after rollout, even without an override; no historical estimates are automatically recalculated.

Frozen export rows retain both trusted VK13 and override through existing all-column snapshot capture; submission workbook detail labels distinguish them. Original fixed material worksheet cost cells remain costs, not selling prices. No dispatch, registration/images, permissions, lock or delivery-lifecycle changes. Publish `backend/material-selling-price-schema.json` before coordinated Drafts/pricing/frontend; workbook Office Script publication remains a separate release step. Source only, no deployment or tenant writes.

Local evidence: 56 pricing-engine cases passed, including mixed catalog selling contributions with unchanged true cost. Six focused pricing/integration cases passed, including two new KONE/Non-KONE loader-to-saved-output/default/frozen-export cases. The focused catalog executable passed Save/Load, omission preservation, explicit reset, spoofed VK13 rejection, limits/precision and refresh behavior after adding the required synthetic Account fixture. The new integration fixture initially retained the manual pricing mode; clearing it to model a catalog snapshot made the intended path valid. Frontend/build/browser evidence is in the app reference; no tenant or non-admin acceptance is claimed.

### Latest Dev backend deployment following optional-location failure

The reported `re_DraftEstimate` exception was raised by the older deployed Drafts implementation; the local optional-location change had not been released. Read-only preflight confirmed the previous Drafts content hash `1ac5903cc3455438ce900e7076de0053cd5230f3aca3f6252853ed4dfe8d0506`, the missing French-clear/material-equipment fields, and ApplicationRequired location metadata. The user approved the full latest backend deployment rather than an isolated hotfix.

The three additive fields were published and verified first, and `re_repairestimate.re_buildingname` was changed to RequiredLevel None with MaxLength 300 retained. Existing signed assemblies were then updated using content-only ETag-conditional PATCH and full binary readback: Drafts SHA-256 `945c79fc681eb47582f97b71c2d9ffc4f091d8bb8d2377eabf11d8e42679d957`; pricing/export assembly SHA-256 `1ed02e9bcc0fab3ba8cb701d799893b8fa6bdb511d0151d6814b5e0ed3f0b1ed`. Names, versions, signing tokens, isolation/source modes, plugin types, steps, images and Custom API registrations were checked unchanged. Private pre-deployment assembly/schema/registration backup is outside the repository. No existing estimate or master business records were changed by this deployment.

Twelve focused fake-pipeline optional-location/custom-description/equipment-link cases passed. A broader export selection passed 35 cases and failed two older export fixtures at their missing Account prerequisite; those fixtures were not changed and their intended export assertions remain unverified. Live nonpersisting validation used valid configuration and a deliberately missing Account: blank location reached the Account guard, while 301 characters reached the existing length guard. Both requests failed before Create; this confirms the deployed location validation path, not a successful user Save/Calculate/Submit or non-admin authorization. Email remains mandatory. Frontend publication succeeded; Office Scripts were not published and export automation remains disabled. This deployment section supersedes earlier local-only statuses for the released backend/schema changes, not their outstanding acceptance/export evidence.

### Catalog classification data correction (2026-11-10)

The authorized Dev correction changes only Spare Parts master `re_sparepart.re_parttype`: case-insensitive KM prefix on the exact Part Number means KONE; other nonblank numbers mean Non-KONE; blanks are reported and skipped. Existing estimate material snapshots are excluded. The Material importer and schema ownership description now use this rule instead of classifying all source rows as KONE. No plugin dispatch, calculation formula, loader, registration/image, permissions, lock or export lifecycle code is changed or deployed.

The existing catalog type filter will use corrected master classification for subsequent selections. Old saved snapshots are not migrated or recalculated; an explicit catalog refresh still follows existing server validation and may reject a changed type. Six focused local importer tests passed; Dev migration completion/readback is recorded in the Dataverse reference. Existing import contract fingerprints require fresh staging after the source change.

### Equipment-linked custom-cost import contract (local source, not deployed)

Draft labor/material DTOs accept optional `equipmentNumber`, resolved by exact number against the desired estimate-equipment snapshots and the line's CSTM package subset. Unknown/cross-package equipment is rejected. New equipment snapshots receive IDs before line construction; lookups always reference estimate snapshots, never master Equipment. Omission preserves a prior association (and fails if its equipment was removed), while explicit empty text clears it. Load rejects dangling/cross-estimate references and returns exact equipment numbers. Pricing continues to count every custom line once; no rate/formula changes, new API dispatch, registration/images, master writes, authorization or lock bypass.

Material lines require the additive optional `re_estimateequipment` lookup from `backend/custom-material-equipment-schema.json`; labor uses the existing lookup. Deleted cost lines are removed first, desired equipment/packages/lines are written next, then obsolete equipment/packages are deleted, so cleared/reassigned retained rows do not violate Restrict relationships. The existing 1000-operation and 200000-byte request limits still apply. KONE imports use approved catalog IDs with refresh requested; `PartCatalog.Apply` remains authoritative and manual Non-KONE pricing is unchanged.

`ExportSnapshot.Capture` now freezes a derived `re_equipmentnumber` cell on linked labor/material export rows by resolving the raw lookup ID against this estimate's captured equipment. Missing/cross-estimate references fail explicitly (`RE-145|EXPORT_LINE_EQUIPMENT_INVALID`); lookup labels are not treated as identities. Existing payload schema and total/delivery lifecycle are unchanged. FillEstimate writes the number in original custom material/labor equipment columns; FillSubmission includes the number in Details. Unassigned rows retain estimate scope. No persisted equipment-number column is added to cost tables.

Local evidence: twelve focused fake-pipeline cases passed, including three new cases for new-equipment links, Save/Load, omission/clear, invalid equipment/package subsets, dangling-reference rejection and exact frozen export numbers. All 74 selected frontend/parser/contract/clone/allocation/workbook/documentation tests, build/type-check/lint and six mocked browser cases passed. No live schema verification or deployment; publish the material lookup first, then coordinate Drafts, pricing/export capture assembly, frontend and Office Scripts. Existing French clear-marker prerequisites remain.

### French clear-state persistence (PR #9 correction, local source)

CSTM snapshot Save maintains optional Booleans `re_customnamefrcleared` and `re_customscopefrcleared` on `re_estimatepackage`: supplied empty French text sets its marker, nonempty text resets it, and null/omitted text preserves the prior marker/text. Load serializes marked null translations as `""`, not missing/null, so clients and cloning retain intentional clears. Standard/T&M text remains server-derived; absent historical markers preserve existing fallback. Existing export snapshots capture the Booleans; both Office Scripts suppress English fallback for marked fields. No pricing, dispatch, registrations/images, authorization or locking changes. Publish both columns from `custom-translation-clears-schema.json` before coordinated Drafts/frontend/Office Script deployment. No backfill or tenant writes performed.

Local validation passed: nine focused backend cases (including French clear/Load/omitted-update/restore), 54 selected unit/contract/clone/workbook/documentation tests, ten mocked EN/FR browser cases, build/type-check and changed-source/test lint. No deployment or tenant certification. Historical null translations remain ambiguous and cannot safely be marked as intentionally cleared.

### CSTM editable description snapshots (2026-11-10, local source)

Draft Save now applies supplied `nameEn`, `nameFr`, `scopeEn`, `scopeFr` only to a trusted CSTM package snapshot, after loading/copying the master/prior snapshot. Names are bounded to 500 characters and scopes to 10,000; null/omitted values preserve prior/master text and empty strings clear the column. Draft output normalizes absent English name/scope to empty strings for the frontend contract. Existing `re_estimatepackage` localized name/proposal-scope columns are reused; no master writes, new columns, dispatch/registration/images, permissions, numeric formulas, locks or export-lifecycle changes. Existing snapshot exports consume the edited text.

Nine focused backend cases passed, including five CSTM snapshot/limit cases covering Save/Load/clear, unchanged master names, standard-package override rejection and 500/501-name plus 10000/10001-scope boundaries; four existing optional-location cases also passed. Build/type-check/lint, 38 frontend contract/clone/export/documentation tests and four mocked EN/FR/light/dark mobile browser cases passed. Selected legacy custom pricing-path tests still have unrelated missing-Account fixture failures. These local checks are not tenant certification; source only, no deployment or tenant verification, and the coordinated frontend/Drafts update remains required.

### Optional location and required email (2026-11-10, local source)

`DraftPlugin.Save` now validates `building` as optional text (300 characters after trimming), writing null into `re_repairestimate.re_buildingname` for empty/whitespace input. This also clears prior descriptions on update. Shared Save/Submit validation no longer rejects a missing description; response serialization returns an empty string for absent stored values so frontend Load/Save/Submit/clone contracts remain string-valued. Opportunity preset validation similarly accepts blank location text with the existing length bound. Customer email remains required, maximum 100 characters, with existing syntax checks and master/manual precedence unchanged.

No API dispatch, source-location loader, pricing formulas, authorization, registration/images, locking or export lifecycle changes. Blank descriptions remain blank in downstream snapshots/exports. All 11 focused backend cases passed for null/empty/whitespace location Save/clear/Load/Submit, 300/301-character limits, presets and required-email rejection. All 37 selected frontend contract/clone/export/documentation tests and 14 mocked EN/FR browser cases passed, including a blank-location lifecycle and a blank export with contact email retained. Production build/type-check and changed-source/test lint passed. These local/fake-pipeline checks do not prove tenant behavior.

Local implementation only: no assembly/frontend deployment, tenant schema/data changes or live verification; tenant-level required rules and external automation are unverified. Earlier mandatory-description documentation below is historical and superseded.

### Account source-location defaults (2026-11-07, source correction)

Subsequently deployed to Dev in `RepairEstimatorApp`: signed Drafts assembly SHA-256 `1ac5903cc3455438ce900e7076de0053cd5230f3aca3f6252853ed4dfe8d0506`, full content readback verified, with existing signing/version/type identities and solution membership preserved. Guarded ETag update retained registrations. The matching published frontend bundle `index-eXQteb7d.js` was observed in a fresh tab; one live Account/Branch defaults pair matched independent native source-metadata reads and appeared/autofilled in the unsaved step-1 UI. No business/master writes, Save/Submit, email or pricing recalculation. Teammate/non-admin access remains untested.

`DraftPlugin.SearchMasterRecords` retains Account/Contact identity, market, active-state, eligibility and primary/truncation policies. Its Account-and-Branch defaults now load exact SAP location number / source `Location.Name` pairs from linked active Equipment's existing `re_sourceexportmetadata`, verifying the raw number against `re_functionallocation`. Equipment Description is not a location name and is no longer used by this defaults loader. Duplicate number/name pairs collapse across Equipment pages; same names at different SAP numbers remain separate options.

The API adds `locationOptions` and `locationNamesUnavailable`; legacy lists remain populated from the pairs. Scans are bounded to 20 location choices / 2,000 Equipment rows (100 per page, deterministic number/GUID ordering). Missing/inconsistent raw pairs, overlong names and incomplete lists disable inferred defaults via explicit response flags; malformed/oversized import metadata throws a standard plugin error. The coordinated frontend rejects old defaults responses lacking the new pair contract instead of silently using Equipment Description.

No formulas, Save/Submit resolver, snapshots, locks, registration/images, permissions or export lifecycle changes. The chosen source name uses the existing 300-character estimate building-description snapshot; no SAP location reference is persisted and no master writes occur. Missing imports/conflicts remain directory gaps. Local signed Drafts/test build and focused defaults cases passed, covering source-name precedence, duplicate pagination, same-name locations, missing/mismatched/malformed metadata, length/result/scan limits and unchanged Contact scope. Six frontend contract cases, eight mocked browser cases, frontend build/type-check, changed-source lint and five documentation checks passed, with a further missing-source-warning browser check and exact-2,000-row backend boundary case passing. The full legacy executable harness fails at `TestChoices` for a fixture missing the required Account; this pre-existing unrelated acceptance gap was not changed. A fresh 25-row MKO tenant sample had source names and matching raw/typed SAP numbers throughout. Subsequent deployment and bounded published API/UI evidence are recorded above; they do not certify all records or non-admin acceptance.

### Dev deployment evidence (2026-11-06)

Signed Pricing (`RepairEstimator.Plugins`, 1.0.0.0) and Drafts (`RepairEstimator.Drafts`, 1.0.0.0) were updated in place in Dev using guarded ETag writes, backups and full assembly hash readback. Pricing SHA-256: `fecb723e78ddb1ebf4b89180e5905290063110b77e3fefde61fab78a91b400b0`; Drafts: `c5b8907fbcd456fe00db73ae6ee8b97ebba5b04e8a547c832a37882e1cde57b1`. All 10 Pricing and 1 Drafts type identities, signing/version identities and registrations were preserved. Current Pricing 2026.8 safeguards and customer fallback are deployed; 71 focused Release tests and signed builds passed locally. A read-only Contact search succeeded after coordinated frontend publication. No real business Save/Submit, email, pricing recalculation or non-admin certification was performed. Earlier source-only deployment statements below describe the prior stage.

The follow-up frontend-only placement correction restricts the additional card/combined preview to Pricing & Margin, reading Additional Details inputs. It changes no plugin formulas, API contracts, columns, snapshots, registration, permissions or export lifecycle and requires no further assembly deployment. Four focused mocked browser cases passed across successful runs, plus 15 cost/documentation checks and build/type-check/lint. The corrected frontend was published to Dev and its new `index-Cpj6WZd4.js` bundle observed in a separate tab; no tenant business-write acceptance was performed.

### Additional-details card and combined cost (frontend only)

Frontend package summaries now itemize estimate-level additional labor/material/miscellaneous, tax and freight between package subtotal and combined estimated cost. The local preview action shares that helper. This preserves existing pricing-engine semantics: additional labor uses branch mechanic rate; material/miscellaneous receive additive tax/freight; package-specific CSTM charges are counted only in package subtotal. No backend code, financial formulas, saved outputs, snapshots, API contract, registration, permissions, locks or export lifecycle changed. Ten cost tests, five documentation checks, build/type-check/lint and five mocked browser cases passed. No plugin/app deployment or tenant write occurred.

### CSTM zero equipment-card preview correction (frontend only)

Equipment-card presentation now shares entered package-specific CSTM hours/costs across assigned Equipment instead of reading only predefined master values. `PricingEngine` already counts custom labor/material once at estimate level and predefined package costs per assigned Equipment; those formulas, snapshots, API operations, exports, locks, registration and permissions remain unchanged. The frontend reuses its existing package-total helper and preserves KONE/material tax exceptions. No new persisted per-equipment allocation is introduced. Nine local cost tests, three material tests, five documentation checks, seven focused mocked browser cases across targeted runs and build/type-check/lint passed. No plugin/app deployment or tenant write occurred.

### Missing customer details: validated manual snapshot fallback (current source)

`DraftPlugin.ResolveCustomerSelection` now requires the existing active imported market-matching Account but accepts an omitted Contact GUID. A supplied Contact must still be active, source-active/imported and parented to that exact Account; invalid IDs/relationships never trigger manual fallback. Nonblank Contact values remain authoritative, with source name/fullname and telephone/mobile precedence; only absent/whitespace values use entered details. Required name/email limits remain 100 characters, phone 50, with an explicit invalid-email error. No Contact master writes occur.

Save and Submit share this resolver. Save clears `re_customercontact` when omitted, preserves `re_customeraccount`, and writes validated estimate text snapshots. Read retains manual snapshots when master values are blank and returns additive `contactMaster` data for correct editable-field behavior. Opportunity preset normalization uses the same policy and nullable Contact reference; clone retains this distinction. Contact/default search no longer excludes records solely for missing email. Account-market checks, privileges, pricing, snapshot rules outside customer details and export locking are unchanged.

Local evidence: 13 focused xUnit pipeline cases passed, covering manual/partial/complete Contacts, reload/update/submission, partial Contact search, clearing a prior Contact lookup, master-value precedence, missing/invalid required details and invalid relationships/market/IDs. Thirty frontend contract/clone cases, five documentation checks and 11 mocked browser regressions passed, including English/French manual Save/reopen/update and existing autofetch guards. No plugin deployment, registration/image changes, permissions changes or real business Save/Submit performed. Existing optional lookup/text columns suffice; coordinated frontend and Drafts deployment plus tenant/non-admin acceptance remain outstanding.

### MKO source-master import policy (2026-11-06)

User approved refined MKOM six-decimal USD rounding with complete original USD/CAD positional provenance in an additive Spare Part Memo, and exact MKO package name/scope corrections without financial rewrites. The importer preserves source identities, dates and GUIDs and verifies writes. Existing `PartCatalog` continues to use typed USD values, current configuration/FX, positive KONE cost/VK13 and per-unit eligibility; zero/non-unit records are imported inactive. CAD raw-source cells are not substituted for the existing approved conversion formula. No plugin code, snapshot-refresh semantics, registration, permissions, calculation rules, submitted requests or export state are changed by this master import. Source preparation/tests are separate from tenant import completion and published-browser acceptance; see [dataverse.md](dataverse.md) for verified execution evidence.

The approved MKO Equipment import maps exact plant section to a unique active MKO Branch number, copies the source SAP functional-location number, and links only already verified source Accounts. Coordinate rounding is limited to eight-decimal typed latitude/longitude with exact original source preservation; no pricing numeric rule changes. Missing/ambiguous contexts and source duplicates stay gated; native conflicts are explicitly deferred without overwrite while safe new records may proceed. The completed bounded pilot created/readback-verified 64 Equipment records and preserved 186 native conflicts unchanged. This adds master persistence, not new loader/defaulting logic, automatic equipment-age computation, planner/site associations or plugin deployment. All 280 MKO package text/provenance updates passed native readback with financial fields and GUIDs unchanged.

User subsequently approved remaining safe API continuation. Equipment and parts resumed from their fingerprint-checked states; the unpublished dataflow wizard was cancelled after source authentication hit a popup-blocker error, with no target refresh or ownership switch. A later Equipment checkpoint verified 3,425 rows and preserved 1,075 native conflicts. Read-only NewRates reconciliation uses independent ST/DT sections and exact Branch-name plus SFDC context, not SFDC alone: 1,308 existing current role/time amounts agree at cent precision, with 30 source contexts still unresolved and currency/provenance parity not certified. No labor rates, formulas, registration, permissions, saved calculation outputs or plugin deployment changed. Diagnostic cent rounding is comparison evidence only, not a new write policy.

Checklist reporting now consumes current MKO import and package evidence, checks source accounting and preserves incomplete gates. The private refresh process does not modify import contracts or persistence and is separate from cached live writers. Completed package rows do not certify all calculator references or non-admin/export acceptance. No plugin API, formulas, snapshots, locking, registration, permissions or deployment changed; see [dataverse.md](dataverse.md) for report contracts and local-test evidence.

Customer import scheduling now has a two-worker coordinator (one Account batch and one Contact batch), not competing same-dataset writers. Contacts still require exact already-verified parent IDs; inflight/source/metadata/collision guards and full readback remain. Both workers settle before reporting failure; restart reconciles uncertain writes. This changes import orchestration only, not plugin dispatch, calculation, lookup policy, registration, privileges, saved estimates or deployment. Local concurrency tests are distinct from tenant speed/readback evidence in [dataverse.md](dataverse.md).

### Workbook-v2 PDF presentation contract only (2026-11-06)

The new [FillSubmission script](../automation/office-scripts/FillSubmission.ts) consumes the existing `ExportSnapshot` typed payload (schema/template payload version 1) into a separately marked workbook-v2. No plugin dispatch, snapshot capture, formulas, registration/images, permissions, locking or persisted outputs changed. Saved costs/margins remain authoritative; unavailable pricing blocks the script rather than triggering a workbook fallback calculation. No enabled export lifecycle or email-success semantics are introduced. The disabled outbox and missing registration prerequisites remain unresolved; the separate existing Submitted-trigger flow has not been updated. Local template tests and desktop Excel rendering are not deployed plugin/Office Scripts/cloud-flow acceptance.

### Financial calculation safeguards audit (2026-11-06)

Confirmed by six failing regression cases: matching duplicate band-matrix rows, overlapping redundancy bands and duplicate incentive thresholds previously selected the first retrieved row. Conflicting configuration could therefore change a band, margin or payout based on retrieval order. Source engine `2026.8` now raises `RE-117|BAND_MATRIX_AMBIGUOUS`, `RE-117|REDUNDANCY_BAND_AMBIGUOUS` or `RE-117|INCENTIVE_RATE_AMBIGUOUS` instead. Matrix/redundancy checks apply to the currently matched keys/count; incentive duplicate thresholds are checked within the resolved country/global incentive set when actual CMII is available. Even identical duplicate rows are rejected rather than hiding a configuration error. Missing-rule behavior and valid unique rules/formulas remain unchanged.

Existing Draft recovery logs the pricing exception and clears saved calculation outputs; non-Draft/Submit throws. New mocked integration cases verify stale cost, suggested price, actual margin and incentive outputs are cleared and submission is blocked for each ambiguity. Pure-engine tests exercise both retrieval orders. An independently computed decimal mixed-case fixture verifies package subsets, standard versus custom rates, custom labor multipliers, tax/freight exemptions, additions, cent rounding, suggested price and four-decimal actual CMII. No approved cost/margin/tax/FX/payout formula, registration/image, permissions, schema or existing snapshot is changed. Subcontractor cost remains captured-only; changing its financial treatment requires a separately approved business rule.

Read-only Dev audit found 28 effective matrix rows without duplicate keys, three redundancy bands without overlaps and 14 effective incentive rows without duplicate country/threshold keys. The existing three-package CAD standard Draft independently matched persisted hours, labor, material, package estimated cost and total true cost using saved quantities/rate and decimal arithmetic. It remained Draft without export; no Save/recalculation/Submit/email was performed. That sample still records deployed engine `2026.7`. It is not proof of all existing estimates, all currencies/CSTM cases or complete workbook/configuration parity. Source safeguards are not deployed by this audit.

Local validation: 59 focused backend tests passed in both Debug and Release (55 pure-engine cases plus three ambiguity integration cases and the package-subset snapshot/export case). Twenty-seven focused frontend cost/display/validation/documentation tests passed, including English/French diagnostic handling; production TypeScript/Vite build, installed ESLint and `git diff --check` passed. The existing ExcelJS chunk-size warning remains. No full backend-suite green result is claimed; the broader preexisting customer-fixture failures are outside this focused validation.

### CAD master expansion and approved monetary precision (2026-11-05)

The full CAD package import uses source Quote hours, total material/misc/tax and old material-before-markup. User approved two-decimal `ROUND_HALF_UP` for Money values with full raw source provenance; hours are not rounded. CKE/CKQ shared rows resolve to the same package-number/CAD master, retaining CSTM and T&M flags. Both material columns feed existing package/snapshot behavior; no engine formula, API, registration, schema, assembly or locking change. Saved estimate snapshots are not rewritten by the master import. Existing CAD sample GUIDs are retained and their before-markup mappings completed; old USD masters are protected by full readback comparison.

Preflight verified all 280 distinct CAD source candidates and published two-decimal metadata. Dev import completed: independent full-record readback reconciled all 280 CAD mappings/provenance, retained all three sample GUIDs and proved all 280 USD masters unchanged. A separate read returned 280 eligible CAD packages, including one CSTM and one T&M, without duplicate IDs/numbers. This is approved master-data activation, not proof of a live calculated/submitted request. New master effective-from is the Dev activation date, explicitly separate from source data. Saved estimate costs were not recomputed. See [dataverse.md](dataverse.md) for rounding counts, affected columns, mappings and completion evidence.

### Equipment description defaults (2026-11-05)

Empty `contactsearch` with Branch context now also returns `locationDescriptions`, `locationDescriptionsTruncated` and `locationDescriptionsTooLong`. The user confirmed the source as active `re_equipment.re_description`, filtered by exact `re_customeraccount` and `re_branch` after existing Account/Branch/market eligibility validation. Contact and functional-location-number queries remain unchanged.

Because the source is Memo, a distinct server query cannot safely prove uniqueness. A separate non-distinct query orders by Equipment GUID, probes 21 non-null descriptions and uses the first 20. Nonblank values at most 300 UTF-16 characters are deduplicated with ordinal equality; longer source values are omitted with an explicit flag, never shortened. More than 20 described records sets the independent truncation flag even if the visible values are identical. The frontend only autofills from a complete, within-limit single candidate; otherwise selection/confirmation is explicit. This bounded policy intentionally does not promise a complete list for large Accounts.

No new schema, privileges, registration/images, writes, formula, snapshot or lock changes. Initiating-user read security remains authoritative. The existing `re_repairestimate.re_buildingname` captures the chosen/confirmed description on explicit Save. Signed Release build and the focused executable passed description deduplication, Account/Branch/inactive isolation, exact 300/301-character thresholds, truncation and unchanged prefix/contact behavior. Live read-only source inspection found two distinct usable descriptions in the existing sample.

Dev deployment succeeded: existing Drafts signing/version/type identities were preserved, the content update was concurrency guarded and uploaded SHA-256 verified as `cd5f4607c736ecf726a474f84b1e9c32ceba957cb550a20032a82db2012eedc2`. The published API's two descriptions and truncation/overlength flags matched an independent native-table read exactly. This read-only sample acceptance is not non-admin certification. No business Save/Submit/email, schema change, pricing assembly update or registration change was performed.

### Customer defaults read enhancement (2026-11-05)

`contactsearch` now accepts empty search to list eligible Contacts for an imported active Account without additional typing. Nonempty search still requires 2-100 characters and retains name/email prefix matching. The existing initiating-user service and parent/active/source/email filters remain. Response includes `primary` from the exact source flag and a `contactsTruncated` flag; TopCount 21 probes truncation before returning at most 20. Missing phone serializes as an empty string, consistent with the frontend's optional-phone contract.

For empty search with Branch context, the operation validates active Branch, Branch market and Account sales organization, then returns distinct active Equipment functional locations using exact Account and Branch lookups. The 20-result limit and `locationsTruncated` prevent false unique-location defaults. No writes, formula/snapshot/locking changes, registration steps/images, new privileges or schema additions. The frontend keeps the user responsible for ambiguous/missing data and the server's existing Save/Submit customer/currency validation is unchanged.

Focused executable customer-defaults tests cover eligibility, parent/Branch/market isolation, distinct locations, truncation, legacy prefix matching, optional phone and no record mutation. Signed Release build and focused tests passed locally. The Drafts assembly was updated in place in Dev; signing/version and plugin-type identities were preserved and uploaded content SHA-256 independently verified as `6390f88ae84cb8cd01ceaf4a4730170eada12536c203149499e6156da4d85f48`. An immediate probe encountered a stale runtime after the assembly update; a later independent probe on the same verified content succeeded. The real sample returned one eligible Contact and one distinct functional-location number, each reconciled against native-table reads. No business record Save/Submit/email was performed. Pricing assembly, schema and registrations were not changed by this correction. This is admin Dev evidence, not non-admin or production certification.

Real-source Dev test preparation (2026-11-05): user approved currency-aware package master identity and coordinated Dev publication if needed. Drafts already resolve packages by GUID and validate currency, not number; these guards remain unchanged. The new composite package master key must be active before removing the globally unique number-only key. Existing snapshots/GUIDs/prices remain intact; no submission or email is authorized for this test. Source and live deployment outcomes are distinct.

Dev execution (2026-11-05): both signed Release assemblies were updated on their existing records and content hashes independently read back; signing identities and all 10 pricing / one Draft plugin types were preserved. No new registration step or export/email activation was performed. The required assignment Memo and active composite package key were verified before assembly publication. A real source-linked draft Save, published-UI reopen and Save returned pricing version `2026.7`; persisted package quantities/cost outputs matched independent decimal reconciliation. Missing Contact and mismatched package currency were rejected in real API tests without partial headers. No Submit/email was attempted. Non-admin permissions, all registration images and external workbook rendering remain outside this acceptance result.

### Package-specific equipment assignments

Draft packages accept an optional `equipmentNumbers` list of exact selected equipment numbers; null/omission means all selected equipment for legacy/new packages. Before writes, the server rejects empty, duplicate, foreign or malformed subsets and serializations over 32,700 characters. A new client sends `allEquipment=true` to intentionally clear a previously stored subset; an older client omitting assignments cannot silently broaden an assigned package and is told to reload.

The optional Memo `re_estimatepackage.re_equipmentnumbers` stores the array. Save derives `re_quantity`, `re_totalhours`, and `re_totalmaterial` from its count; clients cannot provide a trusted quantity. Load and pricing validate stored subsets against equipment snapshots and reject quantity mismatches (`RE-142`). Existing snapshot guards still require the atomic Draft API and existing locks/images/registration remain unchanged.

Pricing loader supplies nullable package quantity to the engine. Package labor, all package material paths, package-priced KONE selling contribution and stated-rate margin use `Qp`. Default/legacy packages retain global `N`, including historical additional-equipment semantics. Estimate header equipment count, primary-equipment bands, custom lines and estimate-level additions retain existing behavior. Export captures all package attributes, assignments and derived totals; the external workbook renderer must honor package quantity.

Deployment order is the additive schema in [package-equipment-schema.json](../backend/package-equipment-schema.json), then both assemblies, then the app. That order was followed in the Dev run above. Local validation and remaining gaps are recorded separately below.

Local evidence: 49 focused xUnit pricing/loader/export cases passed, including package subsets, legacy defaults with additional equipment, KONE selling contribution and stated-rate margin. The standalone `--package-equipment` draft test passed persistence, derived quantities/costs, explicit reset, invalid-subset rejection and mismatched snapshot errors. The unfiltered legacy DraftTests executable still fails at its earlier `TestChoices` fixture because it omits the now-required Account/Contact masters. A broader xUnit run returned 84 passed / 29 failed; legacy Draft-API integration fixtures likewise lack customer selections or expect obsolete pre-customer-validation errors. The focused 49-case selector and standalone persistence test passed again afterward. Full-suite success and live export behavior are not claimed.

Inspected **2026-11-04 local**, including customer-master lookup and estimate-relationship source changes. This document explains API operations, plugin triggers, server arithmetic, snapshots, locks, error handling and deployment requirements.

This is a **source reference**, not blanket production certification. The original read-only Dev audit confirmed assembly/API/selected step/schema existence without comparing deployed hashes. The later approved Dev deployment above independently verified uploaded assembly content and exercised the real draft path; it did not certify every operation, registration image or permission.

- [app.md](app.md): buttons/UI/browser previews and state.
- [dataverse.md](dataverse.md): full table/column/read/write inventory and dated Dev evidence.
- [README](../README.md): deployment instructions and historical implementation notes.
- **Source implemented**, **locally tested**, **Dev metadata verified** and **live unverified** are separate claims.

## 2. Assemblies and server entry points

| Project / type | Responsibility | Invoked by |
|---|---|---|
| [RepairEstimator.Drafts](../backend/RepairEstimator.Drafts.csproj), [DraftPlugin](../backend/DraftPlugin.cs) | JSON API dispatch, atomic draft save/load/submit, authoritative child snapshots | `re_DraftEstimate`, String `InputJson` -> String `ResultJson` |
| [RepairEstimator.Plugins](../backend-pricing/RepairEstimator.Plugins.csproj) | Calculation, locks, snapshot guards, child triggers, history, export | Registered Dataverse table steps and export Custom API |
| [PricingEngine](../backend-pricing/Pricing/PricingEngine.cs) | Pure decimal business engine, no Dataverse dependency | Calculation/export plugins after loader |
| [EstimateInputLoader](../backend-pricing/Data/EstimateInputLoader.cs) | Reads header/snapshots/master context/effective rules into engine model | Server calculation |
| [ReferenceData](../backend-pricing/Data/ReferenceData.cs) | Active/effective pricing configuration, country fallback | Loader through configuration service |
| [CalculationWriter](../backend-pricing/Plugins/CalculationWriter.cs) | Copies results onto header Target or clears stale outputs | Calculation/export |
| [ExportRequestPlugin / ExportLockPlugin](../backend-pricing/Automation/ExportRequestPlugin.cs) | Frozen outbox lifecycle and direct-write/queue locks | `re_EstimateExport` and required lock steps |

Pricing engine source version is **2026.7**. Assembly version `1.0.0.0` does not prove that engine version is deployed. Preserve existing signing identity when updating registered assemblies; never commit or regenerate private signing keys casually.

## 3. App action -> plugin execution

| App action | Server entry | Persistence / effect |
|---|---|---|
| Save draft / Calculate / Recalculate | Draft API `save` | Validated header/children, final calculation, versioned response |
| Open / reload | `load` | Reads stored header/child snapshots; no write |
| Clone existing request | `clonesource` | Initiating-user read; frontend produces new unsaved copy |
| Search imported Account / Contact | `accountsearch`, `contactsearch` | Initiating-user read; market-scoped Accounts and Contacts under the selected Account |
| Submit without PDF, export absent/disabled | `submit` -> Save -> calculation -> legacy Submit | Direct Submit compatibility path; enabled configuration instead rejects with `RE-151|SUBMISSION_PDF_REQUIRED` |
| Submit with PDF | `submit` -> Save -> calculation -> export `queue` | Requires enabled export configuration; frozen PDF/workbook payload and header lock; finalization later submits |
| Dashboard metrics | `dashboard` | Initiating-user aggregate read, no pricing calculation |
| Live choices | `choices` | Choice metadata read |
| Preset list/save/delete | `presetlist`, `presetsave`, `presetdelete` | Own preset rows only; not a draft save |
| Material catalog | `partcapabilities`, `partcatalog` | Read-only gated catalog/config; Save snapshots selected data |
| Contract selection API | `contractcapabilities`, `contractsearch`, `contractresolve` | Retained read-only operations; contract UI card removed |
| Admin master edit / preferences | Direct frontend SDK | Not a Draft API operation; normal table steps may run if table matches |

DraftPlugin requires `IsInTransaction` before dispatch, including its read modes. Ordinary estimate mutations use context UserId service; contract/dashboard/preset/clonesource explicitly use initiating-user scope. Catalog/choices use execution-user service. Registration impersonation therefore matters.

Helpers: [DashboardReader](../backend/DashboardReader.cs), [OpportunityPresets](../backend/OpportunityPresets.cs), [PartCatalog](../backend/PartCatalog.cs), [ContractEquipment](../backend/ContractEquipment.cs), [PackageMaterialPricing](../backend/PackageMaterialPricing.cs).

### Submit PDF attachment (local source; not deployed)

The Drafts request contract accepts optional `submissionPdf` (`filename`, `attachmentBase64`). The app creates it from the saved estimate and saved pricing after Save, then marks the PDF Submitted. With an attachment present, Drafts validates the `.pdf` filename (maximum 200 characters), PDF signature, 600,000-character base64 limit and 900,000-byte request budget; it requires enabled export configuration and otherwise returns `RE-151|SUBMISSION_PDF_QUEUE_REQUIRED` before Submit. Successful requests pass the attachment into `ExportSnapshot.Capture`, where it is stored in the frozen `re_estimateexport.re_payload` snapshot (900,000-byte maximum). The generated `Send_review_email` definition reads this linked payload, fails if the PDF is absent, and attaches it as `application/pdf`. Callers that omit `submissionPdf` use the direct legacy path only when export configuration is absent or disabled; enabled configuration rejects the missing PDF with `RE-151|SUBMISSION_PDF_REQUIRED`.

No Dataverse columns, plugin registration, permissions or workbook-email attachment behavior are added by this source change. Focused Node tests passed 44/44; the frontend build and changed-file ESLint passed; the backend pricing/plugin suite passed 179/179 and the Drafts console harness passed. Coverage includes outbox persistence, disabled-configuration rejection and email attachment mapping. The app, plugin and flow changes have not been deployed or tenant-verified; no real Submit or email was performed.

## 4. Exact registration matrix (source requirement)

These requirements come from current code plus the registration table in [README](../README.md). **All normal table steps synchronous, calling user, Sandbox/Database assembly registration.** Each table/message pair needs its own step; do not duplicate legacy steps.

| Plugin | Table(s) | Messages | Stage | Filter / pre-image |
|---|---|---|---|---|
| EstimateCalculationPlugin | `re_repairestimate` | Create, Update | PreOperation20 | **No Update filtering attributes**; Update `pre` all columns |
| EstimateLockPlugin | `re_repairestimate` | Update, Delete | PreValidation10 | No filter/image |
| ChildLockPlugin | estimate equipment/package/labor/material | Create, Update, Delete | PreValidation10 | No filter/image; retrieves previous parent when needed |
| EstimateEquipmentSnapshotPlugin | `re_estimateequipment` | Create, Update | PreOperation20 | No filter/image |
| EstimatePackageSnapshotPlugin | `re_estimatepackage` | Create, Update | PreOperation20 | No filter/image |
| EstimateCustomLineSnapshotPlugin | `re_estimatelaborline`, `re_estimatematerialline` | Create, Update | PreOperation20 | No filter/image; parent schema must exist |
| ChildChangeTriggerPlugin | estimate equipment/package/labor/material | Create, Update, Delete | PostOperation40 | No filters; Update/Delete `pre` with `re_repairestimate` |
| StatusHistoryPlugin | `re_repairestimate` | Update | PostOperation40 | Filter `re_estimatestatus`; `pre` with status |
| ExportRequestPlugin | Global `re_EstimateExport` action | Custom API execution | API plugin association | String `InputJson` / `ResultJson`; transaction required |
| ExportLockPlugin | header/export/equipment/package/labor/material/cost | Create, Update, Delete | PreOperation20 |21 steps, synchronous, before other locks/calculation; no filtering |

Normal calculation intentionally has no Update filter so overwriting calculated fields invokes recomputation. Missing Update image throws `RE-115|PREIMAGE_REQUIRED`. Do not replace this requirement with a narrow filtering list without a coordinated reviewed change.

The ordinary matrix totals **37 table steps**:2 calculation+2 header lock+12 child lock+8 snapshot guard+12 child trigger+1 history. Export adds21, not replacement steps. Custom API associations are separate from those counts. Display-name queries alone cannot prove exact registration; inspect plugin types, messages/entities, enabled status, images, filters and ordering.

## 5. Atomic Save and snapshot ownership

```text
Draft API transaction
  -> validate request/status/row version/context
  -> tagged header Create/Update
  -> reconcile equipment/package/labor/material snapshots
  -> one untagged header equipment-count update
  -> calculation reads complete children and writes Target outputs
  -> optional submit/queue
  -> response serialization within transaction
```

- New header: Draft126110000, revision1, salesperson; branch/country/currency/province/reference choices validated.
- Update uses `IfRowVersionMatches`; stale callers cannot silently overwrite.
- Save requires an active imported Account matching the estimate market alias (`MKOF`, `CKE`, `CKQ`). Contact is optional; when supplied it must be active, source-imported/source-active and under that Account. Available master details override client values; missing values use validated estimate-only input.
- Load returns Account ID/number/name, optional Contact ID/master details and customer snapshots. Contact/default search includes incomplete Contacts, including missing-email records, while retaining source/active/parent filters.
- Opportunity presets retain the required Account, optional Contact and completed customer details. Preset save revalidates master references and required values through the same resolver.
- Equipment master must be active and branch/number match. Unlisted equipment creates **estimate snapshot only**, never equipment master.
- Existing unchanged equipment/package/rate/material identities reuse snapshots; master changes are not silently reapplied on unrelated edit.
- Packages validate currency/country/effective dates and nonnegative source hours/cost. Quantity scales with equipment.
- Each CSTM needs at least one associated labor or material line; if both are absent, Save returns `Please enter either Labor or Material. At least one is required.` Every supplied line is still validated. Labor rate is exactly one active effective branch/role/time combination.
- Material routes are distinct: legacy, approved catalog, manual Non-KONE, manual itemized KONE, and package-priced KONE reference. Server resolves catalog conversion/snapshot, not client claimed values. Manual KONE requires an explicit manual source, unit cost, unit selling price and fixed 10% markup; it has no catalog ID or VK13 snapshot. Pricing 2026.12 sends this line through the existing itemized KONE formula and preserves the existing package/aggregate conflict checks. Deploy Drafts and pricing together before enabling saved manual KONE entry in the app. No tenant change has been made.
- Reconciles removed children and desired Create/Update rows; dependency checks prevent orphaned retained custom lines.
- Input200000 UTF-8 bytes; response1000000 bytes; child mutation budget1000 includes deletes and retained writes. Child/pricing read budgets also apply. No silent truncation; large replacement can exceed budget despite smaller final count.

The local validation correction preserves the existing package/labor/material tables and columns; no registration, permission, API shape or deployment changed. Draft service tests and the backend build passed locally. No tenant verification or plugin publication was performed, so deployed behavior may still require both line types.

### Snapshot plugins are guards, not copy engines

[SnapshotPlugins](../backend-pricing/Plugins/SnapshotPlugins.cs) now require validated draft-batch ancestry. Their names do **not** mean they recopy current master data on every write. DraftPlugin is sole snapshot writer.

[DraftBatch](../backend-pricing/Infrastructure/DraftBatch.cs) checks request `tag="RepairEstimator.DraftBatch:<estimate GUID>"` and `re_DraftEstimate` ancestry. A caller tag alone is insufficient. Historical live debugging found mutable Custom API SharedVariables did not propagate as assumed; request tag transport was implemented. Deploy Drafts and pricing together.

[ChildChangeTriggerPlugin](../backend-pricing/Plugins/ChildChangeTriggerPlugin.cs) touches `re_calculatedon` on old/new parent outside a tagged batch; skips estimate-delete cascade and tagged intermediate writes. It needs previous-parent image for deletes/moves. Final Draft API touch ensures one complete calculation.

## 6. Calculation execution and configuration origins

[EstimateCalculationPlugin](../backend-pricing/Plugins/EstimateCalculationPlugin.cs):

1. Apply defaults on Create.
2. Skip trusted export writes/child-lock touch or valid draft-batch intermediate write.
3. Merge Update Target with full `pre`; require image.
4. Load current header/snapshots/configuration.
5. Require equipment and packages.
6. Run pure engine.
7. Trace warnings; no suggested price or **any warning** becomes pricing unavailable.
8. Write calculated outputs directly into Target (no extra recursive update).
9. On Submitted transition run engine submission validation and timestamp handling.

Draft `PricingException` is handled by clearing outputs and marking `re_calculationversion=unavailable`. Other failures are not converted into valid pricing. Non-Draft pricing exception blocks operation. **Save success and calculation success are different outcomes.**

### Data sources

| Input | Source / rule |
|---|---|
| Country/currency/market/province | Header/branch context; default helper fills absent values |
| Primary equipment OEM/age/location | Saved first/primary equipment snapshot; master lookup establishes matched equipment |
| Redundancy count | Active caller-visible master equipment at saved primary functional location, not sold-to |
| Vertical | Header customer-vertical or saved primary vertical mapping |
| Package hours/material | Estimate-package snapshots, not live master prices |
| Mechanic rate | Unique active effective branch/mechanic/time labor-rate configuration |
| Custom labor/material | Saved child rate/cost/classification/applicability snapshots |
| Parameters | Country-specific over global; duplicate country/code invalid |
| Incentives | Country rows if available, else global |
| Bands/matrices/adjustments/margin rules | Active/effective reference rows and selected context |
| Choices | Live metadata mapped through [OptionMap](../backend-pricing/Infrastructure/OptionMap.cs) |

Configuration is loaded per calculation; no cross-environment stale configuration cache. Missing/overlapping rows can block pricing. Redundancy visibility can vary by user; do not grant broad access merely to force a number.

## 7. Authoritative server cost formulas

Source: [PricingEngine.CalculateCost](../backend-pricing/Pricing/PricingEngine.cs).
Percent inputs in engine are fractions:0.05 means5%. Markup field itself is percent and divides100. Standard rates are5% tax/14% freight; custom path uses entered fractions.

Notation: `N=max(1,equipment child count+additional equipment count)`, `Qp=explicit package equipment subset count, otherwise N`, `R=mechanic cost rate`, `t/f=applicable estimate tax/freight`, `round2=decimal rounding away from zero`.

```text
package hours = sum(package mechanic hours per unit × Qp)
package labor = package hours × R
standard material = sum(noncustom package material per unit × Qp)
custom material = sum(custom, not package-priced material per unit × Qp)
package KONE = sum(package-priced material-before-markup × Qp)
package material = standard material + custom material + package KONE
package tax = standard material × .05 + custom material × t
package freight = standard material × .14 + custom material × f
package estimated = package labor + package material + package tax + package freight

additional labor = entered extra hours × R
custom labor = sum(hours × (saved rate or R) × (multiplier or 1))
line extended = quantity × saved unit cost
line marked = extended × (1 + applicable tax + applicable freight)
custom material base = sum(line extended)
custom material marked = sum(line marked)
total additional = additional labor + custom labor + custom material marked
                 + (entered extra material + entered misc) × (1+t+f)
total true cost = round2(package estimated + total additional)
```

Custom lines only participate on custom path and count once per estimate. Standard package tax/freight remain fixed even in a mixed request. Package-priced KONE receives no extra tax/freight in this cost route. Tax/freight apply to material/misc, not labor.

Outputs include rounded labor/material/misc/total costs and tax/freight. `KoneMaterialCost` is taxed/freighted classified KONE line cost plus package KONE base. Subcontractor captured input is not included by this engine cost method. Money `_base` fields are platform-generated, not source amounts.

Catalog snapshots: CAD USD cost and price apply approved conversion/uplift in current server implementation; precise source-unit snapshots are retained. Browser dev preview is not authority; see [app formulas](app.md).

## 8. CMII, suggested price, bands, incentives and approval

### Rule sequence

1. `median = total true cost/(1-MEDIAN_QR_MARGIN)`; margin must0..less than1.
2. Quote type QR if cost zero or median >=QQ_THRESHOLD; otherwise QQ.
3. QR job-size band matches lower-inclusive/upper-exclusive median range; ambiguous error. Missing band generates warning.
4. OEM keyword band; age threshold band; equipment matrix. Unmatched primary equipment ->High equipment band.
5. Vertical/redundancy customer-base matrix; national account Yes ->Low elseHigh; final customer matrix. Unmatched primary ->Medium customer band.
6. Job rating(defaultMedium) and job complexity matrix.
7. Margin rule matches quote/equipment/customer and, for QR, job band; ambiguous rule errors.
8. Applied situational rules sum matching emergency/budget/paper/competing input; competing adjustment requires non-KONE paper, plus explicit required-paper condition.
9. `target CM2 = base target + situational adjustment`.
10. Recommended CMII precedence: positive stated labor rate derived margin; else equipment type fixed target; else target CM2.

### Price and booked margin

```text
suggested price = round2(total true cost / (1-recommended CMII))
actual CMII = round4((entered sell price-total true cost)/entered sell price)
CMII variance = actual CMII-suggested price CMII (fallback: recommended CMII)
```

Actual only calculated if sell>0. Recommended must0..less than1. Negative actual CMII can be valid but requires below-target justification to submit.

For custom KONE alternative suggested price:

```text
Non-KONE contribution = sum(explicit unit sell * quantity * (1 + applicable tax + freight))
                      + unpriced Non-KONE landed cost
                        /(1-max(material margin floor,recommended CMII))
round2((total true cost-KONE material cost-Non-KONE landed cost)
       /(1-recommended CMII)
       + KONE selling contribution
       + Non-KONE contribution)
```

Contribution differs by mutually constrained route:

- Package-priced: final package material cost-per-unit×N, once.
- Itemized catalog/manual KONE: only rows with an available catalog or explicit unit selling price use sum(quantity×effective unit selling price×(1+applicable entered tax+applicable entered freight+markup/100)); rows without one remain in the regular margin-priced cost.
- Legacy VK13: entered spares sales price×(1+configured KONE tax+freight+markup).

Mixed incompatible KONE routes, invalid classifications, zero package-reference charges or missing catalog markup error rather than double-counting. A missing itemized KONE selling price is valid and falls back to the regular margin route.

### Positive stated labor billing rate

The engine derives a selling rate margin, not substitutes that rate as mechanic cost:

```text
cost basis = package/additional labor hours × mechanic cost rate
            + custom line hours × each saved custom-line rate
            + stated-rate material basis
selling basis = combined hours × entered stated labor billing rate
              + material basis/(1-max(material margin floor,target CM2))
stated-rate margin = (selling basis-cost basis)/selling basis
```

Material/hour basis follows standard/custom branches in `StatedRateMargin`, including package, applicable custom lines and extras. It is not simply actual CMII on entered proposal price. Invalid floor/target margin or absent needed target blocks availability.

### Incentives and approval

- Choose highest incentive minimum<=actual CMII; AM/BD amounts=sell×payout, rounded whole units away from zero.
- Pricing 2026.13 raises each positive AM/BD whole-unit payout to at least75 when
  sell is inclusively500..5000. Zero-rate rows remain zero. This implements the
  approved minimum only; SPIF and any separate over5000 formula are not present.
- Below0% can retain zero incentive only when applicable configuration has explicit zero minimum/zero payout band; missing incentive config is still warning/unavailable.
- Approval Regional if sell>=regional threshold, else District if >=district, elseNone. `requiresapproval` derives from that output; **no approval/reopen workflow is implemented by this level calculation**.
- All warnings make pricing unavailable in the calculation plugin even where engine internally has provisional fallback bands.

## 9. Output writer, defaults, history and locking

### CalculationWriter

Writes cost/price/margin/band/lookup/incentive/approval outputs plus UTC calculation time and engine version. Full logical-column list is in [dataverse.md](dataverse.md). Mirrors tax/freight percentage and CM2/CMII alias columns.

`Clear` nulls outputs/time and marks version `unavailable`, preventing stale success-shaped data. `re_cmiiwithkonematerial` is cleared but not assigned on success by this writer; do not claim it is populated without another verified writer.

### Defaults

[EstimateDefaults](../backend-pricing/Plugins/EstimateDefaults.cs) fills absent revision/salesperson/branch-derived country/currency/market/province/language on Create. French precedence: province requirement or Quebec market, otherwise province then branch then user preference. Draft API also explicitly validates/fills context. This helper is not a separate registered plugin type.

### Locks

[EstimateLockPlugin / ChildLockPlugin](../backend-pricing/Plugins/EstimateLockPlugin.cs) reject non-Draft header/child edits, including Pending/Submitted; no admin or depth-based reopen bypass. Child moves validate both previous/proposed parents; missing parent explicit error.

Export lock is distinct: queued export can remain Draft yet be immutable. Existing ordinary status locks alone do not implement outbox safety.

### Status history

[StatusHistoryPlugin](../backend-pricing/Plugins/StatusHistoryPlugin.cs) PostOperation status change writes name/from/to/header/UTC/user with estimate owner. Uses system Create; initiating user retained in `re_changedby`. Not all edits or initial Create produce history, and it does not write user comments.

## 10. Export plugins and held automation

Current preceding Dev observation: exact API `re_EstimateExport` exists; export switchfalse/sample; no processing-step names containing ExportLock returned. A name query is limited evidence; inspect actual plugin-type association before declaring registrations absent. Correct API naming no longer needs old duplicate-prefix fix.

[ExportRequestPlugin](../backend-pricing/Automation/ExportRequestPlugin.cs):

- Requires transaction, valid unique configuration, optimistic concurrency and authorized configured flow identity for state operations.
- `queue`: verifies editable header, recalculates/validates, freezes hashed JSON snapshot, creates outbox and links/locks header.
- `claim`: exclusive run ID; occupied request explicit no-claim, not permission to send.
- `generated`: approved workbook URL; `sending`: records time before sending.
- `accepted`: requires send receipt/time; `finalize`: submitted header/time and completed outbox.
- `fail`: pre-send failure; `review`: ambiguous sending, do not auto-resend.
- Repeated allowed transitions support controlled idempotency with run/file/receipt checks.

[ExportState](../backend-pricing/Automation/ExportState.cs) governs transitions; [ExportSnapshot](../backend-pricing/Automation/ExportSnapshot.cs) captures immutable payload/hash. Plugin does not generate Office Script workbook or email by itself; external flow performs those. Acceptance is connector evidence, not guaranteed inbox delivery.

ExportLock rejects direct outbox/reserved-header mutations; queued parent/children lock and child touches serialize concurrent changes. Required21 registrations, keys/concurrency/permissions/flow recovery must be verified before enabling. Automation remains held; this document does not enable it.

## 11. Error contracts and diagnostics

Codes are domain-specific: **same numeric code can have different keys** (notablyRE-141 in snapshot versus export).

| Code/key | Meaning / next check |
|---|---|
| RE-100 SELL_PRICE_REQUIRED | Positive sell required for submit |
| RE-101 MARGIN_COMMENT_REQUIRED | Below recommended margin justification |
| RE-102 PRICING_NOT_AVAILABLE | Missing recommendation/suggested result/warnings |
| RE-103 BILLING_PLAN_REQUIRED | Billing required above configured threshold |
| RE-110 PARAMETER_MISSING | Missing required pricing parameter |
| RE-111 PRICING_INPUT_INVALID / PARAMETER_INVALID / MARGIN_INVALID | Invalid cost/material route/rate/margin |
| RE-112 LABOR_RATE_MISSING[_OR_AMBIGUOUS] | Branch/role/time active effective rate |
| RE-113 EQUIPMENT_LOCATION_REQUIRED | Matched primary snapshot location absent |
| RE-114 *_SNAPSHOT_MISSING / INVALID / CLASSIFICATION_INVALID | Child snapshot prerequisites |
| RE-115 PREIMAGE_REQUIRED | Calculation Update registration lacks `pre` |
| RE-116 SELECTIONS_REQUIRED | Equipment/packages absent |
| RE-117 *_AMBIGUOUS | Configuration or rule overlaps |
| RE-130 ESTIMATE_LOCKED / RE-131 ESTIMATE_PARENT_REQUIRED | Status/parent locks |
| RE-141 USE_DRAFT_API_FOR_SNAPSHOTS | Direct snapshot write or broken tag/ancestry |
| RE-140 EXPORT_TRANSITION_INVALID | Illegal delivery lifecycle transition |
| RE-141 EXPORT_CLAIM_CONFLICT / RE-142 EXPORT_FILE_INVALID | Run ownership/file validation |
| RE-146 EXPORT_CONFIGURATION_INVALID | Switch/config uniqueness/mode prerequisites |
| RE-147 EXPORT_CONCURRENCY_REQUIRED / RE-148 EXPORT_TRANSACTION_REQUIRED | Export platform registration/schema context |
| RE-149 EXPORT_COMMAND_REQUIRED / RE-150 EXPORT_FLOW_USER_REQUIRED | Command/flow identity |
| RE-151 EXPORT_PARENT_INVALID / RE-152 EXPORT_HASH_INVALID | Parent linkage/frozen payload integrity |
| RE-153 EXPORT_SEND_EVIDENCE_REQUIRED / RE-154 EXPORT_IMMUTABLE | Receipt/immutable writes |
| RE-500 UNEXPECTED_ERROR | PluginBase traces unexpected exception and throws |

Draft API validation also returns descriptive errors without RE prefix, including invalid/missing Account/Contact selection, market mismatch, inactive/unimported records and a Contact-parent mismatch; do not build diagnostics on code number alone.

[PluginBase](../backend-pricing/Infrastructure/PluginBase.cs) preserves explicit plugin errors, translates PricingException and traces unexpected failures. User service=context.UserId; system service=null. Configuration reads/status history and export system operations differ from caller-owned mutation paths; verify actual role/depth/Append privileges.

**Calculate blank troubleshooting:** confirm published UI/DLL identity -> Save response -> saved row version/calculation version -> plugin trace -> unique effective rates/snapshots/rules -> registration/images -> non-admin read/output-lookup privileges. Draft `unavailable` may be successful save, not silent frontend failure. Original user's live root cause is still not conclusively identified.

## 12. Known gaps and expected versus current

| ID | Expected | Current evidence / required work |
|---|---|---|
| PL-01 | Deployed engine matches source2026.7 | Dev assembly version1.0.0.0 only; hash/version mapping and live golden cases unverified |
| PL-02 | Every valid UI string saves | Backend/live text length mismatches confirmed in Dataverse reference; no fix authorized in audit |
| PL-03 | Full calculation results after Calculate | Draft pricing exception clears outputs; local UI feedback improved, live cause unresolved |
| PL-04 | Complete export locking/delivery | Disabled switch; full registration/flow/security acceptance unverified |
| PL-05 | Schema ledgers current | Some design-only status labels stale for Dev table/column existence; approval still distinct |
| PL-06 | Every advertised output has writer | cmiiwithkonematerial not assigned on writer success; current Draft Save not cost-line writer |
| PL-07 | Snapshot plugin names mean copy | They guard API-owned snapshots; preserve this intended behavior |
| PL-08 | Authoritative pricing parity certified | Synthetic/simulated tests do not prove approved workbook parity or real transaction behavior |
| PL-09 | Business removes KONE/non-KONE/markup | Existing server semantics retained; requested redesign/migration not implemented |
| PL-10 | Approval band means approval workflow | Classification only; no approve/reject/reopen path |
| PL-11 | Customer master search/lookup works in Dev | Source now implements it, but schema/API/app deployment and non-admin tenant verification have not been performed |

## 13. Build, tests and deployment acceptance

Current local verification is recorded in the customer-master change-log entry below. Do not infer live capacity/rollback/security from a successful local build or simulated pipeline.

```powershell
dotnet test .\backend-pricing-tests\RepairEstimator.Tests.csproj -c Release
dotnet build .\backend-tests\DraftTests.csproj -c Release
.\backend-tests\bin\Release\net462\DraftTests.exe
node --test .\tests\dataverse-documentation.test.mjs
```

Before rollout:

1. Confirm approved schema/types/precision/length/relationships, snapshots and active unique effective rules.
2. Build both signed assemblies, preserve deployed identities, update together in approved maintenance.
3. Verify Custom API String contracts, transaction and type association; exact names, not publisher-prefix assumptions.
4. Inspect37 ordinary steps, images, filters, ordering/enabled status; export21 separately.
5. Non-admin Save/load/recalculate, mixed standard/CSTM, catalog/package/legacy paths, duplicate references, boundary lengths and large drafts.
6. Stale writers, real transaction rollback, direct snapshot tampering, unchanged snapshot retention, status/parent locks and history ownership.
7. Missing/ambiguous config -> unavailable -> correction/recalculate recovery.
8. Reconcile approved workbook golden cases, amounts/rounding and margins, not merely successful build.
9. Export disabled fallback first; enable only after queue/claim/failure/ambiguous send/receipt/finalize acceptance with flow user.
10. Record solution/environment/source-to-DLL evidence and frontend publish identity without personal records/secrets.

## 14. Same-change maintenance and change log

- [Instructions](../.github/copilot-instructions.md) require plugin reference updates with API/formula/loader/snapshot/lock/registration/schema/permission/export changes.
- [Guard](../automation/check-dataverse-doc.cjs) requires this file when `backend`, `backend-pricing`, their test projects or maintenance guard/workflow/instructions change. Broad project-folder scope includes schema/project files.
- Update [dataverse.md](dataverse.md) too for table/persistence/output/API changes, and [app.md](app.md) for affected UI/button/preview/error contracts.
- [Workflow](../.github/workflows/dataverse-documentation.yml) checks changed reference presence and rejects empty/deleted files. Human review must verify meaningful accuracy.
- After publishing, admin must require **Dataverse documentation / documentation** branch check to enforce merges. No branch-protection settings changed here.
- No automatic tenant monitoring or DLL reflection-to-document rewriting; manual deployments outside Git still require dated evidence.
- Log: change, plugin/API, table/column/formula/registration impact, expected/current, tests, source/deployment status, unresolved IDs. Never log credentials/customer payloads.

| Change | Plugin impact | Evidence / deployment |
|---|---|---|
| Existing coordinated batch transport | API request tag+ancestry; single final calculation | Prior local tests; deployed exact source unverified |
| Existing pricing2026.6 | Catalog CAD price uplift, current mixed/package-priced behavior | Source inspected; live workbook parity unverified |
| This reference2026-11-04 | Plugin inventory/formulas/registration/errors and same-change guard | Five guard tests passed, including real Git diff and missing/empty/deleted plugin reference;37 plugin source links resolved; YAML/script syntax checked. Documentation/tooling only; no runtime or tenant changes |
| Live master identity foundation2026-11-04 | Account/Contact source-ID keys and Equipment `re_customeraccount` relationship published in Dev | See [schema ledger](../backend/master-data-foundation-schema.json) and [Dataverse evidence](dataverse.md). Estimate lookup/API changes are a separate local source change below; no assembly deployment or record import |
| Additional master mapping columns | Nine Account and four Contact optional source fields published; no plugin field allowlist changes | [Dev-only deployer](../automation/deploy-master-foundation.ps1) created 13 columns; independent metadata dry run found zero missing. Active source keys verified. New Boolean defaults are not imported source truth. Pricing workbook profile now complete, including 12 invalid USD/CAD cost cells per column. No import, catalog activation or DLL deployment; see [Dataverse evidence](dataverse.md) |
| Customer master lookup source, current change | Draft API `accountsearch` / `contactsearch`, required market-matching Account + child Contact on Save, server-derived Contact details, lookup load response and preset relationship mapping; schema ledger includes optional estimate lookups | `dotnet build backend\\RepairEstimator.Drafts.csproj --no-restore` passed with 0 warnings/errors. Schema-only Dev deployment created both estimate lookup relationships and both raw metadata columns; a separate read-only dry run verified zero missing schema items. Plugin assembly registration/update, app publish and master-record import were not performed. Tenant runtime behavior remains unverified |
| Full-import preflight,2026-11-05 | No API, formula, registration, permissions or export behavior changed | Read-only live counts, existing keys and v4.0 source mapping prerequisites checked; reference tables already contain records. Source projection, employee/planner/site mapping and bulk-import gates remain unresolved. No assembly deployment, master-record write or published-app verification; see [Dataverse readiness check](dataverse.md) |
| Customer bulk transport and presentation probe,2026-11-05 | No plugin/API source, registration, formulas, locks or export changes; direct Account/Contact master writes use existing keys and metadata | Two individual Account `UpsertMultiple` writes succeeded; larger batches failed HTTP400 (`0x80040216` in diagnostic response), with attempted rows retained. Separate `CreateMultiple`/`UpdateMultiple` 10/500/1,000-Account pilots passed exact read-back; 1,511 Account source rows checkpointed before continuous Account/Contact import started. 33 importer and 5 documentation tests passed; Contact live acceptance and full completion still pending. The read-only `accountsearch` probe failed HTTP400/code `0x80040265`. Drafts deployed version1.0.0.0 modified2026-11-01T19:38:52Z and pricing version1.0.0.0 modified2026-11-02T03:17:05Z both differ in hash from local DLLs. No new plugin or app deployment; runtime failure cause remains unproven. See [current Dataverse evidence](dataverse.md) |
| Import token recovery and manual-master requirement,2026-11-05 | No plugin behavior change; customer-master writeback after explicit confirmation is a newly approved target, not an API currently implemented | Read-back GET expired with HTTP401 after 7,511 Accounts checkpointed; renewal reconciled the next 1,000 exactly with zero writes (8,511 verified). Apply adapter retries an expired-auth read once and never replays writes for auth recovery. 35 importer tests passed. Future manual master writes must use caller privileges, verified identities/parents and concurrency, preserve original export metadata and leave genuinely absent mappings blank. Current API still requires imported selections and derives Contact text; coordinated source/schema/runtime rollout remains necessary |
| Customer checklist and Equipment schema-gap preflight,2026-11-05 | No API/formula/registration/permissions/export change | Customer apply supports sanitized per-checkpoint checklist updates and was verified by a live 1,000-Account pilot (24,511 total checkpointed); detached continuation was started, not declared complete. Read-only metadata preflight covered 60 Equipment headers, identifying missing Account classification/Equipment KOL columns and location/planner tables; no schema or Equipment row writes. 41 Python tests passed. Full Equipment/source reconciliation, shared manual-master API and coordinated plugin/app deployment remain outstanding |
| Equipment preparation/update source and customer reconciliation,2026-11-05 | No plugin/API/formula/registration/permissions/export changes; optional Equipment source-preservation schema handled by explicit importer flag | Equipment staging preserves 60 raw columns and typed source fields; existing-only updates retain GUID/branch/location, defer missing contexts/parents and do not overwrite Account classification. Explicit deployment would add optional Equipment export-metadata Memo100000 and KOL String100, with publication/read-back verification. Source is not deployment evidence. Customer GET timeout batch reconciled with zero writes, reaching 31,511 verified Accounts; Contacts pending. Assembly/app deployment and manual-master API remain outstanding |
| Equipment live preservation-schema and existing-record updates,2026-11-05 | No assembly/API/formula/registration/permissions/export changes; optional Equipment metadata Memo100000 and KOL String100 published | Independent direct attributes and subsequent collection read confirmed deployed types/lengths/write validity after transient post-publish metadata inconsistency. All428,400 source rows staged (320,030 valid;108,370 rejected, including108,366 precision rows and4 duplicate-key rows). Three existing-row batches verified120 Equipment values/GUIDs/unchanged branch/location;45-row repeat read passed with zero writes. Missing contexts168, unverified parents12 and pending319,730 remain; no new Equipment creation or guessed planner/site/Account classification.53 Python tests passed. No updated DLL or app publication |
| Customer verification acceleration,2026-11-05 | No plugin/API/registration/formula/permission/export change | Four parallel read-only requests use independent API/header state; original exact fields/parent checks and sequential writes retained.500-Account serial/parallel live records matched (8.67s/3.54s read benchmark);1,000-row live accelerated pilot verified38,511 total Accounts with402,694 pending, no inflight rows, Contacts pending.57 Python tests passed; no prepared-contract bypass. No DLL or app publication and no full-import certification |
| Continuing master verification,2026-11-05 | No plugin/API/registration/permission/export change |41,511 Accounts verified at inspected checkpoint. Ten further Equipment batches verified354 additional existing records (474 total), retaining GUID/branch/location and verified-parent checks.318,730 pending,782 context/44 parent deferrals and108,370 quarantines remain; no Equipment creates or guessed mappings.58 Python tests passed. Contacts, remaining imports and DLL/app/manual-writeback deployment unfinished |
| Lead Source fields (Dev update user-reported) | Draft API adds `requestor` dispatch using `InitiatingUserId` to read `systemuser.fullname` and `internalemailaddress`; field allowlists include `re_leadsource` choice and `re_leadcontactname`/`re_leadsourceemail` strings. Save/Submit require a supported lead-source choice, nonblank trimmed name, and valid email; optional Dataverse columns preserve legacy rows. | User-provided metadata identified the old name as a read-only virtual choice label and the replacement as writable. The user reported the revised assembly update, and the app push reported success. Flow deployment, saved-value readback, runtime verification and permissions remain pending. |