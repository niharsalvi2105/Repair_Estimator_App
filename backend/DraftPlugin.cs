using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;

namespace RepairEstimator.Drafts
{
    [DataContract]
    public sealed class Field
    {
        [DataMember] public string key;
        [DataMember] public string value;
    }

    [DataContract]
    public sealed class EquipmentInput
    {
        [DataMember] public string id;
        [DataMember] public string number;
        [DataMember] public string name;
        [DataMember] public string location;
        [DataMember] public string customer;
        [DataMember] public string oem;
        [DataMember] public int? age;
        [DataMember] public bool matched;
    }

    [DataContract]
    public sealed class PackageInput
    {
        [DataMember] public string id;
        [DataMember] public string number;
        [DataMember] public string nameEn;
        [DataMember] public string nameFr;
        [DataMember] public string scopeEn;
        [DataMember] public string scopeFr;
        [DataMember] public decimal hours;
        [DataMember] public decimal material;
        [DataMember(EmitDefaultValue = false)] public decimal? materialBeforeMarkup;
        [DataMember] public bool isCustom;
        [DataMember] public bool isTimeMaterial;
        [DataMember(EmitDefaultValue = false)] public List<string> equipmentNumbers;
        [DataMember(EmitDefaultValue = false)] public bool allEquipment;
    }

    [DataContract]
    public sealed class LaborInput
    {
        [DataMember] public string id;
        [DataMember] public string packageId;
        [DataMember(EmitDefaultValue = false)] public string equipmentNumber;
        [DataMember] public int role;
        [DataMember] public int time;
        [DataMember] public decimal hours;
        [DataMember] public decimal rate;
    }

    [DataContract]
    public sealed class MaterialInput
    {
        [DataMember] public string id;
        [DataMember] public string packageId;
        [DataMember(EmitDefaultValue = false)] public string equipmentNumber;
        [DataMember] public string description;
        [DataMember] public string vendor;
        [DataMember] public string part;
        [DataMember] public decimal quantity;
        [DataMember] public decimal unitCost;
        [DataMember(EmitDefaultValue = false)] public decimal? unitCostOverride;
        [DataMember(EmitDefaultValue = false)] public string partType;
        [DataMember(EmitDefaultValue = false)] public string catalogPartId;
        [DataMember(EmitDefaultValue = false)] public decimal? markupPercent;
        [DataMember(EmitDefaultValue = false)] public decimal? unitPrice;
        [DataMember(EmitDefaultValue = false)] public decimal? sellingPrice;
        [DataMember(EmitDefaultValue = false)] public string uom;
        [DataMember(EmitDefaultValue = false)] public bool refreshPart;
        [DataMember(EmitDefaultValue = false)] public string pricingSource;
        [DataMember(EmitDefaultValue = false)] public CatalogDetails catalogDetails;
    }

    [DataContract]
    public sealed class OpportunityValues
    {
        [DataMember(EmitDefaultValue = false)] public ContactSearchResult contactMaster;
        [DataMember] public string branchId;
        [DataMember] public string stateId;
        [DataMember] public string equipmentTypeId;
        [DataMember] public string jobTypeId;
        [DataMember] public string building;
        [DataMember] public string customer;
        [DataMember] public string email;
        [DataMember] public string phone;
        [DataMember(EmitDefaultValue = false)] public string accountId;
        [DataMember(EmitDefaultValue = false)] public string accountNumber;
        [DataMember(EmitDefaultValue = false)] public string accountName;
        [DataMember(EmitDefaultValue = false)] public string contactId;
        [DataMember] public int market;
        [DataMember] public List<Field> fields;
    }

    [DataContract]
    public sealed class AccountSearchResult
    {
        [DataMember] public string id;
        [DataMember] public string number;
        [DataMember] public string name;
    }

    [DataContract]
    public sealed class ContactSearchResult
    {
        [DataMember] public string id;
        [DataMember] public string name;
        [DataMember] public string email;
        [DataMember] public string phone;
        [DataMember] public bool primary;
    }

    [DataContract]
    public sealed class RequestorProfile
    {
        [DataMember] public string name;
        [DataMember] public string email;
    }

    [DataContract]
    public sealed class AccountLocationOption
    {
        [DataMember] public string number;
        [DataMember] public string name;
    }

    [DataContract]
    public sealed class SourceLocationCell
    {
        [DataMember] public string value;
    }

    [DataContract]
    public sealed class SourceLocationExport
    {
        [DataMember(Name = "Location.Functional_Location_SAP_Number__c")] public SourceLocationCell number;
        [DataMember(Name = "Location.Name")] public SourceLocationCell name;
    }

    [DataContract]
    public sealed class ExportSubmit
    {
        [DataMember] public string operation;
        [DataMember] public string estimateId;
        [DataMember] public string mode;
        [DataMember] public string filename;
        [DataMember] public string attachmentBase64;
    }

    [DataContract]
    public sealed class SubmissionPdfAttachment
    {
        [DataMember] public string filename;
        [DataMember] public string attachmentBase64;
    }

    [DataContract]
    public sealed class ExportDelivery
    {
        [DataMember] public string requestId;
        [DataMember] public string state;
        [DataMember(EmitDefaultValue = false)] public string workbookUrl;
    }

    [DataContract]
    public sealed class Draft
    {
        [DataMember(EmitDefaultValue = false)] public ContactSearchResult contactMaster;
        [DataMember] public string mode;
        [DataMember(EmitDefaultValue = false)] public string search;
        [DataMember(EmitDefaultValue = false)] public string partType;
        [DataMember(EmitDefaultValue = false)] public int partPage;
        [DataMember(EmitDefaultValue = false)] public string catalogCursor;
        [DataMember(EmitDefaultValue = false)] public string presetName;
        [DataMember(EmitDefaultValue = false)] public string nextToken;
        [DataMember(EmitDefaultValue = false)] public string accountId;
        [DataMember(EmitDefaultValue = false)] public string contactId;
        [DataMember(EmitDefaultValue = false)] public OpportunityValues opportunity;
        [DataMember] public int status;
        [DataMember] public string id;
        [DataMember] public string version;
        [DataMember] public string number;
        [DataMember] public string title;
        [DataMember] public string branchId;
        [DataMember] public string stateId;
        [DataMember] public string equipmentTypeId;
        [DataMember] public string jobTypeId;
        [DataMember] public string building;
        [DataMember] public string customer;
        [DataMember] public string email;
        [DataMember] public string phone;
        [DataMember(EmitDefaultValue = false)] public string accountNumber;
        [DataMember(EmitDefaultValue = false)] public string accountName;
        [DataMember(EmitDefaultValue = false)] public List<AccountSearchResult> accounts;
        [DataMember(EmitDefaultValue = false)] public List<ContactSearchResult> contacts;
        [DataMember(EmitDefaultValue = false)] public bool contactsTruncated;
        [DataMember(EmitDefaultValue = false)] public List<string> locations;
        [DataMember(EmitDefaultValue = false)] public bool locationsTruncated;
        [DataMember(EmitDefaultValue = false)] public List<string> locationDescriptions;
        [DataMember(EmitDefaultValue = false)] public bool locationDescriptionsTruncated;
        [DataMember(EmitDefaultValue = false)] public bool locationDescriptionsTooLong;
        [DataMember(EmitDefaultValue = false)] public List<AccountLocationOption> locationOptions;
        [DataMember(EmitDefaultValue = false)] public bool locationNamesUnavailable;
        [DataMember] public string salesperson;
        [DataMember] public string pricingState;
        [DataMember(EmitDefaultValue = false)] public ExportDelivery exportDelivery;
        [DataMember(EmitDefaultValue = false)] public SubmissionPdfAttachment submissionPdf;
        [DataMember(EmitDefaultValue = false)] public List<string> contractNumbers;
        [DataMember] public int market;
        [DataMember] public List<Field> fields = new List<Field>();
        [DataMember] public List<EquipmentInput> equipment = new List<EquipmentInput>();
        [DataMember] public List<PackageInput> packages = new List<PackageInput>();
        [DataMember] public List<LaborInput> laborLines;
        [DataMember] public List<MaterialInput> materialLines;
    }

    public sealed class DraftPlugin : IPlugin
    {
        const string Estimate = "re_repairestimate";
        const string Equipment = "re_estimateequipment";
        const string Package = "re_estimatepackage";
        const string Labor = "re_estimatelaborline";
        const string Material = "re_estimatematerialline";
        const int MaxPayloadBytes = 200000;
        const int MaxSubmissionPayloadBytes = 900000;
        const int MaxSubmissionPdfBase64Chars = 600000;
        const int MaxChildOperations = 1000;
        const int DraftStatus = 126110000;
        static readonly string[] TextFields = {
            "re_supervisor", "re_additionalscope", "re_margincomments", "re_prospectaccount",
            "re_soldto", "re_billto", "re_payer", "re_notesforcttteam",
            "re_leadcontactname", "re_leadsourceemail"
        };
        static readonly string[] DecimalFields = {
            "re_additionallaborhours", "re_usetax", "re_freight"
        };
        static readonly string[] MoneyFields = {
            "re_subcontractorcost", "re_statedlaborrate", "re_additionalmaterial",
            "re_additionalmiscellaneous", "re_sellprice", "re_konesparessalespricevk13"
        };
        // Draft choice columns and the global Dataverse choice that supplies their values and labels.
        static readonly Dictionary<string, string> ChoiceFields = new Dictionary<string, string> {
            {"re_workcenterrequest", "re_workcenterrequestchoice"}, {"re_hasbeenapproved", "re_yesnounknowchoice"},
            {"re_nationalaccount", "re_yesnounknowchoice"}, {"re_emergency", "re_yesno"},
            {"re_customerbudgeted", "re_yesno"}, {"re_papertype", "re_papertype"},
            {"re_consultantinvolved", "re_yesno"}, {"re_competingbids", "re_competingbidstatus"},
            {"re_proposallanguage", "re_proposallanguagechoice"}, {"re_timecategory", "re_timecateogry"},
            {"re_billingplan", "re_billingplan"}, {"re_leadsource", "re_re_leadsourcechoice"}
        };

        public void Execute(IServiceProvider provider)
        {
            var context = (IPluginExecutionContext)provider.GetService(typeof(IPluginExecutionContext));
            var trace = (ITracingService)provider.GetService(typeof(ITracingService));
            if (!context.IsInTransaction)
                throw new InvalidPluginExecutionException("Draft saving requires a synchronous Dataverse transaction.");
            var factory = (IOrganizationServiceFactory)provider.GetService(typeof(IOrganizationServiceFactory));
            var service = factory.CreateOrganizationService(context.UserId);
            bool dashboardOperation = false;
            bool choiceOperation = false;
            bool catalogOperation = false;
            bool presetOperation = false;
            bool contractOperation = false;
            bool masterSearchOperation = false;
            bool requestorOperation = false;
            try
            {
                var inputJson = (string)context.InputParameters["InputJson"];
                var input = Deserialize<Draft>(inputJson, MaxSubmissionPayloadBytes);
                if (input.mode != "submit" || input.submissionPdf == null)
                    ValidatePayloadSize(inputJson, MaxPayloadBytes);
                ValidateSubmissionPdf(input);
                contractOperation = input.mode == "contractcapabilities" || input.mode == "contractsearch" || input.mode == "contractresolve";
                if (contractOperation)
                {
                    context.OutputParameters["ResultJson"] = Serialize(ContractEquipment.Read(
                        factory.CreateOrganizationService(context.InitiatingUserId), input));
                    return;
                }
                presetOperation = input.mode == "presetlist" || input.mode == "presetsave" || input.mode == "presetdelete";
                if (presetOperation)
                {
                    context.OutputParameters["ResultJson"] = Serialize(OpportunityPresets.Execute(
                        factory.CreateOrganizationService(context.InitiatingUserId), context.InitiatingUserId, input));
                    return;
                }
                catalogOperation = input.mode == "partcapabilities" || input.mode == "partcatalog";
                if (catalogOperation)
                {
                    context.OutputParameters["ResultJson"] = Serialize(PartCatalog.Search(service, input));
                    return;
                }
                choiceOperation = input.mode == "choices";
                if (choiceOperation)
                {
                    context.OutputParameters["ResultJson"] = Serialize(ReadChoices(service));
                    return;
                }
                masterSearchOperation = input.mode == "accountsearch" || input.mode == "contactsearch";
                if (masterSearchOperation)
                {
                    context.OutputParameters["ResultJson"] = Serialize(SearchMasterRecords(
                        factory.CreateOrganizationService(context.InitiatingUserId), input));
                    return;
                }
                requestorOperation = input.mode == "requestor";
                if (requestorOperation)
                {
                    context.OutputParameters["ResultJson"] = Serialize(ReadRequestor(
                        factory.CreateOrganizationService(context.InitiatingUserId), context.InitiatingUserId));
                    return;
                }
                dashboardOperation = input.mode == "dashboard";
                if (input.mode == "dashboard")
                {
                    context.OutputParameters["ResultJson"] = Serialize(
                        DashboardReader.Read(factory.CreateOrganizationService(context.InitiatingUserId),
                            context.InitiatingUserId, input.market, DateTime.UtcNow));
                    return;
                }
                var id = Guid.Parse(input.id);
                if (input.mode == "load" || input.mode == "clonesource")
                {
                    context.OutputParameters["ResultJson"] = Serialize(Read(input.mode == "clonesource"
                        ? factory.CreateOrganizationService(context.InitiatingUserId) : service, id, input.mode == "clonesource"));
                    return;
                }
                if (input.mode != "save" && input.mode != "submit") Fail("Unsupported draft operation.");
                Save(service, context.UserId, input, id);
                // Recalculate once, after all snapshot rows exist, if the pricing assembly is registered.
                service.Update(new Entity(Estimate, id) { ["re_numberofequipment"] = input.equipment.Count });
                if (input.mode == "submit")
                {
                    var configs = new QueryExpression("re_exportconfiguration") {
                        ColumnSet = new ColumnSet("re_enabled", "re_outputmode"), TopCount = 2
                    };
                    configs.Criteria.AddCondition("re_name", ConditionOperator.Equal, "RepairEstimator");
                    configs.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                    var configuration = factory.CreateOrganizationService(null).RetrieveMultiple(configs).Entities;
                    if (configuration.Count > 1) Fail("RE-146|EXPORT_CONFIGURATION_INVALID");
                    if (configuration.Count == 1 && configuration[0].GetAttributeValue<bool>("re_enabled"))
                    {
                        var mode = configuration[0].GetAttributeValue<string>("re_outputmode");
                        if (mode != "sample" && mode != "expanded") Fail("RE-146|EXPORT_CONFIGURATION_INVALID");
                        service.Execute(new OrganizationRequest("re_EstimateExport") {
                            ["InputJson"] = Serialize(new ExportSubmit {
                                operation = "queue", estimateId = id.ToString("D"), mode = mode,
                                filename = input.submissionPdf.filename,
                                attachmentBase64 = input.submissionPdf.attachmentBase64,
                            })
                        });
                    }
                    else
                    {
                        Submit(service, id, () =>
                            service.Execute(new OrganizationRequest("re_EstimateExport") {
                                ["InputJson"] = Serialize(new ExportSubmit {
                                    operation = "submissionpdf", estimateId = id.ToString("D"),
                                    filename = input.submissionPdf.filename,
                                    attachmentBase64 = input.submissionPdf.attachmentBase64
                                })
                            }));
                    }
                }
                context.OutputParameters["ResultJson"] = Serialize(Read(service, id));
            }
            catch (InvalidPluginExecutionException) { throw; }
            catch (Exception ex)
            {
                trace.Trace("{0} operation failed: {1}", contractOperation ? "Contract equipment" : dashboardOperation ? "Dashboard" : presetOperation ? "Opportunity presets" : catalogOperation ? "Parts catalog" : "Draft", ex);
                throw new InvalidPluginExecutionException(
                    (contractOperation ? "Contract equipment could not be loaded. " : masterSearchOperation ? "Customer master data could not be loaded. " :
                        requestorOperation ? "Repair requestor profile could not be loaded. " :
                        dashboardOperation ? "Dashboard could not be loaded. " :
                        choiceOperation ? "Choices could not be loaded. " :
                        catalogOperation ? "Parts catalog could not be loaded. " :
                        presetOperation ? "Opportunity preset operation failed. " : "The draft was not saved. ") + ex.Message, ex);
            }
        }

        static void Save(IOrganizationService service, Guid user, Draft input, Guid id)
        {
            if (input.fields == null || input.equipment == null || input.packages == null) Fail("Incomplete draft payload.");
            if (string.IsNullOrWhiteSpace(input.jobTypeId)) Fail("Job type is required.");
            if (!Guid.TryParse(input.jobTypeId, out var jobTypeId) || jobTypeId == Guid.Empty) Fail("Select a valid Job type.");
            if (input.equipment.Count < 1) Fail("Select at least one equipment unit.");
            if (input.packages.Count < 1) Fail("Select at least one package.");
            if (input.equipment.Any(x => x == null) || input.packages.Any(x => x == null) || input.fields.Any(x => x == null))
                Fail("Invalid draft row.");
            var priorLabor = Children(service, Labor, id);
            var priorMaterial = Children(service, Material, id);
            if ((input.laborLines == null && priorLabor.Count != 0) || (input.materialLines == null && priorMaterial.Count != 0))
                Fail("This draft contains labor lines or material lines. Reload with the current app before editing.");
            input.laborLines = input.laborLines ?? new List<LaborInput>();
            input.materialLines = input.materialLines ?? new List<MaterialInput>();
            if (input.laborLines.Any(x => x == null) || input.materialLines.Any(x => x == null)) Fail("Invalid custom line.");
            foreach (var line in input.laborLines)
                if (line.hours > 0 && line.hours <= 100000)
                    line.hours = decimal.Round(line.hours, 2, MidpointRounding.AwayFromZero);
            static decimal RoundMaterialAmount(decimal value) =>
                value > 0 && value <= 1000000000m ? decimal.Round(value, 10, MidpointRounding.AwayFromZero) : value;
            foreach (var line in input.materialLines)
            {
                line.unitCost = RoundMaterialAmount(line.unitCost);
                if (line.unitCostOverride.HasValue) line.unitCostOverride = RoundMaterialAmount(line.unitCostOverride.Value);
                if (line.sellingPrice == 0m) line.sellingPrice = null;
                else if (line.sellingPrice.HasValue) line.sellingPrice = RoundMaterialAmount(line.sellingPrice.Value);
            }
            if (input.packages.Count + input.equipment.Count + input.laborLines.Count + input.materialLines.Count > MaxChildOperations)
                Fail("Draft exceeds the technical processing budget. Split this request into smaller estimates.");
            if (input.equipment.Select(x => x.number?.Trim().ToUpperInvariant()).Distinct().Count() != input.equipment.Count)
                Fail("Equipment numbers must be unique.");
            if (input.packages.Select(x => x.id).Distinct().Count() != input.packages.Count) Fail("Packages must be unique.");
            foreach (var package in input.packages)
            {
                if (package.allEquipment && package.equipmentNumbers != null)
                    Fail("Conflicting package equipment selection.");
                RepairEstimator.Shared.PackageEquipmentSnapshot.Validate(package.equipmentNumbers,
                    input.equipment.Select(e => e.number));
                RepairEstimator.Shared.PackageEquipmentSnapshot.Write(package.equipmentNumbers);
            }

            if (input.materialLines.Any(m => m.pricingSource != null && !(m.pricingSource == "manual" && m.partType == "kone")))
                PackageMaterialPricing.RequireSchema(service, input.materialLines.Any(m =>
                    m.pricingSource == "manual" && m.partType == "non-kone" &&
                    (m.sellingPrice.HasValue || decimal.Round(m.unitCost, 2) != m.unitCost)));
            var branch = service.Retrieve("re_branch", Guid.Parse(input.branchId),
                new ColumnSet("re_country", "re_currency", "re_market", "re_branchnumber", "statecode"));
            Active(branch);
            if (branch.GetAttributeValue<OptionSetValue>("re_market")?.Value != input.market) Fail("Branch does not belong to the selected market.");
            var country = branch.GetAttributeValue<EntityReference>("re_country");
            var currency = branch.GetAttributeValue<EntityReference>("re_currency");
            if (country == null || currency == null) Fail("Branch requires country and currency configuration.");
            var equipmentScope = ResolveEquipmentScope(service, branch);
            var province = service.Retrieve("re_stateprovince", Guid.Parse(input.stateId), new ColumnSet("re_country", "re_frenchrequired", "statecode"));
            Active(province);
            if (province.GetAttributeValue<EntityReference>("re_country")?.Id != country.Id) Fail("Building province/state does not belong to the branch country.");
            var old = string.IsNullOrEmpty(input.version) ? null : service.Retrieve(Estimate, id,
                new ColumnSet("re_estimatestatus", "statecode", "re_salesperson", "re_branch", "transactioncurrencyid", "ownerid", "re_exportrequest"));
            if (old != null)
            {
                if (old.GetAttributeValue<OptionSetValue>("re_estimatestatus")?.Value != DraftStatus) Fail("Only Draft estimates can be edited.");
                if (old.GetAttributeValue<EntityReference>("re_exportrequest") != null) Fail("RE-130|ESTIMATE_LOCKED");
                Active(old);
                if (old.GetAttributeValue<EntityReference>("re_branch")?.Id != branch.Id ||
                    old.GetAttributeValue<EntityReference>("transactioncurrencyid")?.Id != currency.Id)
                    Fail("An existing draft cannot change branch or currency. Start a new estimate instead.");
            }

            var header = new Entity(Estimate, id);
            header["re_estimatename"] = Required(input.title, 100, "Opportunity Name");
            header["re_buildingname"] = Optional(input.building?.Trim(), 300);
            header["re_branch"] = branch.ToEntityReference();
            header["re_country"] = country;
            header["re_buildingprovincestate"] = province.ToEntityReference();
            header["transactioncurrencyid"] = currency;
            header["re_equipmenttype"] = Reference(service, "re_equipmenttype", input.equipmentTypeId);
            header["re_jobtype"] = Reference(service, "re_jobtype", jobTypeId.ToString());
            header["re_market"] = new OptionSetValue(input.market);
            header["re_numberofequipment"] = input.equipment.Count;
            header["re_estimatepath"] = new OptionSetValue(126110000);
            header["re_estimatetype"] = new OptionSetValue(126110000);
            var selection = ResolveCustomerSelection(service, input.accountId, input.contactId, input.market,
                input.customer, input.email, input.phone);
            header["re_customeraccount"] = selection.Item1.ToEntityReference();
            header["re_customercontact"] = selection.Item2?.ToEntityReference();
            header["re_customername"] = Required(selection.Item3, 100, "Customer name");
            header["re_customeremail"] = Required(selection.Item4, 100, "Customer email");
            header["re_customerphone"] = Optional(selection.Item5, 50);
            ApplyFields(header, input.fields);
            ValidateChoices(service, header);
            if (province.GetAttributeValue<bool>("re_frenchrequired") &&
                header.GetAttributeValue<OptionSetValue>("re_proposallanguage")?.Value != 126110001)
                Fail("The selected province requires French proposal language.");
            if (old == null)
            {
                header["re_estimatestatus"] = new OptionSetValue(DraftStatus);
                header["re_revisionnumber"] = 1;
                header["re_salesperson"] = new EntityReference("systemuser", user);
                var create = new CreateRequest { Target = header };
                create["tag"] = "RepairEstimator.DraftBatch:" + id.ToString("D");
                service.Execute(create);
            }
            else
            {
                header.RowVersion = input.version;
                var update = new UpdateRequest { Target = header, ConcurrencyBehavior = ConcurrencyBehavior.IfRowVersionMatches };
                update["tag"] = "RepairEstimator.DraftBatch:" + id.ToString("D");
                service.Execute(update);
            }
            var priorEquipment = Children(service, Equipment, id);
            var priorPackages = Children(service, Package, id);
            var equipmentRows = new List<Entity>();
            for (int i = 0; i < input.equipment.Count; i++)
            {
                var item = input.equipment[i];
                var row = new Entity(Equipment, Guid.NewGuid());
                row["re_name"] = Required(item.number, 20, "Equipment number");
                row["re_equipmentnumber"] = item.number.Trim();
                row["re_sequence"] = i + 1;
                row["re_isprimary"] = i == 0;
                row["re_repairestimate"] = header.ToEntityReference();
                row["ownerid"] = old?.GetAttributeValue<EntityReference>("ownerid") ?? new EntityReference("systemuser", user);
                Entity previous = priorEquipment.FirstOrDefault(e =>
                    e.GetAttributeValue<string>("re_equipmentnumber") == item.number &&
                    (e.GetAttributeValue<EntityReference>("re_equipment")?.Id.ToString() ?? "") == (item.matched ? item.id : ""));
                if (previous != null)
                {
                    row.Id = previous.Id;
                    Copy(previous, row, "re_equipment", "re_equipmentnamesnapshot", "re_functionallocation",
                        "re_soldtoname", "re_soldtonumber", "re_verticalcode", "re_oem", "re_equipmentage");
                }
                else if (item.matched)
                {
                    var master = service.Retrieve("re_equipment", Guid.Parse(item.id),
                        new ColumnSet("re_equipment", "re_equipmentname", "re_branch", "re_plannergroup",
                            "re_functionallocation", "re_soldtoname", "re_soldtonumber", "re_verticalcode",
                            "re_oem", "re_equipmentage", "statecode"));
                    Active(master);
                    if (!equipmentScope.Allows(master))
                        Fail("Equipment is outside the selected branch or its Planner Group.");
                    if (master.GetAttributeValue<string>("re_equipment") != item.number) Fail("Equipment number does not match its lookup.");
                    row["re_equipment"] = master.ToEntityReference();
                    row["re_equipmentnamesnapshot"] = master.GetAttributeValue<string>("re_equipmentname");
                    Copy(master, row, "re_functionallocation", "re_soldtoname", "re_soldtonumber", "re_verticalcode", "re_oem", "re_equipmentage");
                }
                if (!item.matched)
                {
                    if (item.age.HasValue && (item.age < 0 || item.age > 200)) Fail("Equipment age must be between 0 and 200.");
                    if (string.IsNullOrEmpty(row.GetAttributeValue<string>("re_equipmentnamesnapshot")))
                        row["re_equipmentnamesnapshot"] = Optional(item.name, 100);
                    if (string.IsNullOrEmpty(row.GetAttributeValue<string>("re_functionallocation")))
                        row["re_functionallocation"] = Optional(item.location, 100);
                    if (string.IsNullOrEmpty(row.GetAttributeValue<string>("re_oem")))
                        row["re_oem"] = Optional(item.oem, 100);
                    if (string.IsNullOrEmpty(row.GetAttributeValue<string>("re_soldtoname")))
                        row["re_soldtoname"] = header.GetAttributeValue<string>("re_customername");
                    if (!row.Contains("re_equipmentage") && item.age.HasValue) row["re_equipmentage"] = item.age.Value;
                }
                equipmentRows.Add(row);
            }
            var packageRows = new List<Entity>();
            for (int i = 0; i < input.packages.Count; i++)
            {
                var packageId = Guid.Parse(input.packages[i].id);
                var row = new Entity(Package, Guid.NewGuid());
                var previous = priorPackages.FirstOrDefault(p => p.GetAttributeValue<EntityReference>("re_repairpackage")?.Id == packageId);
                var packagePriced = input.materialLines.Any(m => m.pricingSource == "package" &&
                    Guid.TryParse(m.packageId, out var linkedId) && linkedId == packageId);
                if (previous != null)
                {
                    row.Id = previous.Id;
                    Copy(previous, row, "re_packagenumber", "re_packagenameen", "re_packagenamefr", "re_proposalscopeen",
                        "re_proposalscopefr", "re_mechanichoursperunit", "re_materialcostperunit", "re_iscustompackage", "re_istimematerial",
                        "re_customnamefrcleared", "re_customscopefrcleared");
                    Copy(previous, row, PackageMaterialPricing.Cost, PackageMaterialPricing.Enabled);
                }
                else
                {
                    var master = service.Retrieve("re_repairpackage", packageId,
                        new ColumnSet("re_packagenumber", "re_packagenameen", "re_packagenamefr", "re_proposalscopeen",
                            "re_proposalscopefr", "re_mechanichours", "re_materialmisctaxcost", "re_country",
                            "re_currency", "transactioncurrencyid", "re_iscustompackage", "re_istimematerial",
                            "re_effectivefrom", "re_effectiveto", "statecode"));
                    Active(master);
                    var pc = master.GetAttributeValue<EntityReference>("re_country");
                    if (pc != null && pc.Id != country.Id) Fail("Package country does not match the branch.");
                    var mc = master.GetAttributeValue<EntityReference>("re_currency") ?? master.GetAttributeValue<EntityReference>("transactioncurrencyid");
                    if (mc == null || mc.Id != currency.Id) Fail("Package currency does not match the branch.");
                    if (master.GetAttributeValue<DateTime>("re_effectivefrom").Date > DateTime.UtcNow.Date ||
                        (master.Contains("re_effectiveto") && master.GetAttributeValue<DateTime>("re_effectiveto").Date < DateTime.UtcNow.Date))
                        Fail("Package is outside its effective dates.");
                    Copy(master, row, "re_packagenumber", "re_packagenameen", "re_packagenamefr", "re_proposalscopeen", "re_proposalscopefr");
                    if (!master.Contains("re_mechanichours") || !master.Contains("re_materialmisctaxcost")) Fail("Package hours or material cost is missing.");
                    row["re_mechanichoursperunit"] = master.GetAttributeValue<decimal>("re_mechanichours");
                    row["re_materialcostperunit"] = master.GetAttributeValue<Money>("re_materialmisctaxcost");
                    row["re_iscustompackage"] = master.GetAttributeValue<bool>("re_iscustompackage");
                    row["re_istimematerial"] = master.GetAttributeValue<bool>("re_istimematerial");
                }
                if (row.GetAttributeValue<bool>("re_iscustompackage"))
                {
                    var details = input.packages[i];
                    if (details.nameEn != null) row["re_packagenameen"] = Optional(details.nameEn, 500);
                    if (details.nameFr != null)
                    {
                        row["re_packagenamefr"] = Optional(details.nameFr, 500);
                        row["re_customnamefrcleared"] = details.nameFr.Length == 0;
                    }
                    if (details.scopeEn != null) row["re_proposalscopeen"] = Optional(details.scopeEn, 10000);
                    if (details.scopeFr != null)
                    {
                        row["re_proposalscopefr"] = Optional(details.scopeFr, 10000);
                        row["re_customscopefrcleared"] = details.scopeFr.Length == 0;
                    }
                }
                if (packagePriced)
                {
                    if (previous?.GetAttributeValue<bool>(PackageMaterialPricing.Enabled) != true)
                    {
                        var master = service.Retrieve("re_repairpackage", packageId,
                            new ColumnSet("re_materialbeforemarkup", "re_materialmisctaxcost", "re_currency",
                                "transactioncurrencyid", "re_country", "re_effectivefrom", "re_effectiveto", "statecode"));
                        Active(master);
                        var sourceCurrency = master.GetAttributeValue<EntityReference>("re_currency") ??
                            master.GetAttributeValue<EntityReference>("transactioncurrencyid");
                        if (sourceCurrency?.Id != currency.Id ||
                            (master.GetAttributeValue<EntityReference>("re_country") is EntityReference sourceCountry && sourceCountry.Id != country.Id))
                            Fail("Package country or currency does not match the branch.");
                        if (!master.Contains("re_effectivefrom") ||
                            master.GetAttributeValue<DateTime>("re_effectivefrom").Date > DateTime.UtcNow.Date ||
                            (master.Contains("re_effectiveto") && master.GetAttributeValue<DateTime>("re_effectiveto").Date < DateTime.UtcNow.Date))
                            Fail("Package is outside its effective dates.");
                        if (master.GetAttributeValue<Money>("re_materialbeforemarkup") == null ||
                            master.GetAttributeValue<Money>("re_materialmisctaxcost") == null)
                            Fail("Package Material Before Markup and Material/Misc/Tax Cost are required for KONE pricing.");
                        row[PackageMaterialPricing.Cost] = master.GetAttributeValue<Money>("re_materialbeforemarkup");
                        row["re_materialcostperunit"] = master.GetAttributeValue<Money>("re_materialmisctaxcost");
                    }
                    if (!(row.GetAttributeValue<Money>(PackageMaterialPricing.Cost)?.Value >= 0))
                        Fail("Package Material Before Markup is missing or invalid.");
                    row[PackageMaterialPricing.Enabled] = true;
                }
                else if (row.Contains(PackageMaterialPricing.Enabled))
                    row[PackageMaterialPricing.Enabled] = false;
                row["re_name"] = row.GetAttributeValue<string>("re_packagenumber");
                if (row.GetAttributeValue<decimal>("re_mechanichoursperunit") < 0 ||
                    row.GetAttributeValue<Money>("re_materialcostperunit").Value < 0)
                    Fail("Package hours and material cost must be nonnegative.");
                row["re_repairpackage"] = new EntityReference("re_repairpackage", packageId);
                row["re_repairestimate"] = header.ToEntityReference();
                row["ownerid"] = old?.GetAttributeValue<EntityReference>("ownerid") ?? new EntityReference("systemuser", user);
                row["transactioncurrencyid"] = currency;
                row["re_packagerole"] = new OptionSetValue(126110000 + Math.Min(i, 2));
                row["re_sequence"] = i + 1;
                if (previous?.GetAttributeValue<string>(RepairEstimator.Shared.PackageEquipmentSnapshot.Attribute) != null &&
                    input.packages[i].equipmentNumbers == null && !input.packages[i].allEquipment)
                    Fail("This package has equipment assignments. Reload with the current app before editing.");
                var quantity = input.packages[i].equipmentNumbers?.Count ?? input.equipment.Count;
                row[RepairEstimator.Shared.PackageEquipmentSnapshot.Attribute] = input.packages[i].equipmentNumbers == null
                    ? null : RepairEstimator.Shared.PackageEquipmentSnapshot.Write(input.packages[i].equipmentNumbers);
                row["re_quantity"] = quantity;
                row["re_totalhours"] = row.GetAttributeValue<decimal>("re_mechanichoursperunit") * quantity;
                row["re_totalmaterial"] = new Money(row.GetAttributeValue<Money>(packagePriced
                    ? PackageMaterialPricing.Cost : "re_materialcostperunit").Value * quantity);
                packageRows.Add(row);
            }
            bool custom = packageRows.Any(p => p.GetAttributeValue<bool>("re_iscustompackage"));
            if (!custom && (input.laborLines.Count != 0 || input.materialLines.Count != 0))
                Fail("Custom labor/material lines require a CSTM package. Remove the lines explicitly before removing CSTM.");
            if (!custom && header.GetAttributeValue<Money>("re_konesparessalespricevk13")?.Value > 0)
                Fail("KONE spares sales price requires a CSTM package.");
            var customPackages = packageRows.Where(p => p.GetAttributeValue<bool>("re_iscustompackage")).ToList();
            foreach (var line in input.laborLines)
                line.packageId = CustomPackageId(line.packageId, customPackages);
            foreach (var line in input.materialLines)
            {
                if (line.pricingSource == "package" && !Guid.TryParse(line.packageId, out _))
                    Fail("Select a CSTM package for package-priced KONE material.");
                line.packageId = CustomPackageId(line.packageId, customPackages);
            }
            foreach (var package in customPackages)
            {
                var key = Id(package, "re_repairpackage");
                if (!input.laborLines.Any(l => l.packageId == key) && !input.materialLines.Any(l => l.packageId == key))
                    Fail("Please enter either Labor or Material. At least one is required.");
            }
            var lineRows = BuildLines(service, input, priorLabor, priorMaterial, header, branch, currency,
                old?.GetAttributeValue<EntityReference>("ownerid") ?? new EntityReference("systemuser", user), customPackages, equipmentRows);
            var prior = priorEquipment.Concat(priorPackages).Concat(priorLabor).Concat(priorMaterial).ToList();
            var desired = equipmentRows.Concat(packageRows).Concat(lineRows).ToList();
            var retained = new HashSet<Guid>(desired.Where(r => r.Id != Guid.Empty).Select(r => r.Id));
            var removed = prior.Where(r => !retained.Contains(r.Id))
                .OrderBy(r => r.LogicalName == Equipment ? 2 : r.LogicalName == Package ? 1 : 0).ToList();
            if (lineRows.Any(r =>
                r.GetAttributeValue<EntityReference>("re_estimateequipment") is EntityReference linked &&
                removed.Any(e => e.LogicalName == Equipment && e.Id == linked.Id)))
                Fail("Remove custom lines linked to removed equipment before saving.");
            if (desired.Count + removed.Count > MaxChildOperations)
                Fail("Draft exceeds the technical processing budget. Split this request into smaller estimates.");
            foreach (var row in removed.Where(r => r.LogicalName != Package && r.LogicalName != Equipment))
            {
                var delete = new DeleteRequest { Target = row.ToEntityReference() };
                delete["tag"] = "RepairEstimator.DraftBatch:" + id.ToString("D");
                service.Execute(delete);
            }
            var existing = new HashSet<Guid>(prior.Select(r => r.Id));
            foreach (var row in desired)
            {
                OrganizationRequest write = existing.Contains(row.Id)
                    ? (OrganizationRequest)new UpdateRequest { Target = row } : new CreateRequest { Target = row };
                write["tag"] = "RepairEstimator.DraftBatch:" + id.ToString("D");
                service.Execute(write);
            }
            foreach (var row in removed.Where(r => r.LogicalName == Equipment || r.LogicalName == Package))
            {
                var delete = new DeleteRequest { Target = row.ToEntityReference() };
                delete["tag"] = "RepairEstimator.DraftBatch:" + id.ToString("D");
                service.Execute(delete);
            }
            var path = new UpdateRequest { Target = new Entity(Estimate, id) {
                ["re_estimatepath"] = new OptionSetValue(custom ? 126110001 : 126110000)
            }};
            path["tag"] = "RepairEstimator.DraftBatch:" + id.ToString("D");
            service.Execute(path);

            // The complete batch is now persisted. This explicit untagged marker is the
            // single final handoff to EstimateCalculationPlugin in the pricing assembly.
            service.Update(new Entity(Estimate, id) {
                ["re_calculatedon"] = DateTime.UtcNow
            });
        }

        sealed class EquipmentScope
        {
            public readonly HashSet<Guid> BranchIds = new HashSet<Guid>();
            public readonly HashSet<Guid> PlannerGroupIds = new HashSet<Guid>();
            public bool Allows(Entity equipment) =>
                (equipment.GetAttributeValue<EntityReference>("re_branch") is EntityReference branch &&
                    BranchIds.Contains(branch.Id)) ||
                (equipment.GetAttributeValue<EntityReference>("re_plannergroup") is EntityReference group &&
                    PlannerGroupIds.Contains(group.Id));
        }

        static EquipmentScope ResolveEquipmentScope(IOrganizationService service, Entity branch)
        {
            var branchNumber = branch.GetAttributeValue<string>("re_branchnumber")?.Trim();
            if (string.IsNullOrEmpty(branchNumber))
                Fail("Selected branch has no branch number for Planner Group matching.");

            var matchingGroups = PlannerGroups(service, branchNumber, null);
            var subBranchGroups = matchingGroups.Where(group =>
                !group.GetAttributeValue<bool>("re_ismainbranch") &&
                string.Equals(group.GetAttributeValue<string>("re_subbranchcode"), branchNumber,
                    StringComparison.OrdinalIgnoreCase)).ToList();
            var scope = new EquipmentScope();
            scope.BranchIds.Add(branch.Id);
            if (subBranchGroups.Count == 0) return scope;

            var parentIds = subBranchGroups.Select(group =>
                group.GetAttributeValue<EntityReference>("re_mainbranch")?.Id).Distinct().ToList();
            if (parentIds.Count != 1 || !parentIds[0].HasValue)
                Fail("Planner Group mapping is ambiguous for the selected branch.");

            var parentId = parentIds[0].Value;
            var groupsForParent = PlannerGroups(service, null, parentId);
            foreach (var group in groupsForParent)
            {
                if (!group.GetAttributeValue<bool>("re_ismainbranch") &&
                    group.GetAttributeValue<EntityReference>("re_mainbranch")?.Id == parentId)
                    scope.PlannerGroupIds.Add(group.Id);
            }
            if (subBranchGroups.Any(group => !scope.PlannerGroupIds.Contains(group.Id)))
                Fail("Planner Group records changed while resolving the selected branch.");
            scope.BranchIds.Add(parentId);
            return scope;
        }

        static List<Entity> PlannerGroups(IOrganizationService service, string branchNumber, Guid? parentId)
        {
            var query = new QueryExpression("re_plannergroup")
            {
                ColumnSet = new ColumnSet("re_plannergroupid", "re_subbranchcode", "re_ismainbranch", "re_mainbranch"),
                PageInfo = new PagingInfo { Count = 100, PageNumber = 1 }
            };
            query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
            query.Criteria.AddCondition("re_ismainbranch", ConditionOperator.Equal, false);
            if (parentId.HasValue)
                query.Criteria.AddCondition("re_mainbranch", ConditionOperator.Equal, parentId.Value);
            else
                query.Criteria.AddCondition("re_subbranchcode", ConditionOperator.Equal, branchNumber);
            query.AddOrder("re_plannergroupid", OrderType.Ascending);
            var rows = new List<Entity>();
            do
            {
                var records = service.RetrieveMultiple(query);
                rows.AddRange(records.Entities);
                if (rows.Count > MaxChildOperations) Fail("Planner Group scope exceeds the technical processing budget.");
                if (!records.MoreRecords) return rows;
                if (records.Entities.Count == 0) Fail("Invalid Planner Group paging response.");
                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = records.PagingCookie;
            } while (true);
        }

        static void Submit(IOrganizationService service, Guid id, Action beforeSubmit = null)
        {
            var row = service.Retrieve(Estimate, id, new ColumnSet("re_estimatestatus", "re_calculationversion",
                "re_calculatedon", "re_totaltruecost", "re_suggestedprice", "re_recommendedcmii",
                "re_sellprice", "re_actualcmii", "re_cmiivariance", "re_margincomments"));
            if (row.GetAttributeValue<OptionSetValue>("re_estimatestatus")?.Value != DraftStatus)
                Fail("Only Draft estimates can be submitted.");
            var calculation = row.GetAttributeValue<string>("re_calculationversion");
            var margin = row.GetAttributeValue<decimal?>("re_recommendedcmii");
            if (string.IsNullOrWhiteSpace(calculation) || calculation == "unavailable" ||
                !row.Contains("re_calculatedon") || row["re_calculatedon"] == null ||
                row.GetAttributeValue<Money>("re_totaltruecost") == null ||
                row.GetAttributeValue<Money>("re_suggestedprice") == null ||
                !margin.HasValue || margin < 0 || margin >= 1)
                Fail("RE-102|PRICING_NOT_AVAILABLE");
            if ((row.GetAttributeValue<Money>("re_sellprice")?.Value ?? 0m) <= 0m)
                Fail("RE-100|SELL_PRICE_REQUIRED");
            if (!row.GetAttributeValue<decimal?>("re_actualcmii").HasValue ||
                !row.GetAttributeValue<decimal?>("re_cmiivariance").HasValue)
                Fail("RE-102|PRICING_NOT_AVAILABLE");
            if (row.GetAttributeValue<decimal>("re_cmiivariance") < 0m &&
                string.IsNullOrWhiteSpace(row.GetAttributeValue<string>("re_margincomments")))
                Fail("RE-101|MARGIN_COMMENT_REQUIRED");
            beforeSubmit?.Invoke();
            // This untagged status update runs the calculation plug-in's full submission validation.
            service.Update(new Entity(Estimate, id) {
                ["re_estimatestatus"] = new OptionSetValue(126110002),
                ["re_submittedon"] = DateTime.UtcNow
            });
        }

        static string CustomPackageId(string id, List<Entity> packages)
        {
            if (string.IsNullOrEmpty(id) && packages.Count == 1) return Id(packages[0], "re_repairpackage");
            if (!packages.Any(p => Id(p, "re_repairpackage") == id))
                Fail("Assign each custom line to a selected CSTM package.");
            return id;
        }

        static string LineEquipmentNumber(Entity line, List<Entity> equipment)
        {
            var link = line.GetAttributeValue<EntityReference>("re_estimateequipment");
            if (link == null) return null;
            var selected = equipment.SingleOrDefault(e => e.Id == link.Id);
            if (selected == null) Fail("Custom line points to equipment outside this estimate.");
            return selected.GetAttributeValue<string>("re_equipmentnumber");
        }

        static void SetLineEquipment(Entity row, Entity previous, string number, string packageId, Draft input, List<Entity> equipment)
        {
            var oldLink = previous?.GetAttributeValue<EntityReference>("re_estimateequipment");
            Entity linked = null;
            if (number == null && oldLink != null)
            {
                linked = equipment.SingleOrDefault(e => e.Id == oldLink.Id);
                if (linked == null) Fail("Remove or reassign custom lines linked to removed equipment before saving.");
                number = linked.GetAttributeValue<string>("re_equipmentnumber");
            }
            if (!string.IsNullOrEmpty(number))
            {
                linked = equipment.SingleOrDefault(e => e.GetAttributeValue<string>("re_equipmentnumber") == number);
                var package = input.packages.Single(p => p.id == packageId);
                if (linked == null || (package.equipmentNumbers != null && !package.equipmentNumbers.Contains(number)))
                    Fail("Custom line equipment must be selected for its CSTM package.");
            }
            row["re_estimateequipment"] = linked?.ToEntityReference();
        }

        static List<Entity> BuildLines(IOrganizationService service, Draft input, List<Entity> priorLabor,
            List<Entity> priorMaterial, Entity header, Entity branch, EntityReference currency, EntityReference owner,
            List<Entity> packages, List<Entity> equipment)
        {
            var rows = new List<Entity>();
            var seen = new HashSet<string>();
            var rates = new Dictionary<string, Entity>();
            Entity partConfiguration = null;
            foreach (var line in input.laborLines)
            {
                if (!string.IsNullOrEmpty(line.id) && !seen.Add(line.id)) Fail("Duplicate custom line ID.");
                if (line.role < 126110000 || line.role > 126110002 || line.time < 126110000 || line.time > 126110001 ||
                    line.hours <= 0 || line.hours > 100000 || decimal.Round(line.hours, 2) != line.hours)
                    Fail("Invalid labor role, time category or hours (maximum 100000, two decimals).");
                var previous = priorLabor.FirstOrDefault(r => r.Id.ToString() == line.id);
                var row = new Entity(Labor, previous?.Id ?? Guid.NewGuid());
                row["re_estimatepackage"] = packages.Single(p => Id(p, "re_repairpackage") == line.packageId).ToEntityReference();
                SetLineEquipment(row, previous, line.equipmentNumber, line.packageId, input, equipment);
                if (previous != null && previous.GetAttributeValue<OptionSetValue>("re_laborrole")?.Value == line.role &&
                    previous.GetAttributeValue<OptionSetValue>("re_timecategory")?.Value == line.time &&
                    previous.Contains("re_hourlycost") && previous.Contains("re_laborrate"))
                    Copy(previous, row, "re_hourlycost", "re_laborrate");
                else
                {
                    var key = line.role + ":" + line.time;
                    if (!rates.TryGetValue(key, out var rate))
                    {
                        var query = new QueryExpression("re_laborrate") {
                            ColumnSet = new ColumnSet("re_hourlycost"), TopCount = 2
                        };
                        query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                        query.Criteria.AddCondition("re_branch", ConditionOperator.Equal, branch.Id);
                        query.Criteria.AddCondition("re_laborrole", ConditionOperator.Equal, line.role);
                        query.Criteria.AddCondition("re_timecategory", ConditionOperator.Equal, line.time);
                        query.Criteria.AddCondition("re_effectivefrom", ConditionOperator.LessEqual, DateTime.UtcNow.Date);
                        var end = query.Criteria.AddFilter(LogicalOperator.Or);
                        end.AddCondition("re_effectiveto", ConditionOperator.Null);
                        end.AddCondition("re_effectiveto", ConditionOperator.GreaterEqual, DateTime.UtcNow.Date);
                        var matches = service.RetrieveMultiple(query).Entities;
                        if (matches.Count != 1 || !matches[0].Contains("re_hourlycost") ||
                            matches[0].GetAttributeValue<decimal>("re_hourlycost") < 0)
                            Fail("Labor rate is missing, invalid or ambiguous for the selected branch, role and time category.");
                        rate = matches[0]; rates.Add(key, rate);
                    }
                    row["re_hourlycost"] = new Money(decimal.Round(rate.GetAttributeValue<decimal>("re_hourlycost"), 2, MidpointRounding.AwayFromZero));
                    row["re_laborrate"] = rate.ToEntityReference();
                }
                row["re_name"] = "Custom labor";
                row["re_laborrole"] = new OptionSetValue(line.role);
                row["re_timecategory"] = new OptionSetValue(line.time);
                row["re_hours"] = line.hours;
                row["re_totalcost"] = new Money(decimal.Round(line.hours * row.GetAttributeValue<Money>("re_hourlycost").Value, 2, MidpointRounding.AwayFromZero));
                rows.Add(row);
            }
            foreach (var line in input.materialLines)
            {
                if (line.unitCostOverride.HasValue &&
                    (string.IsNullOrEmpty(line.catalogPartId) || line.pricingSource != null))
                    Fail("A unit cost override requires a catalog part.");
                if (!string.IsNullOrEmpty(line.id) && !seen.Add(line.id)) Fail("Duplicate custom line ID.");
                var previous = priorMaterial.FirstOrDefault(r => r.Id.ToString() == line.id);
                if (line.pricingSource == null && string.IsNullOrEmpty(line.catalogPartId) &&
                    PackageMaterialPricing.Source(previous ?? new Entity(Material)) != null)
                    Fail("Reload the current app before editing package/manual material.");
                if (line.quantity <= 0 || line.quantity > 100000 || decimal.Truncate(line.quantity) != line.quantity)
                    Fail("Material quantity must be a whole number from 1 to 100000.");
                if (
                    (line.pricingSource != "package" && string.IsNullOrEmpty(line.catalogPartId) &&
                        !(line.pricingSource == "manual" && line.partType == "kone") &&
                        (line.unitCost <= 0 || line.unitCost > 1000000000 || decimal.Round(line.unitCost, 10) != line.unitCost)))
                    Fail("Invalid material quantity or unit cost (maximum ten decimals).");
                var row = new Entity(Material, previous?.Id ?? Guid.NewGuid());
                var manualKone = line.pricingSource == "manual" && line.partType == "kone";
                if (!string.IsNullOrEmpty(line.catalogPartId) || manualKone) row[PackageMaterialPricing.Mode] = null;
                row["re_estimatepackage"] = packages.Single(p => Id(p, "re_repairpackage") == line.packageId).ToEntityReference();
                SetLineEquipment(row, previous, line.equipmentNumber, line.packageId, input, equipment);
                row["re_name"] = "Custom material";
                row["re_estimatematerialline"] = "Custom material";
                row["re_entereddescription"] = Required(line.description, 2000, "Material description");
                row["re_vendor"] = Optional(line.vendor, 100);
                row["re_partnumber"] = Required(line.part, 100, "Material part number");
                row["re_quantity"] = line.quantity;
                var unitCost = line.pricingSource != null && !manualKone
                    ? PackageMaterialPricing.Apply(line, previous, row)
                    : PartCatalog.Apply(service, line, previous, row, input, currency, ref partConfiguration);
                row["re_unitcost"] = new Money(decimal.Round(unitCost, 2, MidpointRounding.AwayFromZero));
                row["re_taxapplicable"] = line.pricingSource != "package";
                row["re_freightapplicable"] = line.pricingSource != "package";
                row["re_extendedcost"] = new Money(decimal.Round(line.quantity * unitCost, 2, MidpointRounding.AwayFromZero));
                var extended = line.quantity * unitCost;
                var tax = header.GetAttributeValue<decimal>("re_usetax");
                var freight = header.GetAttributeValue<decimal>("re_freight");
                row["re_taxamount"] = new Money(decimal.Round(extended * tax, 2, MidpointRounding.AwayFromZero));
                row["re_freightamount"] = new Money(decimal.Round(extended * freight, 2, MidpointRounding.AwayFromZero));
                row["re_totalcost"] = new Money(decimal.Round(extended * (1m + tax + freight), 2, MidpointRounding.AwayFromZero));
                rows.Add(row);
            }
            if (input.materialLines.Any(m => m.pricingSource == "package") &&
                ((header.GetAttributeValue<Money>("re_konesparessalespricevk13")?.Value ?? 0m) > 0m ||
                 rows.Any(r => r.GetAttributeValue<OptionSetValue>("re_parttype")?.Value == 126110000 ||
                    (r.LogicalName == Material && PackageMaterialPricing.Source(r) == null &&
                     !r.Contains("re_parttype") && LegacyKone(r.GetAttributeValue<string>("re_vendor"), r.GetAttributeValue<string>("re_partnumber"))))))
                Fail("Do not mix package KONE pricing with itemized or legacy KONE pricing. Remove the other KONE prices first.");
            if (rows.Any(r => r.GetAttributeValue<OptionSetValue>("re_parttype")?.Value == 126110000))
            {
                if ((header.GetAttributeValue<Money>("re_konesparessalespricevk13")?.Value ?? 0m) > 0m)
                    Fail("Clear the legacy aggregate VK13 price before saving itemized KONE parts.");
                if (rows.Any(r => r.LogicalName == Material && !r.Contains("re_parttype") && PackageMaterialPricing.Source(r) == null &&
                    LegacyKone(r.GetAttributeValue<string>("re_vendor"), r.GetAttributeValue<string>("re_partnumber"))))
                    Fail("Classify legacy KONE material before mixing it with itemized KONE parts.");
            }
            foreach (var row in rows)
            {
                row["re_repairestimate"] = header.ToEntityReference();
                row["ownerid"] = owner;
                row["transactioncurrencyid"] = currency;
            }
            return rows;
        }

        internal static void ApplyFields(Entity header, List<Field> fields, bool requirePricing = true)
        {
            if (fields.GroupBy(f => f.key).Any(g => g.Count() != 1)) Fail("Duplicate input field.");
            foreach (var field in fields)
            {
                var key = field.key;
                var value = field.value;
                if (TextFields.Contains(key))
                {
                    header[key] = Optional(value, new[] { "re_prospectaccount", "re_soldto", "re_billto", "re_payer" }.Contains(key) ? 50 :
                        key == "re_supervisor" || key == "re_leadcontactname" ? 100 :
                        key == "re_leadsourceemail" ? 254 : 10000);
                }
                else if (ChoiceFields.ContainsKey(key))
                {
                    if (string.IsNullOrEmpty(value)) { header[key] = null; continue; }
                    int choice;
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out choice))
                        Fail("Invalid choice: " + key);
                    header[key] = new OptionSetValue(choice);
                }
                else if (key == "re_numberoftechs")
                {
                    if (string.IsNullOrEmpty(value)) { header[key] = null; continue; }
                    int count;
                    if (!int.TryParse(value, out count) || count < 1 || count > 3) Fail("Technician count must be 1 to 3.");
                    header[key] = count;
                }
                else if (DecimalFields.Contains(key) || MoneyFields.Contains(key))
                {
                    if (string.IsNullOrEmpty(value))
                    {
                        header[key] = key == "re_usetax" || key == "re_freight" ? (object)0m : null;
                        continue;
                    }
                    decimal number;
                    if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number) || number < 0)
                        Fail("Invalid non-negative number: " + key);
                    if (key == "re_usetax" || key == "re_freight")
                    {
                        if (number > 100) Fail("Tax and freight must be between 0 and 100 percent.");
                        number /= 100m;
                    }
                    header[key] = MoneyFields.Contains(key) ? (object)new Money(number) : number;
                }
                else Fail("Unsupported draft field: " + key);
            }
            if (requirePricing)
            {
                if (!header.Contains("re_usetax") || header["re_usetax"] == null) header["re_usetax"] = 0m;
                if (!header.Contains("re_freight") || header["re_freight"] == null) header["re_freight"] = 0m;
                var leadSource = header.GetAttributeValue<OptionSetValue>("re_leadsource")?.Value;
                var leadSourceName = Required(header.GetAttributeValue<string>("re_leadcontactname"), 100, "Lead source name");
                var leadSourceEmail = Required(header.GetAttributeValue<string>("re_leadsourceemail"), 254, "Lead source email");
                if (leadSource != 126110000 && leadSource != 126110001 && leadSource != 126110002)
                    Fail("Lead source is required.");
                if (!System.Text.RegularExpressions.Regex.IsMatch(leadSourceEmail, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                    Fail("Lead source email must be a valid email address.");
            }
            foreach (var key in requirePricing ? new[] { "re_proposallanguage", "re_timecategory" } : new[] { "re_proposallanguage" })
                if (!header.Contains(key) || header[key] == null) Fail("Required input is missing: " + key);
        }

        static Draft SearchMasterRecords(IOrganizationService service, Draft input)
        {
            var search = input.search?.Trim() ?? "";
            var defaults = input.mode == "contactsearch" && search.Length == 0;
            if (!defaults && (search.Length < 2 || search.Length > 100))
                Fail("Enter at least two characters to search customer master data.");

            var result = new Draft();
            if (input.mode == "accountsearch")
            {
                var organization = SourceOrganizationForMarket(input.market);
                if (organization == null) Fail("Select a valid market before searching Accounts.");
                var query = new QueryExpression("account") {
                    ColumnSet = new ColumnSet("accountid", "accountnumber", "name"),
                    TopCount = 20
                };
                query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
                query.Criteria.AddCondition("re_salesforceaccountid", ConditionOperator.NotNull);
                query.Criteria.AddCondition("re_salesorganizations", ConditionOperator.Equal, organization);
                query.Criteria.AddCondition("accountnumber", ConditionOperator.NotNull);
                query.Criteria.AddCondition("name", ConditionOperator.NotNull);
                var match = new FilterExpression(LogicalOperator.Or);
                match.AddCondition("accountnumber", ConditionOperator.BeginsWith, search);
                match.AddCondition("name", ConditionOperator.BeginsWith, search);
                query.Criteria.AddFilter(match);
                query.AddOrder("name", OrderType.Ascending);
                query.AddOrder("accountid", OrderType.Ascending);
                result.accounts = service.RetrieveMultiple(query).Entities.Select(row => new AccountSearchResult {
                    id = row.Id.ToString("D"),
                    number = row.GetAttributeValue<string>("accountnumber"),
                    name = row.GetAttributeValue<string>("name")
                }).ToList();
                return result;
            }

            Guid accountId = Guid.Empty;
            if (input.mode != "contactsearch" || !Guid.TryParse(input.accountId, out accountId))
                Fail("Select a valid Account before searching Contacts.");
            var account = service.Retrieve("account", accountId,
                new ColumnSet("statecode", "re_salesforceaccountid", "re_salesorganizations"));
            Active(account);
            if (string.IsNullOrEmpty(account.GetAttributeValue<string>("re_salesforceaccountid")))
                Fail("The selected Account is not an imported source master.");
            var contactQuery = new QueryExpression("contact") {
                ColumnSet = new ColumnSet("contactid", "re_salesforcename", "fullname", "emailaddress1",
                    "telephone1", "mobilephone", "re_primarycontact"),
                TopCount = 21
            };
            contactQuery.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
            contactQuery.Criteria.AddCondition("parentcustomerid", ConditionOperator.Equal, accountId);
            contactQuery.Criteria.AddCondition("re_salesforcecontactid", ConditionOperator.NotNull);
            contactQuery.Criteria.AddCondition("re_sourceactive", ConditionOperator.Equal, true);
            if (!defaults)
            {
                var contactMatch = new FilterExpression(LogicalOperator.Or);
                contactMatch.AddCondition("re_salesforcename", ConditionOperator.BeginsWith, search);
                contactMatch.AddCondition("emailaddress1", ConditionOperator.BeginsWith, search);
                contactQuery.Criteria.AddFilter(contactMatch);
            }
            contactQuery.AddOrder("re_primarycontact", OrderType.Descending);
            contactQuery.AddOrder("re_salesforcename", OrderType.Ascending);
            contactQuery.AddOrder("contactid", OrderType.Ascending);
            var contactRows = service.RetrieveMultiple(contactQuery).Entities;
            result.contactsTruncated = contactRows.Count > 20;
            result.contacts = contactRows.Take(20).Select(row => {
                var option = CustomerContact(row);
                option.primary = row.GetAttributeValue<bool>("re_primarycontact");
                return option;
            }).Where(row => row.name.Length <= 100 && row.email.Length <= 100 && row.phone.Length <= 50).ToList();
            if (defaults && !string.IsNullOrEmpty(input.branchId))
            {
                Guid branchId;
                if (!Guid.TryParse(input.branchId, out branchId)) Fail("Select a valid Branch.");
                var branch = service.Retrieve("re_branch", branchId, new ColumnSet("statecode", "re_market"));
                Active(branch);
                if (branch.GetAttributeValue<OptionSetValue>("re_market")?.Value != input.market ||
                    account.GetAttributeValue<string>("re_salesorganizations") != SourceOrganizationForMarket(input.market))
                    Fail("Account and Branch must belong to the selected market.");
                LoadAccountLocations(service, accountId, branchId, result);
            }
            return result;
        }

        static void LoadAccountLocations(IOrganizationService service, Guid accountId, Guid branchId, Draft result)
        {
            // Source Location.Name is preserved in the import Memo, not Equipment Description.
            // Page equipment rows before deduplicating; repeated equipment must not hide later locations.
            var query = new QueryExpression("re_equipment") {
                ColumnSet = new ColumnSet("re_functionallocation", "re_sourceexportmetadata"),
                PageInfo = new PagingInfo { Count = 100, PageNumber = 1 }
            };
            query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);
            query.Criteria.AddCondition("re_branch", ConditionOperator.Equal, branchId);
            query.Criteria.AddCondition("re_customeraccount", ConditionOperator.Equal, accountId);
            query.AddOrder("re_functionallocation", OrderType.Ascending);
            query.AddOrder("re_equipmentid", OrderType.Ascending);
            var numbers = new SortedSet<string>(StringComparer.Ordinal);
            var options = new List<AccountLocationOption>();
            while (true)
            {
                var page = service.RetrieveMultiple(query);
                foreach (var row in page.Entities)
                {
                    var number = row.GetAttributeValue<string>("re_functionallocation");
                    if (string.IsNullOrWhiteSpace(number) || number.Length > 100)
                    {
                        result.locationNamesUnavailable = true;
                        continue;
                    }
                    numbers.Add(number);
                    var raw = row.GetAttributeValue<string>("re_sourceexportmetadata");
                    if (string.IsNullOrWhiteSpace(raw))
                    {
                        result.locationNamesUnavailable = true;
                        continue;
                    }
                    SourceLocationExport source;
                    if (raw.Length > 100000) Fail("Equipment source location metadata exceeds its import limit.");
                    try
                    {
                        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(raw)))
                            source = (SourceLocationExport)new DataContractJsonSerializer(typeof(SourceLocationExport)).ReadObject(stream);
                    }
                    catch (SerializationException)
                    {
                        Fail("Equipment source location metadata is invalid. Correct the imported mapping before fetching locations.");
                        return;
                    }
                    if (source == null || source.number?.value != number || string.IsNullOrWhiteSpace(source.name?.value))
                    {
                        result.locationNamesUnavailable = true;
                        continue;
                    }
                    var name = source.name.value;
                    if (name.Length > 300)
                    {
                        result.locationDescriptionsTooLong = true;
                        continue;
                    }
                    if (!options.Any(option => option.number == number && option.name == name))
                        options.Add(new AccountLocationOption { number = number, name = name });
                }
                if (numbers.Count > 20 || options.Count > 20 || (page.MoreRecords && query.PageInfo.PageNumber == 20))
                {
                    result.locationsTruncated = result.locationDescriptionsTruncated = true;
                    break;
                }
                if (!page.MoreRecords) break;
                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = page.PagingCookie;
            }
            result.locations = numbers.Take(20).ToList();
            result.locationOptions = options.OrderBy(option => option.number, StringComparer.Ordinal)
                .ThenBy(option => option.name, StringComparer.Ordinal).Take(20).ToList();
            result.locationDescriptions = result.locationOptions.Select(option => option.name)
                .Distinct(StringComparer.Ordinal).ToList();
        }

        static string SourceOrganizationForMarket(int market)
        {
            return market == 126110000 ? "MKOF" :
                market == 126110001 ? "CKE" :
                market == 126110002 ? "CKQ" : null;
        }

        static string CustomerValue(string master, string entered)
        {
            return string.IsNullOrWhiteSpace(master) ? entered : master;
        }

        static string ValidatedPhone(string value)
        {
            if (value == null || value.Length == 0) return value;
            if (!System.Text.RegularExpressions.Regex.IsMatch(value, @"\A\+?[0-9(). -]*\z") ||
                !System.Text.RegularExpressions.Regex.IsMatch(value, @"\d"))
                Fail("Customer phone must contain digits and only the supported phone characters +, -, parentheses, period and spaces.");
            return value;
        }

        internal static ContactSearchResult CustomerContact(Entity contact)
        {
            return contact == null ? null : new ContactSearchResult {
                id = contact.Id.ToString("D"),
                name = CustomerValue(contact.GetAttributeValue<string>("re_salesforcename"),
                    contact.GetAttributeValue<string>("fullname")) ?? "",
                email = contact.GetAttributeValue<string>("emailaddress1") ?? "",
                phone = CustomerValue(contact.GetAttributeValue<string>("telephone1"),
                    contact.GetAttributeValue<string>("mobilephone")) ?? ""
            };
        }

        internal static Tuple<Entity, Entity, string, string, string, string, string> ResolveCustomerSelection(
            IOrganizationService service, string accountId, string contactId, int market,
            string enteredName = null, string enteredEmail = null, string enteredPhone = null)
        {
            Guid accountGuid = Guid.Empty;
            Guid contactGuid = Guid.Empty;
            if (!Guid.TryParse(accountId, out accountGuid))
                Fail("Select an Account from Dataverse.");
            var account = service.Retrieve("account", accountGuid,
                new ColumnSet("statecode", "re_salesforceaccountid", "re_salesorganizations", "accountnumber", "name"));
            Active(account);
            if (string.IsNullOrEmpty(account.GetAttributeValue<string>("re_salesforceaccountid")) ||
                account.GetAttributeValue<string>("re_salesorganizations") != SourceOrganizationForMarket(market))
                Fail("The selected Account is not an imported source master.");
            Entity contact = null;
            if (!string.IsNullOrWhiteSpace(contactId))
            {
                if (!Guid.TryParse(contactId, out contactGuid)) Fail("Select a valid Contact from Dataverse.");
                contact = service.Retrieve("contact", contactGuid,
                    new ColumnSet("statecode", "parentcustomerid", "re_salesforcecontactid", "re_sourceactive",
                        "re_salesforcename", "fullname", "emailaddress1", "telephone1", "mobilephone"));
                Active(contact);
                var parent = contact.GetAttributeValue<EntityReference>("parentcustomerid");
                if (string.IsNullOrEmpty(contact.GetAttributeValue<string>("re_salesforcecontactid")) ||
                    !contact.GetAttributeValue<bool>("re_sourceactive") || parent == null ||
                    parent.LogicalName != "account" || parent.Id != accountGuid)
                    Fail("The selected Contact is not active under the selected Account.");
            }
            var name = Required(CustomerValue(CustomerValue(contact?.GetAttributeValue<string>("re_salesforcename"),
                contact?.GetAttributeValue<string>("fullname")), enteredName), 100, "Customer name");
            var email = Required(CustomerValue(contact?.GetAttributeValue<string>("emailaddress1"), enteredEmail), 100, "Customer email");
            if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                Fail("Customer email must be a valid email address.");
            var masterPhone = CustomerValue(contact?.GetAttributeValue<string>("telephone1"),
                contact?.GetAttributeValue<string>("mobilephone"));
            var phone = Optional(string.IsNullOrWhiteSpace(masterPhone) ? ValidatedPhone(enteredPhone) : masterPhone, 50);
            return Tuple.Create(account, contact, name, email,
                phone,
                account.GetAttributeValue<string>("accountnumber"), account.GetAttributeValue<string>("name"));
        }

        static Draft Read(IOrganizationService service, Guid id, bool forClone = false)
        {
            var row = service.Retrieve(Estimate, id, new ColumnSet(true));
            Active(row);
            var status = row.GetAttributeValue<OptionSetValue>("re_estimatestatus")?.Value;
            if (status != DraftStatus && status != 126110002 && !(forClone && status == 126110001))
                Fail("This estimate status cannot be opened here.");
            var result = new Draft {
                mode = "save", status = status.Value, id = id.ToString(), version = row.RowVersion,
                number = row.GetAttributeValue<string>("re_name"), title = row.GetAttributeValue<string>("re_estimatename"),
                branchId = Id(row, "re_branch"), stateId = Id(row, "re_buildingprovincestate"),
                equipmentTypeId = Id(row, "re_equipmenttype"), jobTypeId = Id(row, "re_jobtype"),
                building = row.GetAttributeValue<string>("re_buildingname") ?? "", customer = row.GetAttributeValue<string>("re_customername"),
                email = row.GetAttributeValue<string>("re_customeremail"), phone = row.GetAttributeValue<string>("re_customerphone"),
                salesperson = row.GetAttributeValue<EntityReference>("re_salesperson")?.Name,
                pricingState = row.GetAttributeValue<string>("re_calculationversion"),
                market = row.GetAttributeValue<OptionSetValue>("re_market").Value
            };
            var linkedAccount = row.GetAttributeValue<EntityReference>("re_customeraccount");
            if (linkedAccount != null)
            {
                var account = service.Retrieve("account", linkedAccount.Id, new ColumnSet("accountnumber", "name"));
                result.accountId = linkedAccount.Id.ToString("D");
                result.accountNumber = account.GetAttributeValue<string>("accountnumber");
                result.accountName = account.GetAttributeValue<string>("name");
            }
            var linkedContact = row.GetAttributeValue<EntityReference>("re_customercontact");
            if (linkedContact != null)
            {
                var contact = service.Retrieve("contact", linkedContact.Id,
                    new ColumnSet("re_salesforcename", "fullname", "emailaddress1", "telephone1", "mobilephone"));
                result.contactId = linkedContact.Id.ToString("D");
                result.contactMaster = CustomerContact(contact);
                result.customer = CustomerValue(CustomerValue(contact.GetAttributeValue<string>("re_salesforcename"),
                    contact.GetAttributeValue<string>("fullname")), result.customer);
                result.email = CustomerValue(contact.GetAttributeValue<string>("emailaddress1"), result.email);
                result.phone = CustomerValue(CustomerValue(contact.GetAttributeValue<string>("telephone1"),
                    contact.GetAttributeValue<string>("mobilephone")), result.phone);
            }
            var export = row.GetAttributeValue<EntityReference>("re_exportrequest");
            if (export != null && !forClone)
            {
                var request = service.Retrieve("re_estimateexport", export.Id,
                    new ColumnSet("re_estimate", "re_deliverystate", "re_workbookurl"));
                if (request.GetAttributeValue<EntityReference>("re_estimate")?.Id != id)
                    Fail("RE-151|EXPORT_PARENT_INVALID");
                result.exportDelivery = new ExportDelivery {
                    requestId = export.Id.ToString("D"), state = request.GetAttributeValue<string>("re_deliverystate"),
                    workbookUrl = request.GetAttributeValue<string>("re_workbookurl")
                };
            }
            foreach (var key in TextFields.Concat(DecimalFields).Concat(MoneyFields).Concat(ChoiceFields.Keys).Concat(new[] { "re_numberoftechs" }))
            {
                object value;
                row.Attributes.TryGetValue(key, out value);
                if (value is OptionSetValue option) value = option.Value;
                if (value is Money money) value = money.Value;
                if ((key == "re_usetax" || key == "re_freight") && value is decimal rate) value = rate * 100m;
                result.fields.Add(new Field { key = key, value = value == null ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) });
            }
            var equipmentRows = Children(service, Equipment, id);
            foreach (var e in equipmentRows.OrderBy(e => e.GetAttributeValue<int>("re_sequence")))
                result.equipment.Add(new EquipmentInput {
                    id = Id(e, "re_equipment"), matched = e.Contains("re_equipment"),
                    number = e.GetAttributeValue<string>("re_equipmentnumber"), name = e.GetAttributeValue<string>("re_equipmentnamesnapshot"),
                    location = e.GetAttributeValue<string>("re_functionallocation"), customer = e.GetAttributeValue<string>("re_soldtoname"),
                    oem = e.GetAttributeValue<string>("re_oem"), age = e.Contains("re_equipmentage") ? (int?)e.GetAttributeValue<int>("re_equipmentage") : null
                });
            var laborRows = Children(service, Labor, id);
            var materialRows = Children(service, Material, id);
            var packageRows = Children(service, Package, id);
            Func<Entity, string> linkedPackage = line => {
                var link = line.GetAttributeValue<EntityReference>("re_estimatepackage");
                if (link != null)
                {
                    var package = packageRows.FirstOrDefault(p => p.Id == link.Id);
                    if (package == null) Fail("Custom line points to a package outside this estimate.");
                    return Id(package, "re_repairpackage");
                }
                var custom = packageRows.Where(p => p.GetAttributeValue<bool>("re_iscustompackage")).ToList();
                return custom.Count == 1 ? Id(custom[0], "re_repairpackage") : null;
            };
            if (laborRows.Any(e => new[] { "re_laborrole", "re_timecategory", "re_hours", "re_hourlycost" }.Any(k => !e.Contains(k))))
                Fail("Saved labor snapshot is incomplete. Ask an administrator to correct it before editing.");
            if (materialRows.Any(e => new[] { "re_entereddescription", "re_quantity", "re_unitcost" }.Any(k => !e.Contains(k))))
                Fail("Saved material snapshot is incomplete. Ask an administrator to correct it before editing.");
            result.laborLines = laborRows.OrderBy(e => e.Id).Select(e => new LaborInput {
                id = e.Id.ToString(), packageId = linkedPackage(e), role = e.GetAttributeValue<OptionSetValue>("re_laborrole")?.Value ?? 0,
                equipmentNumber = LineEquipmentNumber(e, equipmentRows),
                time = e.GetAttributeValue<OptionSetValue>("re_timecategory")?.Value ?? 0,
                hours = e.GetAttributeValue<decimal>("re_hours"), rate = e.GetAttributeValue<Money>("re_hourlycost").Value
            }).ToList();
            result.materialLines = materialRows.OrderBy(e => e.Id).Select(e => new MaterialInput {
                id = e.Id.ToString(), packageId = linkedPackage(e), description = e.GetAttributeValue<string>("re_entereddescription"),
                equipmentNumber = LineEquipmentNumber(e, equipmentRows),
                vendor = e.GetAttributeValue<string>("re_vendor"), part = e.GetAttributeValue<string>("re_partnumber"),
                quantity = e.GetAttributeValue<decimal>("re_quantity"),
                unitCost = e.GetAttributeValue<decimal?>("re_unitcostprecise") ?? e.GetAttributeValue<Money>("re_unitcost").Value,
                pricingSource = PartCatalog.IsManualKone(e) ? "manual" : PackageMaterialPricing.Source(e),
                partType = PackageMaterialPricing.Source(e) == "package" ? "kone" :
                    PartCatalog.TypeName(e.GetAttributeValue<OptionSetValue>("re_parttype")) ??
                    (PackageMaterialPricing.Source(e) == "manual" ? "non-kone" : null),
                catalogPartId = e.GetAttributeValue<EntityReference>("re_sparepart")?.Id.ToString(),
                markupPercent = e.GetAttributeValue<decimal?>("re_markuppct"),
                unitPrice = e.GetAttributeValue<decimal?>("re_unitpriceprecise"),
                sellingPrice = e.GetAttributeValue<decimal?>("re_sellingprice"),
                catalogDetails = PartCatalog.ReadDetails(e),
                uom = e.GetAttributeValue<string>("re_uom")
            }).ToList();
            foreach (var p in packageRows.OrderBy(p => p.GetAttributeValue<int?>("re_sequence") ??
                p.GetAttributeValue<OptionSetValue>("re_packagerole").Value - 126110000))
                result.packages.Add(new PackageInput {
                    id = Id(p, "re_repairpackage"), number = p.GetAttributeValue<string>("re_packagenumber"),
                    nameEn = p.GetAttributeValue<string>("re_packagenameen") ?? "",
                    nameFr = p.GetAttributeValue<bool>("re_customnamefrcleared") ? "" : p.GetAttributeValue<string>("re_packagenamefr"),
                    scopeEn = p.GetAttributeValue<string>("re_proposalscopeen") ?? "",
                    scopeFr = p.GetAttributeValue<bool>("re_customscopefrcleared") ? "" : p.GetAttributeValue<string>("re_proposalscopefr"),
                    hours = p.GetAttributeValue<decimal>("re_mechanichoursperunit"),
                    material = p.GetAttributeValue<Money>("re_materialcostperunit").Value,
                    materialBeforeMarkup = p.GetAttributeValue<Money>(PackageMaterialPricing.Cost)?.Value,
                    equipmentNumbers = RepairEstimator.Shared.PackageEquipmentSnapshot.Read(p, result.equipment.Select(e => e.number)),
                    isCustom = p.GetAttributeValue<bool>("re_iscustompackage"), isTimeMaterial = p.GetAttributeValue<bool>("re_istimematerial")
                });
            if (Encoding.UTF8.GetByteCount(Serialize(result)) > 1000000)
                Fail("Draft response exceeds the technical size budget. Split this request into smaller estimates.");
            return result;
        }

        internal static RequestorProfile ReadRequestor(IOrganizationService service, Guid userId)
        {
            var user = service.Retrieve("systemuser", userId, new ColumnSet("fullname", "internalemailaddress"));
            var name = Required(user.GetAttributeValue<string>("fullname"), 100, "Repair requestor name");
            var email = Required(user.GetAttributeValue<string>("internalemailaddress"), 254, "Repair requestor email");
            if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                Fail("Repair requestor email must be a valid email address.");
            return new RequestorProfile { name = name, email = email };
        }

        static bool LegacyKone(string vendor, string part)
        {
            return new[] { "KONE", "Spares" }.Any(s => (vendor ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0)
                || new[] { "KM", "US" }.Any(s => (part ?? "").IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        [DataContract]
        public sealed class ChoiceOption
        {
            [DataMember] public int value;
            [DataMember] public string en;
            [DataMember] public string fr;
        }
        [DataContract]
        public sealed class ChoiceField
        {
            [DataMember] public string key;
            [DataMember] public List<ChoiceOption> options = new List<ChoiceOption>();
        }
        [DataContract]
        public sealed class Choices
        {
            [DataMember] public string mode = "choices";
            [DataMember] public List<ChoiceField> fields = new List<ChoiceField>();
        }
        static List<ChoiceOption> ChoiceOptions(IOrganizationService service, string name)
        {
            var response = (RetrieveOptionSetResponse)service.Execute(new RetrieveOptionSetRequest {
                Name = name, RetrieveAsIfPublished = false
            });
            var metadata = response.OptionSetMetadata as OptionSetMetadata;
            if (metadata == null || metadata.Options.Count == 0)
                Fail("Published choice " + name + " is unavailable.");
            var options = new List<ChoiceOption>();
            foreach (var option in metadata.Options)
            {
                var english = option.Label?.LocalizedLabels?.FirstOrDefault(label => label.LanguageCode == 1033)?.Label
                    ?? option.Label?.UserLocalizedLabel?.Label;
                if (!option.Value.HasValue || string.IsNullOrWhiteSpace(english))
                    Fail("Published choice " + name + " has an option without a value or label.");
                options.Add(new ChoiceOption {
                    value = option.Value.Value, en = english,
                    fr = option.Label?.LocalizedLabels?.FirstOrDefault(label => label.LanguageCode == 1036)?.Label
                });
            }
            return options;
        }
        static Choices ReadChoices(IOrganizationService service)
        {
            var sets = new Dictionary<string, List<ChoiceOption>>();
            var result = new Choices();
            foreach (var field in ChoiceFields)
            {
                List<ChoiceOption> options;
                if (!sets.TryGetValue(field.Value, out options))
                    sets[field.Value] = options = ChoiceOptions(service, field.Value);
                result.fields.Add(new ChoiceField { key = field.Key, options = options });
            }
            return result;
        }
        internal static void ValidateChoices(IOrganizationService service, Entity header)
        {
            var sets = new Dictionary<string, List<ChoiceOption>>();
            foreach (var field in ChoiceFields)
            {
                var selected = header.GetAttributeValue<OptionSetValue>(field.Key);
                if (selected == null) continue;
                List<ChoiceOption> options;
                if (!sets.TryGetValue(field.Value, out options))
                    sets[field.Value] = options = ChoiceOptions(service, field.Value);
                if (!options.Any(option => option.value == selected.Value))
                    Fail("Invalid published choice for " + field.Key + ". Reload the form and select a valid value.");
            }
        }

        static List<Entity> Children(IOrganizationService service, string table, Guid id)
        {
            var query = new QueryExpression(table) { ColumnSet = new ColumnSet(true),
                PageInfo = new PagingInfo { Count = 100, PageNumber = 1 } };
            query.Criteria.AddCondition("re_repairestimate", ConditionOperator.Equal, id);
            query.AddOrder(table + "id", OrderType.Ascending);
            var rows = new List<Entity>();
            do
            {
                var records = service.RetrieveMultiple(query);
                rows.AddRange(records.Entities);
                if (rows.Count > MaxChildOperations) Fail("Draft exceeds the technical processing budget.");
                if (!records.MoreRecords) return rows;
                if (records.Entities.Count == 0) Fail("Invalid draft paging response.");
                query.PageInfo.PageNumber++;
                query.PageInfo.PagingCookie = records.PagingCookie;
            } while (true);
        }
        static EntityReference Reference(IOrganizationService service, string table, string id)
        {
            var row = service.Retrieve(table, Guid.Parse(id), new ColumnSet("statecode"));
            Active(row);
            return row.ToEntityReference();
        }
        static string Id(Entity row, string key) => row.GetAttributeValue<EntityReference>(key)?.Id.ToString() ?? "";
        static void Active(Entity row) { if (row.GetAttributeValue<OptionSetValue>("statecode")?.Value != 0) Fail("Selected record is inactive."); }
        static void Copy(Entity source, Entity target, params string[] fields)
        { foreach (var field in fields) if (source.Contains(field)) target[field] = source[field]; }
        static string Required(string value, int max, string name)
        { if (string.IsNullOrWhiteSpace(value)) Fail(name + " is required."); return Optional(value.Trim(), max); }
        static string Optional(string value, int max)
        { if (value != null && value.Length > max) Fail("Text exceeds " + max + " characters."); return string.IsNullOrEmpty(value) ? null : value; }
        static void Fail(string message) { throw new InvalidPluginExecutionException(message); }
        static void ValidateSubmissionPdf(Draft input)
        {
            if (input.mode != "submit") return;
            if (input.submissionPdf == null) Fail("RE-151|SUBMISSION_PDF_REQUIRED");
            if (string.IsNullOrWhiteSpace(input.submissionPdf.filename) || input.submissionPdf.filename.Length > 200 ||
                !input.submissionPdf.filename.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(input.submissionPdf.attachmentBase64) ||
                input.submissionPdf.attachmentBase64.Length > MaxSubmissionPdfBase64Chars)
                Fail("RE-151|SUBMISSION_PDF_INVALID");
        }
        static void ValidatePayloadSize(string json, int maxPayloadBytes)
        {
            if (json == null || json.Length > maxPayloadBytes || Encoding.UTF8.GetByteCount(json) > maxPayloadBytes)
                throw new InvalidPluginExecutionException("Draft exceeds the 200000-byte request budget. Split this request into smaller estimates.");
        }
        internal static T Deserialize<T>(string json)
        {
            return Deserialize<T>(json, MaxPayloadBytes);
        }
        internal static T Deserialize<T>(string json, int maxPayloadBytes)
        {
            if (json == null || json.Length > maxPayloadBytes || Encoding.UTF8.GetByteCount(json) > maxPayloadBytes)
                throw new InvalidPluginExecutionException(maxPayloadBytes == MaxSubmissionPayloadBytes
                    ? "Submission with PDF exceeds the 900000-byte request budget."
                    : "Draft exceeds the 200000-byte request budget. Split this request into smaller estimates.");
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }
        internal static string Serialize<T>(T value)
        {
            using (var stream = new MemoryStream())
            { new DataContractJsonSerializer(typeof(T)).WriteObject(stream, value); return Encoding.UTF8.GetString(stream.ToArray()); }
        }
    }
}
