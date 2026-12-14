using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using RepairEstimator.Drafts;

static class DraftServiceTests
{
    static readonly MethodInfo Save = typeof(DraftPlugin).GetMethod("Save", BindingFlags.Static | BindingFlags.NonPublic);
    static readonly MethodInfo Read = typeof(DraftPlugin).GetMethod("Read", BindingFlags.Static | BindingFlags.NonPublic);
    static readonly Guid User = Guid.NewGuid(), Branch = Guid.NewGuid(), Country = Guid.NewGuid(),
        Currency = Guid.NewGuid(), Province = Guid.NewGuid(), Type = Guid.NewGuid(), JobType = Guid.NewGuid(),
        MasterEquipment = Guid.NewGuid(), MasterPackage = Guid.NewGuid(), Account = Guid.NewGuid();

    static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Run(FakeService service, Draft input) =>
        Save.Invoke(null, new object[] { service, User, input, Guid.Parse(input.id) });
    static Draft Load(FakeService service, Draft input) =>
        (Draft)Read.Invoke(null, new object[] { service, Guid.Parse(input.id), false });
    static void Reject(Action action, string expected)
    {
        try { action(); }
        catch (TargetInvocationException e) when (e.InnerException is InvalidPluginExecutionException &&
            e.InnerException.Message.Contains(expected)) { return; }
        throw new Exception("Expected rejection: " + expected);
    }

    public static void TestCustomerDefaults()
    {
        Func<string, string, string> rawLocation = (number, name) =>
            "{\"Location.Functional_Location_SAP_Number__c\":{\"storage\":\"s\",\"value\":\"" + number +
            "\"},\"Location.Name\":{\"storage\":\"s\",\"value\":\"" + name + "\"}}";
        var service = Setup();
        var accountId = Guid.NewGuid();
        service.Add(new Entity("account", accountId) {
            ["re_salesforceaccountid"] = "source-account", ["re_salesorganizations"] = "MKOF"
        });
        var firstContact = Guid.NewGuid();
        service.Add(new Entity("contact", firstContact) {
            ["parentcustomerid"] = new EntityReference("account", accountId),
            ["re_salesforcecontactid"] = "source-contact", ["re_sourceactive"] = true,
            ["re_salesforcename"] = "Source Contact", ["emailaddress1"] = "test@example.invalid",
            ["re_primarycontact"] = true
        });
        service.Add(new Entity("contact", Guid.NewGuid()) {
            ["parentcustomerid"] = new EntityReference("account", Guid.NewGuid()),
            ["re_salesforcecontactid"] = "other", ["re_sourceactive"] = true,
            ["re_salesforcename"] = "Other Account Contact", ["emailaddress1"] = "other@example.invalid"
        });
        service.Add(new Entity("contact", Guid.NewGuid()) {
            ["parentcustomerid"] = new EntityReference("account", accountId),
            ["re_salesforcecontactid"] = "inactive", ["re_sourceactive"] = false,
            ["re_salesforcename"] = "Inactive Contact", ["emailaddress1"] = "inactive@example.invalid"
        });
        foreach (var location in new[] { "Site A", "Site A", "Site B" })
            service.Add(new Entity("re_equipment", Guid.NewGuid()) {
                ["re_customeraccount"] = new EntityReference("account", accountId),
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = location,
                ["re_description"] = "Not the location name",
                ["re_sourceexportmetadata"] = rawLocation(location, "Building A")
            });
        service.Add(new Entity("re_equipment", Guid.NewGuid()) {
            ["re_customeraccount"] = new EntityReference("account", accountId),
            ["re_branch"] = new EntityReference("re_branch", Guid.NewGuid()), ["re_functionallocation"] = "Other Branch",
            ["re_description"] = "Wrong Branch Description",
            ["re_sourceexportmetadata"] = rawLocation("Other Branch", "Wrong Branch")
        });
        var input = new Draft { mode = "contactsearch", search = "", accountId = accountId.ToString(),
            branchId = Branch.ToString(), market = 126110000 };
        var search = typeof(DraftPlugin).GetMethod("SearchMasterRecords", BindingFlags.Static | BindingFlags.NonPublic);
        Func<Draft> get = () => (Draft)search.Invoke(null, new object[] { service, input });
        var before = service.Rows.Count;
        var result = get();
        Assert(result.contacts.Count == 1 && result.contacts[0].id == firstContact.ToString() &&
            result.contacts[0].primary && result.contacts[0].phone == "", "Only eligible linked Contacts, preserving primary flag");
        Assert(result.locations.SequenceEqual(new[] { "Site A", "Site B" }), "Distinct Account-and-Branch locations only");
        Assert(result.locationDescriptions.SequenceEqual(new[] { "Building A" }) &&
            !result.locationDescriptionsTruncated && !result.locationDescriptionsTooLong,
            "Source Location.Name, never Equipment Description, provides the location descriptions");
        Assert(result.locationOptions.Count == 2 && result.locationOptions[0].number == "Site A" &&
            result.locationOptions[1].number == "Site B", "Same names at different locations remain separate choices");
        for (var i = 0; i < 120; i++)
            service.Add(new Entity("re_equipment", Guid.NewGuid()) {
                ["re_customeraccount"] = new EntityReference("account", accountId),
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Site A",
                ["re_sourceexportmetadata"] = rawLocation("Site A", "Building A")
            });
        Assert(get().locationOptions.Count == 2 && !get().locationDescriptionsTruncated,
            "Repeated Equipment across pages does not truncate distinct locations");
        service.Add(new Entity("re_equipment", Guid.NewGuid()) {
            ["re_customeraccount"] = new EntityReference("account", Guid.NewGuid()),
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Wrong Account",
            ["re_sourceexportmetadata"] = rawLocation("Wrong Account", "Wrong Account")
        });
        var inactiveEquipment = new Entity("re_equipment", Guid.NewGuid()) {
            ["re_customeraccount"] = new EntityReference("account", accountId),
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Inactive",
            ["re_sourceexportmetadata"] = rawLocation("Inactive", "Inactive Building")
        };
        service.Add(inactiveEquipment);
        inactiveEquipment["statecode"] = new OptionSetValue(1);
        service.Add(new Entity("re_equipment", Guid.NewGuid()) {
            ["re_customeraccount"] = new EntityReference("account", accountId),
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Long A",
            ["re_sourceexportmetadata"] = rawLocation("Long A", new string('X', 300))
        });
        service.Add(new Entity("re_equipment", Guid.NewGuid()) {
            ["re_customeraccount"] = new EntityReference("account", accountId),
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Long B",
            ["re_sourceexportmetadata"] = rawLocation("Long B", new string('Y', 301))
        });
        result = get();
        Assert(result.locationDescriptions.Count == 2 && result.locationDescriptionsTooLong &&
            result.locationDescriptions.All(value => value.Length <= 300),
            "Description length uses the persisted 300-character contract, never truncating source");
        before = service.Rows.Count;
        get();
        Assert(service.Rows.Count == before && service.Deletes == 0, "Defaults must not mutate records");
        var missingName = new Entity("re_equipment", Guid.NewGuid()) {
            ["re_customeraccount"] = new EntityReference("account", accountId),
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Missing",
            ["re_description"] = "Must never become a location"
        };
        service.Add(missingName);
        Assert(get().locationNamesUnavailable && !get().locationDescriptions.Contains("Must never become a location"),
            "Missing raw name is explicit and never falls back to Equipment Description");
        missingName["re_sourceexportmetadata"] = rawLocation("Wrong number", "Unverified");
        Assert(get().locationNamesUnavailable && !get().locationDescriptions.Contains("Unverified"),
            "Source number must agree with the typed imported functional-location number");
        missingName["re_sourceexportmetadata"] = "not JSON";
        Reject(() => get(), "source location metadata is invalid");
        service.Rows.Remove(missingName.Id);
        input.search = "S";
        Reject(() => get(), "at least two characters");
        input.search = "Source";
        Assert(get().contacts.Count == 1, "Existing prefix search must still work");
        input.search = ""; input.market = 126110001;
        Reject(() => get(), "selected market");
        input.market = 126110000;
        for (var i = 0; i < 21; i++)
        {
            service.Add(new Entity("contact", Guid.NewGuid()) {
                ["parentcustomerid"] = new EntityReference("account", accountId),
                ["re_salesforcecontactid"] = "contact" + i, ["re_sourceactive"] = true,
                ["re_salesforcename"] = "Contact " + i, ["emailaddress1"] = "test@example.invalid"
            });
            service.Add(new Entity("re_equipment", Guid.NewGuid()) {
                ["re_customeraccount"] = new EntityReference("account", accountId),
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Extra " + i,
                ["re_sourceexportmetadata"] = rawLocation("Extra " + i, "Extra Building " + i)
            });
        }
        result = get();
        Assert(result.contactsTruncated && result.contacts.Count == 20, "Contact truncation must be explicit");
        Assert(result.locationsTruncated && result.locations.Count == 20, "Location truncation must be explicit");
        Assert(result.locationDescriptionsTruncated && result.locationDescriptions.Count <= 20,
            "Distinct location result limits are explicit");
        var bounded = Setup();
        bounded.Add(service.Rows[accountId]);
        for (var i = 0; i < 2001; i++)
            bounded.Add(new Entity("re_equipment", Guid.NewGuid()) {
                ["re_customeraccount"] = new EntityReference("account", accountId),
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_functionallocation"] = "Repeated",
                ["re_sourceexportmetadata"] = rawLocation("Repeated", "Repeated building")
            });
        result = (Draft)search.Invoke(null, new object[] { bounded, input });
        Assert(result.locationOptions.Count == 1 && result.locationDescriptionsTruncated,
            "The 2,000-row scan cap prevents an inferred sole location from incomplete data");
        bounded.Rows.Remove(bounded.Rows.Values.Last(row => row.LogicalName == "re_equipment").Id);
        result = (Draft)search.Invoke(null, new object[] { bounded, input });
        Assert(result.locationOptions.Count == 1 && !result.locationDescriptionsTruncated,
            "Exactly 2,000 rows with no further page is complete");
    }

    static FakeService Setup()
    {
        var service = new FakeService();
        service.Add(new Entity("account", Account) {
            ["re_salesforceaccountid"] = "draft-fixture-account", ["re_salesorganizations"] = "MKOF",
            ["accountnumber"] = "00001", ["name"] = "Fixture Account"
        });
        service.Add(new Entity("re_branch", Branch) {
            ["re_country"] = new EntityReference("re_country", Country),
            ["re_currency"] = new EntityReference("transactioncurrency", Currency),
            ["re_branchnumber"] = "BR-1",
            ["re_market"] = new OptionSetValue(126110000)
        });
        service.Add(new Entity("re_stateprovince", Province) { ["re_country"] = new EntityReference("re_country", Country) });
        service.Add(new Entity("re_equipmenttype", Type));
        service.Add(new Entity("re_jobtype", JobType));
        service.Add(new Entity("re_equipment", MasterEquipment) {
            ["re_branch"] = new EntityReference("re_branch", Branch),
            ["re_equipment"] = "E1", ["re_equipmentname"] = "Master equipment name", ["re_equipmentage"] = 20
        });
        service.Add(new Entity("re_repairpackage", MasterPackage) {
            ["re_packagenumber"] = "P1", ["re_packagenameen"] = "Master package",
            ["re_proposalscopeen"] = "Master scope", ["re_mechanichours"] = 2.5m,
            ["re_materialmisctaxcost"] = new Money(125m),
            ["re_country"] = new EntityReference("re_country", Country),
            ["re_currency"] = new EntityReference("transactioncurrency", Currency),
            ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
        });
        return service;
    }

    static Draft Input() => new Draft {
        mode = "save", id = Guid.NewGuid().ToString(), title = "Draft", building = "Building",
        customer = "Customer", email = "customer@example.invalid", accountId = Account.ToString(),
        branchId = Branch.ToString(), stateId = Province.ToString(),
        equipmentTypeId = Type.ToString(), jobTypeId = JobType.ToString(), market = 126110000,
        fields = new List<Field> {
            new Field {key="re_proposallanguage",value="126110000"},
            new Field {key="re_timecategory",value="126110000"},
            new Field {key="re_leadsource",value="126110000"},
            new Field {key="re_leadcontactname",value="Repair Requestor"},
            new Field {key="re_leadsourceemail",value="requestor@example.invalid"},
            new Field {key="re_usetax",value="5"}, new Field {key="re_freight",value="0"}
        },
        equipment = new List<EquipmentInput> {
            new EquipmentInput {id=MasterEquipment.ToString(),number="E1",matched=true,name="Forged"}
        },
        packages = new List<PackageInput> {
            new PackageInput {id=MasterPackage.ToString(),hours=999,material=999,nameEn="Forged"}
        }
    };

    public static void TestCustomerPhoneValidation()
    {
        var accountId = Guid.NewGuid();
        Func<FakeService> setup = () => {
            var service = Setup();
            service.Add(new Entity("account", accountId) {
                ["re_salesforceaccountid"] = "source-account", ["re_salesorganizations"] = "MKOF",
                ["accountnumber"] = "A1", ["name"] = "Account"
            });
            return service;
        };
        foreach (var invalid in new[] { "1-800-FLOWERS", "   " })
        {
            var service = setup();
            var input = Input(); input.accountId = accountId.ToString(); input.phone = invalid;
            Reject(() => Run(service, input), "Customer phone must contain digits");
            Assert(!service.Rows.Values.Any(row => row.LogicalName == "re_repairestimate"),
                "Invalid manual phone must fail before estimate creation");
        }

        var validService = setup();
        var validInput = Input(); validInput.accountId = accountId.ToString(); validInput.phone = "+1 (555) 010-1234";
        Run(validService, validInput);
        Assert(Load(validService, validInput).phone == validInput.phone,
            "Formatted numeric phone must persist as an estimate snapshot");
    }

    public static void RunAll()
    {
        TestChoices();
        TestLeadSourceValidation();
        TestRequestorProfile();
        TestCustomerPhoneValidation();
        TestPackageEquipment();
        TestUnlistedEquipmentDetails();
        TestPresets();
        TestPackageMaterialPricing();
        TestContractEquipment();
        var service = Setup(); var input = Input(); input.email = null;
        Reject(() => Run(service, input), "Customer email is required");
        Assert(!service.Rows.ContainsKey(Guid.Parse(input.id)), "Missing customer email must fail before creating the estimate");
        service = Setup(); input = Input(); input.email = "   ";
        Reject(() => Run(service, input), "Customer email is required");
        Assert(!service.Rows.ContainsKey(Guid.Parse(input.id)), "Whitespace customer email must fail before creating the estimate");
        service = Setup(); input = Input(); Run(service, input);
        var result = Load(service, input);
        Assert(result.email == "customer@example.invalid", "Customer email must be persisted");
        Assert(result.equipment.Single().name == "Master equipment name", "Equipment must use server snapshot");
        Assert(result.packages.Single().hours == 2.5m && result.packages.Single().material == 125m,
            "Package values must come from master, not client");
        Assert(result.number == "0000000042" && result.version != null, "Server number and version must return");
        Assert(decimal.Parse(result.fields.Single(f => f.key == "re_usetax").value,
            System.Globalization.CultureInfo.InvariantCulture) == 5m, "Percentage roundtrip");
        Assert(decimal.Parse(result.fields.Single(f => f.key == "re_freight").value,
            System.Globalization.CultureInfo.InvariantCulture) == 0m, "Additional freight preserves submitted zero on standard estimates");
        Assert(service.Rows.Values.Single(e => e.LogicalName == "re_estimateequipment").GetAttributeValue<bool>("re_isprimary"),
            "First equipment must be primary");
        Assert(service.FinalCalculationTouches == 0,
            "Save must not add a recalculation marker; Execute's equipment-count update is the single pricing handoff");
        Assert(service.Rows.Values.Single(e => e.LogicalName == "re_estimatepackage").GetAttributeValue<int>("re_quantity") == 1,
            "Package quantity must equal equipment count");
        var originalVersion = result.version;
        input.version = result.version;
        service.Rows[MasterPackage]["re_mechanichours"] = 50m;
        service.Rows[MasterEquipment]["re_equipmentname"] = "Changed master";
        input.title = "Updated"; Run(service, input);
        result = Load(service, input);
        Assert(result.title == "Updated" && result.version != originalVersion, "Update must advance version");
        Assert(result.packages.Single().hours == 2.5m && result.equipment.Single().name == "Master equipment name",
            "Unchanged selections must preserve saved snapshots");
        Assert(service.LastConcurrency == ConcurrencyBehavior.IfRowVersionMatches, "Conditional header update required");
        var deletes = service.Deletes;
        Reject(() => Run(service, input), "version conflict");
        Assert(service.Deletes == deletes, "Stale update must not delete children");
        input.version = result.version;
        input.laborLines = null;
        service.Add(new Entity("re_estimatelaborline", Guid.NewGuid()) {
            ["re_repairestimate"] = new EntityReference("re_repairestimate", Guid.Parse(input.id))
        });
        Reject(() => Run(service, input), "labor lines");
        Assert(service.Deletes == deletes, "Dependent labor lines must remain intact");

        service = Setup(); input = Input();
        input.equipment[0] = new EquipmentInput {number="UNLISTED",matched=false};
        Run(service, input);
        Assert(!Load(service, input).equipment.Single().matched, "Unlisted number must roundtrip without lookup");
        Reject(() => Run(service, input), "Duplicate record");

        service = Setup(); input = Input();
        service.Rows[Province]["re_frenchrequired"] = true;
        Reject(() => Run(service, input), "French proposal");
        Assert(!service.Rows.ContainsKey(Guid.Parse(input.id)), "French validation before creating header");
        input.fields[0].value = "126110001"; Run(service, input);
        Assert(Load(service, input).fields.Single(f => f.key == "re_proposallanguage").value == "126110001", "French allowed");

        service = Setup(); input = Input(); service.Rows[MasterPackage]["re_currency"] =
            new EntityReference("transactioncurrency", Guid.NewGuid());
        Reject(() => Run(service, input), "currency");
        service = Setup(); input = Input(); input.equipment[0].number = "WRONG";
        Reject(() => Run(service, input), "number does not match");
        service = Setup(); input = Input(); service.Rows[MasterPackage]["re_effectivefrom"] = DateTime.UtcNow.AddDays(2);
        Reject(() => Run(service, input), "effective dates");
        service = Setup(); input = Input(); Run(service, input); input.version = Load(service, input).version;
        service.Rows[Guid.Parse(input.id)]["re_estimatestatus"] = new OptionSetValue(126110002);
        Reject(() => Run(service, input), "Only Draft");
        TestFlexiblePackages();
        TestFlexibleEquipment();
        TestPlannerGroupEquipmentScope();
        TestCustomLines();
        TestRequiredCustomPackages();
        TestLaborOrMaterialOnlyCustomPackages();
        TestAllLaborCombinations();
        TestCatalogParts();
        Console.WriteLine("Draft service cases passed: snapshots, totals, roundtrip, updates, stale version, dependent lines, duplicate create, French, currency, number, dates, status, 125 packages, custom lines, all six labor combinations and rate-query caching.");
    }

    static void TestChoices()
    {
        var service = Setup();
        var input = Input();
        input.fields.Add(new Field { key = "re_papertype", value = "727000042" });
        input.fields.Add(new Field { key = "re_nationalaccount", value = "126110002" });
        Run(service, input);
        var saved = Load(service, input).fields;
        Assert(saved.Single(f => f.key == "re_papertype").value == "727000042" &&
            saved.Single(f => f.key == "re_nationalaccount").value == "126110002",
            "Published non-contiguous choices must roundtrip");
        var readChoices = typeof(DraftPlugin).GetMethod("ReadChoices", BindingFlags.Static | BindingFlags.NonPublic);
        service.ChoiceReads.Clear();
        var choices = (DraftPlugin.Choices)readChoices.Invoke(null, new object[] { service });
        Assert(choices.fields.Count == 12 && choices.fields.All(f => f.options.Count > 0), "All draft choice fields must load");
        Assert(choices.fields.Single(f => f.key == "re_papertype").options.Single(o => o.value == 727000042).fr == "Choix re_papertype",
            "Published labels must come from global choice metadata");
        Assert(service.ChoiceReads.Count == 9 && service.ChoiceReads.Distinct().Count() == 9,
            "Each global choice must be read once per request");
        service.ChoiceValues["re_papertype"] = new[] { 126110000 };
        input = Input();
        input.fields.Add(new Field { key = "re_papertype", value = "126110001" });
        Reject(() => Run(service, input), "Invalid published choice for re_papertype");
        Assert(!service.Rows.ContainsKey(Guid.Parse(input.id)), "Invalid choice must fail before header writes");
        input = Input();
        input.fields[1].value = "126110009";
        Reject(() => Run(service, input), "Invalid published choice for re_timecategory");
        service.ChoiceValues["re_papertype"] = new int[0];
        Reject(() => readChoices.Invoke(null, new object[] { service }), "unavailable");
        Console.WriteLine("Live choice metadata and validation cases passed.");
    }

    static void TestLeadSourceValidation()
    {
        var service = Setup();
        var input = Input();
        input.fields.Single(f => f.key == "re_leadsource").value = "126110001";
        input.fields.Single(f => f.key == "re_leadcontactname").value = "Supervisor";
        input.fields.Single(f => f.key == "re_leadsourceemail").value = "supervisor@example.invalid";
        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.fields.Single(f => f.key == "re_leadsource").value == "126110001" &&
            loaded.fields.Single(f => f.key == "re_leadcontactname").value == "Supervisor" &&
            loaded.fields.Single(f => f.key == "re_leadsourceemail").value == "supervisor@example.invalid",
            "Lead source fields must persist and roundtrip");

        service = Setup();
        input = Input();
        input.fields.Add(new Field { key = "re_leadsourcename", value = "Supervisor" });
        Reject(() => Run(service, input), "Unsupported draft field: re_leadsourcename");
        Assert(!service.Rows.ContainsKey(Guid.Parse(input.id)), "Choice label shadow must not be written");

        foreach (var (key, value, expected) in new[] {
            ("re_leadsource", "", "Lead source is required"),
            ("re_leadcontactname", " ", "Lead source name is required"),
            ("re_leadsourceemail", "not-an-email", "valid email address"),
        })
        {
            service = Setup();
            input = Input();
            input.fields.Single(f => f.key == key).value = value;
            Reject(() => Run(service, input), expected);
            Assert(!service.Rows.ContainsKey(Guid.Parse(input.id)), "Invalid lead source data must fail before estimate creation");
        }
    }

    static void TestRequestorProfile()
    {
        var service = Setup();
        var user = Guid.NewGuid();
        service.Add(new Entity("systemuser", user) {
            ["fullname"] = "Repair Requestor", ["internalemailaddress"] = "requestor@example.invalid"
        });
        var method = typeof(DraftPlugin).GetMethod("ReadRequestor", BindingFlags.Static | BindingFlags.NonPublic);
        var profile = (RequestorProfile)method.Invoke(null, new object[] { service, user });
        Assert(profile.name == "Repair Requestor" && profile.email == "requestor@example.invalid",
            "Requestor profile must use the authenticated Dataverse user's name and email");
    }

    public static void TestPackageEquipment()
    {
        var account = Guid.NewGuid(); var contact = Guid.NewGuid();
        Func<FakeService> setup = () => {
            var target = Setup();
            target.Add(new Entity("account", account) {
                ["re_salesforceaccountid"] = "source-account", ["re_salesorganizations"] = "MKOF",
                ["accountnumber"] = "A1", ["name"] = "Account"
            });
            target.Add(new Entity("contact", contact) {
                ["re_salesforcecontactid"] = "source-contact", ["re_sourceactive"] = true,
                ["parentcustomerid"] = new EntityReference("account", account),
                ["re_salesforcename"] = "Customer", ["emailaddress1"] = "customer@example.invalid"
            });
            return target;
        };
        Func<Draft> create = () => {
            var draft = Input(); draft.accountId = account.ToString(); draft.contactId = contact.ToString();
            return draft;
        };
        var service = setup();
        var input = create();
        for (int n = 2; n <= 5; n++) input.equipment.Add(new EquipmentInput { number = "E" + n, matched = false });
        input.packages[0].equipmentNumbers = new List<string> { "E1", "E2", "E3", "E4" };
        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.packages[0].equipmentNumbers.SequenceEqual(input.packages[0].equipmentNumbers), "Assignments must roundtrip");
        var row = service.Rows.Values.Single(e => e.LogicalName == "re_estimatepackage");
        Assert(row.GetAttributeValue<int>("re_quantity") == 4 &&
            row.GetAttributeValue<decimal>("re_totalhours") == 10m &&
            row.GetAttributeValue<Money>("re_totalmaterial").Value == 500m, "Package snapshot costs must use the subset");
        input.version = loaded.version;
        input.packages[0].equipmentNumbers = null;
        Reject(() => Run(service, input), "Reload with the current app");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.packages[0].allEquipment = true;
        Run(service, input);
        Assert(Load(service, input).packages[0].equipmentNumbers == null &&
            service.Rows.Values.Single(e => e.LogicalName == "re_estimatepackage").GetAttributeValue<int>("re_quantity") == 5,
            "Explicit all-equipment reset must restore default");
        foreach (var numbers in new[] { new List<string>(), new List<string> { "E1", "E1" }, new List<string> { "UNKNOWN" } })
        {
            var invalid = create(); invalid.packages[0].equipmentNumbers = numbers;
            var target = setup();
            Reject(() => Run(target, invalid), "PACKAGE_EQUIPMENT_INVALID");
            Assert(!target.Rows.ContainsKey(Guid.Parse(invalid.id)), "Invalid assignments must fail before creating a header");
        }
        service = setup(); input = create(); input.packages[0].equipmentNumbers = new List<string> { "E1" };
        Run(service, input);
        row = service.Rows.Values.Single(e => e.LogicalName == "re_estimatepackage");
        row["re_quantity"] = 2;
        Reject(() => Load(service, input), "PACKAGE_EQUIPMENT_QUANTITY_MISMATCH");
    }

    static void TestUnlistedEquipmentDetails()
    {
        var service = Setup();
        var input = Input();
        input.equipment.Add(new EquipmentInput {
            number = "00000711", name = "Lobby lift", location = "Ground floor", oem = "Other manufacturer",
            age = 0, customer = "Forged customer", matched = false
        });
        var masters = service.Rows.Values.Count(row => row.LogicalName == "re_equipment");
        Run(service, input);
        var loaded = Load(service, input);
        var equipment = loaded.equipment.Single(row => row.number == "00000711");
        Assert(!equipment.matched && equipment.name == "Lobby lift" && equipment.location == "Ground floor" &&
            equipment.oem == "Other manufacturer" && equipment.age == 0 && equipment.customer == input.customer,
            "Unlisted details must roundtrip with the estimate customer, not a forged customer.");
        Assert(service.Rows.Values.Count(row => row.LogicalName == "re_equipment") == masters,
            "Uploading unlisted equipment must never create master equipment records.");
        input = loaded;
        input.equipment.Single(row => !row.matched).name = "Changed browser value";
        Run(service, input);
        Assert(Load(service, input).equipment.Single(row => !row.matched).name == "Lobby lift",
            "Unrelated saves preserve equipment snapshots.");
        foreach (var age in new[] { -1, 201 })
        {
            input = Input();
            input.equipment.Add(new EquipmentInput { number = "NEW", age = age });
            Reject(() => Run(Setup(), input), "Equipment age");
        }
        input = Input();
        input.equipment.Add(new EquipmentInput { number = "NEW", name = new string('X', 101) });
        Reject(() => Run(Setup(), input), "100");
        Console.WriteLine("Unlisted equipment snapshot cases passed: details, age zero, validation, estimate customer, no master writes and snapshot preservation.");
    }

    public static void TestCatalogParts()
    {
        var catalogType = typeof(DraftPlugin).Assembly.GetType("RepairEstimator.Drafts.PartCatalog");
        var search = catalogType.GetMethod("Search", BindingFlags.Static | BindingFlags.NonPublic);
        var service = Setup();
        var disabled = (CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcapabilities", market = 126110000 } });
        Assert(!disabled.available && disabled.reason.Contains("unavailable"), "Missing catalog schema must disable features explicitly.");
        service.CatalogSchema = true;
        var configId = Guid.NewGuid();
        service.Add(new Entity("transactioncurrency", Currency) { ["isocurrencycode"] = "CAD" });
        service.Add(new Entity("re_partpricingconfiguration", configId) {
            ["re_market"] = new OptionSetValue(126110001), ["re_currency"] = new EntityReference("transactioncurrency", Currency),
            ["re_version"] = "v1", ["re_usdtocadfactor"] = 1.4m, ["re_costonlyfactor"] = 1.23m,
            ["re_defaultmarkuppct"] = 10m, ["re_isenabled"] = false, ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
        });
        Assert(!((CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcapabilities", market = 126110001 } })).available, "Configuration must opt in explicitly.");
        service.Rows[configId]["re_isenabled"] = true;
        service.SnapshotPrecision = 2;
        Assert(!((CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcapabilities", market = 126110001 } })).available,
            "Lossy Money/two-decimal snapshot schema must not activate the catalog.");
        service.SnapshotPrecision = 10;
        var partId = Guid.NewGuid();
        service.Add(new Entity("re_sparepart", partId) {
            ["re_sourcekey"] = "MATERIAL:0001", ["re_partnumber"] = "0001", ["re_name"] = "Catalog motor",
            ["re_descriptionen"] = "Catalog motor", ["re_parttype"] = new OptionSetValue(126110000),
            ["re_usdcost"] = 4.49m, ["re_usdprice"] = 28.84m, ["re_sourcecurrency"] = "USD",
            ["re_pricingunit"] = 1m, ["re_uom"] = "PC", ["re_sourceversion"] = "approved-v1",
            ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1), ["re_refreshedon"] = DateTime.UtcNow
        });
        var found = (CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110001, partType = "kone", search = "00" } });
        Assert(found.available && found.parts.Single().unitCost == 7.73178m &&
            found.parts.Single().unitPrice == 49.66248m, "Catalog query must return exact CAD formulas.");
        var descriptionMatch = (CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110001, partType = "kone", search = "log mo" } });
        Assert(descriptionMatch.parts.Single().number == "0001", "Part search must match inside descriptions, not just their prefix.");
        service.Rows[configId]["re_market"] = new OptionSetValue(126110002);
        Assert(((CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110002, partType = "kone", search = "00" } }))
            .parts.Single().unitCost == 7.73178m, "CKQ uses the same CAD formula as CKE.");
        service.Rows[configId]["re_market"] = new OptionSetValue(126110000);
        Reject(() => search.Invoke(null, new object[] { service,
            new Draft { mode = "partcapabilities", market = 126110000 } }), "currency");
        service.Rows[Currency]["isocurrencycode"] = "USD";
        var usd = (CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110000, partType = "kone", search = "00" } });
        Assert(usd.parts.Single().unitCost == 4.49m && usd.parts.Single().unitPrice == 28.84m,
            "MKO must not convert USD amounts.");
        service.Rows[Currency]["isocurrencycode"] = "CAD";
        service.Rows[configId]["re_market"] = new OptionSetValue(126110001);
        service.Rows[partId]["re_pricingunit"] = 10m;
        var nonUnit = (CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110001, partType = "kone", search = "00" } });
        Assert(nonUnit.parts.Single().details.issues.Contains("unsupported-pricing-unit") &&
            nonUnit.parts.Single().unitCost == null, "Unsupported pricing units remain visible with manual completion required.");
        service.Rows[partId]["re_pricingunit"] = 1m;
        service.Rows[Branch]["re_market"] = new OptionSetValue(126110001);
        service.Rows[MasterPackage]["re_iscustompackage"] = true;
        service.Add(new Entity("re_laborrate", Guid.NewGuid()) {
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_laborrole"] = new OptionSetValue(126110000),
            ["re_timecategory"] = new OptionSetValue(126110000), ["re_hourlycost"] = 100m,
            ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
        });
        var input = Input(); input.market = 126110001;
        var accountId = Guid.NewGuid();
        service.Add(new Entity("account", accountId) { ["re_salesforceaccountid"] = "synthetic-account",
            ["re_salesorganizations"] = "CKE", ["name"] = "Synthetic account", ["statecode"] = new OptionSetValue(0) });
        input.accountId = accountId.ToString();
        input.laborLines = new List<LaborInput> { new LaborInput { hours = 1, role = 126110000, time = 126110000 } };
        input.materialLines = new List<MaterialInput> { new MaterialInput {
            description = "Forged", part = "FAKE", unitCost = 1, unitPrice = 1, quantity = 3,
            partType = "kone", catalogPartId = partId.ToString(), markupPercent = 10
        } };
        Run(service, input);
        var loaded = Load(service, input);
        var material = loaded.materialLines.Single();
        Assert(material.unitCost == 7.73178m && material.unitPrice == 49.66248m &&
            material.part == "0001" && material.description == "Catalog motor" && material.markupPercent == 10m,
            "Server must ignore spoofed catalog costs/prices/description and preserve exact snapshots.");
        var stored = service.Rows[Guid.Parse(material.id)];
        Assert(stored.GetAttributeValue<Money>("re_extendedcost").Value == 23.20m, "Round only extended/display amounts.");
        loaded.materialLines[0].sellingPrice = 60.12345678905m;
        Run(service, loaded);
        loaded = Load(service, loaded);
        Assert(loaded.materialLines[0].sellingPrice == 60.1234567891m &&
            loaded.materialLines[0].unitPrice == 49.66248m && loaded.materialLines[0].unitCost == 7.73178m,
            "Selling override roundtrips without changing trusted VK13/cost.");
        foreach (var invalid in new[] { -1m, 1000000000.00000000001m, .00000000001m })
        {
            loaded.materialLines[0].sellingPrice = invalid;
            Reject(() => Run(service, loaded), "Selling price");
            loaded = Load(service, loaded);
        }
        loaded.materialLines[0].sellingPrice = 0m;
        Run(service, loaded);
        loaded = Load(service, loaded);
        Assert(loaded.materialLines[0].sellingPrice == null,
            "Zero selling-price input clears the optional override and restores catalog pricing.");
        loaded.materialLines[0].sellingPrice = loaded.materialLines[0].unitPrice;
        Run(service, loaded);
        loaded = Load(service, loaded);
        Assert(loaded.materialLines[0].sellingPrice == loaded.materialLines[0].unitPrice,
            "Entering VK13 explicitly resets effective selling price.");
        loaded.materialLines[0].unitCostOverride = 8.12345678905m;
        Run(service, loaded);
        loaded = Load(service, loaded);
        Assert(loaded.materialLines[0].unitCost == 8.1234567891m &&
            loaded.materialLines[0].unitPrice == 49.66248m,
            "Entered catalog cost rounds to ten decimals without altering VK13.");
        loaded.materialLines[0].unitCostOverride = 7.73178m;
        Run(service, loaded);
        loaded = Load(service, loaded);
        input = loaded; input.materialLines[0].quantity = 1.5m;
        Reject(() => Run(service, input), "whole number");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.materialLines[0].quantity = 3;
        input.materialLines[0].part = "";
        Reject(() => Run(service, input), "part number");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.materialLines[0].part = "0001";
        Run(service, input);
        loaded = Load(service, input);
        input = loaded; input.mode = "save";
        service.Rows[partId]["re_usdcost"] = 100m;
        service.Rows[partId]["re_usdprice"] = 200m;
        service.Rows[configId]["re_isenabled"] = false;
        Run(service, input);
        loaded = Load(service, input);
        Assert(loaded.materialLines.Single().unitCost == 7.73178m,
            "Saved snapshots survive source changes and unrelated saves even when catalog disabled.");
        input = loaded; input.materialLines[0].markupPercent = 20;
        Reject(() => Run(service, input), "markup");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        service.Rows[configId]["re_isenabled"] = true;
        input.materialLines[0].partType = "non-kone";
        Reject(() => Run(service, input), "Markup");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.materialLines[0].partType = "kone";
        input.materialLines[0].markupPercent = 101;
        Reject(() => Run(service, input), "markup");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.materialLines[0].markupPercent = 10;
        input.materialLines[0].refreshPart = true;
        Run(service, input);
        loaded = Load(service, input);
        Assert(loaded.materialLines.Single().unitCost == 172.2m && loaded.materialLines.Single().unitPrice == 344.4m,
            "Explicit reselection refreshes trusted cost and selling snapshots.");
        input = loaded; input.materialLines[0].partType = null; input.materialLines[0].catalogPartId = null;
        Reject(() => Run(service, input), "Reload the current app");
        input = Load(service, loaded);
        input.fields.Single(field => field.key == "re_konesparessalespricevk13").value = "100";
        Reject(() => Run(service, input), "aggregate VK13");
        service.Rows[partId]["re_effectiveto"] = DateTime.UtcNow.AddDays(-1);
        var stale = (CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110001, partType = "kone", search = "00" } });
        Assert(stale.parts.Single().details.issues.Contains("expired"), "Expired parts remain searchable with their reason.");
        var replacement = new Entity("re_sparepart", Guid.NewGuid());
        foreach (var attribute in service.Rows[partId].Attributes) replacement[attribute.Key] = attribute.Value;
        replacement["re_effectiveto"] = null;
        service.Add(replacement);
        input = Load(service, loaded);
        input.fields.Single(field => field.key == "re_konesparessalespricevk13").value = "";
        input.materialLines[0].refreshPart = true;
        Run(service, input);
        input = Load(service, input);
        Assert(input.materialLines.Single().catalogDetails.issues.Contains("expired"),
            "A native catalog GUID remains selectable despite expired or overlapping source-key records.");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.materialLines[0].partType = "non-kone";
        input.materialLines[0].catalogPartId = null;
        input.materialLines[0].refreshPart = false;
        input.materialLines[0].markupPercent = null;
        input.materialLines[0].unitCost = 25m;
        input.materialLines[0].sellingPrice = 50m;
        Run(service, input);
        input = Load(service, input);
        input.materialLines[0].part = "MANUAL-1";
        Run(service, input);
        input = Load(service, input);
        service.Rows[configId]["re_isenabled"] = false;
        input.materialLines[0].unitCost = 30.12345678905m;
        Run(service, input);
        Assert(Load(service, input).materialLines.Single().unitCost == 30.1234567891m,
            "Manual Non-KONE rounds entered cost without activating the catalog.");
        input = Load(service, input);
        input.materialLines[0].sellingPrice = 0m;
        Run(service, input);
        Assert(Load(service, input).materialLines.Single().sellingPrice == null,
            "Zero manual Non-KONE selling price is stored as no override.");
        input = Load(service, input);
        foreach (var invalid in new decimal?[] { .00000000001m })
        {
            input.materialLines[0].sellingPrice = invalid;
            Reject(() => Run(service, input), "price");
            input = Load(service, input);
        }
        input.materialLines[0].sellingPrice = 50m;
        Run(service, input);
        Assert(Load(service, input).materialLines.Single().sellingPrice == 50m,
            "Manual Non-KONE selling prices must roundtrip.");
        Console.WriteLine("Catalog cases passed: missing schema/disabled gate, CAD precision, spoof rejection, snapshots, refresh, classification, markup and legacy VK13 protection.");
    }

    public static void TestCatalogTransparency()
    {
        var type = typeof(DraftPlugin).Assembly.GetType("RepairEstimator.Drafts.PartCatalog");
        var search = type.GetMethod("Search", BindingFlags.Static | BindingFlags.NonPublic);
        var apply = type.GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic);
        var service = Setup();
        service.CatalogSchema = true;
        service.Add(new Entity("transactioncurrency", Currency) { ["isocurrencycode"] = "USD" });
        service.Add(new Entity("re_partpricingconfiguration", Guid.NewGuid()) {
            ["re_market"] = new OptionSetValue(126110000), ["re_currency"] = new EntityReference("transactioncurrency", Currency),
            ["re_version"] = "v1", ["re_usdtocadfactor"] = 1.4m, ["re_costonlyfactor"] = 1.23m,
            ["re_defaultmarkuppct"] = 25m, ["re_isenabled"] = true, ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
        });
        service.CatalogDetailsCapacity = 19999;
        Assert(!((CatalogResult)search.Invoke(null, new object[] { service,
            new Draft { mode = "partcapabilities", market = 126110000 } })).available,
            "The diagnostics snapshot prerequisite must be deployed before enabling catalog version 2.");
        service.CatalogDetailsCapacity = 20000;
        for (var index = 0; index < 43; index++)
        {
            var part = new Entity("re_sparepart", Guid.NewGuid()) {
                ["re_partnumber"] = "VISIBLE-" + index.ToString("D3"),
                ["re_parttype"] = new OptionSetValue(index % 2 == 0 ? 126110000 : 126110001),
                ["re_usdcost"] = index == 0 ? 0m : 4m, ["re_usdprice"] = 0m, ["re_pricingunit"] = 1m,
                ["re_sourcecurrency"] = "USD", ["re_sourcekey"] = "source-" + index,
                ["re_effectivefrom"] = DateTime.UtcNow.AddDays(index % 3 == 0 ? 1 : -2),
                ["re_effectiveto"] = DateTime.UtcNow.AddDays(-1)
            };
            service.Add(part);
            part["statecode"] = new OptionSetValue(1);
        }
        foreach (var selection in new[] { "kone", "non-kone" })
        {
            var ids = new HashSet<string>();
            var request = new Draft { mode = "partcatalog", market = 126110000, partType = selection, search = "" };
            CatalogResult result;
            do
            {
                result = (CatalogResult)search.Invoke(null, new object[] { service, request });
                Assert(result.catalogVersion == 2 && result.defaultMarkupPercent == 10m, "Version 2 has fixed 10% markup.");
                foreach (var part in result.parts)
                {
                    Assert(ids.Add(part.id), "Paging must not duplicate records.");
                    Assert(part.details.issues.Contains("inactive") && part.details.issues.Contains("expired") &&
                        part.details.requiresSellingPrice, "Inactive/expired/zero-price rows must be visible with reasons.");
                }
                request.partPage = result.nextPage ?? 0;
                request.catalogCursor = result.nextCursor;
            } while (result.more);
            Assert(ids.Count == 43, "Every record of both master classifications must be reachable under either selected type.");
        }
        Reject(() => search.Invoke(null, new object[] { service,
            new Draft { mode = "partcatalog", market = 126110000, partType = "kone", partPage = 2 } }), "continuation");
        var selected = service.Rows.Values.First(row => row.LogicalName == "re_sparepart");
        var originalState = selected.GetAttributeValue<OptionSetValue>("statecode").Value;
        var currency = new EntityReference("transactioncurrency", Currency);
        var input = new Draft { market = 126110000 };
        var line = new MaterialInput { partType = "kone", catalogPartId = selected.Id.ToString(),
            part = "FORGED", description = "Completed description", uom = "PC", unitCost = 8.123456789m, markupPercent = 10m,
            catalogDetails = new CatalogDetails { requiresCost = false, sourcePrice = 999m } };
        Entity prior = null;
        Func<Entity> save = () => {
            var row = new Entity("re_estimatematerialline", Guid.NewGuid());
            apply.Invoke(null, new object[] { service, line, prior, row, input, currency, null });
            row["transactioncurrencyid"] = currency;
            return row;
        };
        Assert(save().GetAttributeValue<decimal?>("re_sellingprice") == null,
            "Catalog material selling-price override is optional.");
        line.sellingPrice = 12.3456789012m;
        line.uom = "";
        Reject(() => save(), "unit of measure");
        line.uom = new string('x', 21);
        Reject(() => save(), "unit of measure");
        line.uom = "PC";
        line.unitCost = .12345678901m;
        Reject(() => save(), "unit cost");
        line.unitCost = 8.123456789m;
        line.markupPercent = 20m;
        Reject(() => save(), "exactly 10");
        line.markupPercent = 10m;
        prior = save();
        var json = prior.GetAttributeValue<string>("re_catalogdetailsjson");
        var details = (CatalogDetails)type.GetMethod("ReadDetails", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { prior });
        Assert(details.sourceCost == 0m && details.sourcePrice == 0m && details.description == null &&
            details.issues.Contains("missing-description") && details.requiresCost,
            "Saved diagnostics must come from the server source, not forged client details.");
        Assert(prior.GetAttributeValue<decimal>("re_unitcostprecise") == 8.123456789m &&
            prior.GetAttributeValue<decimal>("re_unitpriceprecise") == 0m &&
            prior.GetAttributeValue<decimal>("re_sellingprice") == 12.3456789012m &&
            prior.GetAttributeValue<string>("re_partnumber") == details.number &&
            prior.GetAttributeValue<string>("re_entereddescription") == "Completed description",
            "Manual completion must retain source VK13 zero, native identity and effective entered values separately.");
        selected["re_usdcost"] = selected["re_usdprice"] = 99m;
        line.partType = "non-kone";
        line.markupPercent = null;
        prior = save();
        Assert(prior.GetAttributeValue<OptionSetValue>("re_parttype").Value == 126110001 &&
            prior.GetAttributeValue<decimal?>("re_markuppct") == null &&
            prior.GetAttributeValue<string>("re_catalogdetailsjson") == json,
            "Switching selected classification must preserve the catalog identity, completions and frozen warnings.");
        Assert(selected.GetAttributeValue<OptionSetValue>("statecode").Value == originalState &&
            selected.GetAttributeValue<string>("re_descriptionen") == null,
            "Estimate completion must never activate or enrich the Spare Parts master.");
        line.refreshPart = true;
        line.unitCost = 1m;
        prior = save();
        Assert(prior.GetAttributeValue<decimal>("re_unitcostprecise") == 99m,
            "A refresh must trust a usable current source cost rather than client input.");
        line.refreshPart = false;
        var refreshedJson = prior.GetAttributeValue<string>("re_catalogdetailsjson");
        foreach (var invalid in new[] { 0m, -1m, .12345678901m, 1000000001m })
        {
            line.unitCostOverride = invalid;
            Reject(() => save(), "positive unit cost");
        }
        line.unitCostOverride = 15.123456789m;
        prior = save();
        Assert(prior.GetAttributeValue<decimal>("re_unitcostprecise") == 15.123456789m &&
            prior.GetAttributeValue<decimal>("re_unitpriceprecise") == 99m &&
            prior.GetAttributeValue<decimal>("re_sellingprice") == 12.3456789012m &&
            prior.GetAttributeValue<string>("re_catalogdetailsjson") == refreshedJson &&
            selected.GetAttributeValue<decimal>("re_usdcost") == 99m,
            "Cost override must not rewrite source cost, VK13, selling override or master.");
        line.unitCostOverride = null;
        prior = save();
        Assert(prior.GetAttributeValue<decimal>("re_unitcostprecise") == 15.123456789m,
            "An ordinary save without an override must preserve the effective cost.");
        line.unitCostOverride = 99m;
        prior = save();
        Assert(prior.GetAttributeValue<decimal>("re_unitcostprecise") == 99m,
            "Entering the catalog amount again resets the effective cost.");
        Console.WriteLine("Transparent catalog cases passed: both classifications, full paging, diagnostics, manual completion, fixed markup and frozen provenance.");
    }

    static void TestFlexibleEquipment()
    {
        var service = Setup(); var input = Input();
        for (int n = 1; n < 125; n++)
            input.equipment.Add(new EquipmentInput { number = "UNLISTED-" + n, matched = false });
        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.equipment.Count == 125, "Paging must not truncate equipment above fourteen");
        Assert(service.Rows.Values.Single(r => r.LogicalName == "re_estimatepackage")
            .GetAttributeValue<int>("re_quantity") == 125, "Package quantity must include all equipment");
        input.version = loaded.version;
        Run(service, input);
        Assert(Load(service, input).equipment.Count == 125, "Large equipment selection must resave intact");
        input.version = Load(service, input).version;
        input.equipment = new List<EquipmentInput>();
        Reject(() => Run(service, input), "Select at least one equipment");
        input.equipment = Enumerable.Range(0, 1000)
            .Select(n => new EquipmentInput { number = "UNIT-" + n, matched = false }).ToList();
        Reject(() => Run(service, input), "technical processing budget");
    }

    public static void TestPlannerGroupEquipmentScope()
    {
        var service = Setup();
        var input = Input();
        var parentBranch = Guid.NewGuid();
        var siblingBranch = Guid.NewGuid();
        var selectedGroup = Guid.NewGuid();
        var siblingGroup = Guid.NewGuid();
        service.Rows[Branch]["re_branchnumber"] = "SUB-1";
        service.Add(new Entity("re_branch", parentBranch) {
            ["re_branchnumber"] = "MAIN", ["re_country"] = new EntityReference("re_country", Country),
            ["re_currency"] = new EntityReference("transactioncurrency", Currency),
            ["re_market"] = new OptionSetValue(126110000)
        });
        service.Rows[MasterEquipment]["re_branch"] = new EntityReference("re_branch", parentBranch);
        service.Add(new Entity("re_plannergroup", selectedGroup) {
            ["re_subbranchcode"] = "SUB-1", ["re_ismainbranch"] = false,
            ["re_mainbranch"] = new EntityReference("re_branch", parentBranch)
        });
        service.Add(new Entity("re_plannergroup", siblingGroup) {
            ["re_subbranchcode"] = "SUB-2", ["re_ismainbranch"] = false,
            ["re_mainbranch"] = new EntityReference("re_branch", parentBranch)
        });
        var siblingEquipment = Guid.NewGuid();
        service.Add(new Entity("re_equipment", siblingEquipment) {
            ["re_branch"] = new EntityReference("re_branch", siblingBranch),
            ["re_plannergroup"] = new EntityReference("re_plannergroup", siblingGroup),
            ["re_equipment"] = "E-SIBLING", ["re_equipmentname"] = "Sibling equipment"
        });
        var selectedEquipment = Guid.NewGuid();
        service.Add(new Entity("re_equipment", selectedEquipment) {
            ["re_branch"] = new EntityReference("re_branch", Branch),
            ["re_equipment"] = "E-SELECTED", ["re_equipmentname"] = "Selected subbranch equipment"
        });
        input.equipment.Add(new EquipmentInput {
            id = selectedEquipment.ToString(), number = "E-SELECTED", matched = true
        });
        input.equipment.Add(new EquipmentInput {
            id = siblingEquipment.ToString(), number = "E-SIBLING", matched = true
        });
        Run(service, input);
        var savedMasterIds = new HashSet<Guid?>(service.Rows.Values
            .Where(row => row.LogicalName == "re_estimateequipment")
            .Select(row => row.GetAttributeValue<EntityReference>("re_equipment")?.Id));
        Assert(savedMasterIds.SetEquals(new Guid?[] { MasterEquipment, selectedEquipment, siblingEquipment }),
            "Selected-branch, parent-branch and sibling Planner Group equipment must all be accepted");

        service = Setup();
        input = Input();
        service.Rows[Branch]["re_branchnumber"] = "SUB-1";
        parentBranch = Guid.NewGuid();
        var unrelatedParent = Guid.NewGuid();
        service.Add(new Entity("re_plannergroup", Guid.NewGuid()) {
            ["re_subbranchcode"] = "SUB-1", ["re_ismainbranch"] = false,
            ["re_mainbranch"] = new EntityReference("re_branch", parentBranch)
        });
        var unrelatedGroup = Guid.NewGuid();
        service.Add(new Entity("re_plannergroup", unrelatedGroup) {
            ["re_subbranchcode"] = "OTHER", ["re_ismainbranch"] = false,
            ["re_mainbranch"] = new EntityReference("re_branch", unrelatedParent)
        });
        var unrelatedEquipment = Guid.NewGuid();
        service.Add(new Entity("re_equipment", unrelatedEquipment) {
            ["re_branch"] = new EntityReference("re_branch", unrelatedParent),
            ["re_plannergroup"] = new EntityReference("re_plannergroup", unrelatedGroup),
            ["re_equipment"] = "E-OUTSIDE"
        });
        input.equipment[0] = new EquipmentInput {
            id = unrelatedEquipment.ToString(), number = "E-OUTSIDE", matched = true
        };
        Reject(() => Run(service, input), "outside the selected branch or its Planner Group");

        service = Setup();
        input = Input();
        service.Rows[Branch]["re_branchnumber"] = "SUB-1";
        service.Add(new Entity("re_plannergroup", Guid.NewGuid()) {
            ["re_subbranchcode"] = "SUB-1", ["re_ismainbranch"] = false,
            ["re_mainbranch"] = new EntityReference("re_branch", Guid.NewGuid())
        });
        service.Add(new Entity("re_plannergroup", Guid.NewGuid()) {
            ["re_subbranchcode"] = "SUB-1", ["re_ismainbranch"] = false,
            ["re_mainbranch"] = new EntityReference("re_branch", Guid.NewGuid())
        });
        Reject(() => Run(service, input), "Planner Group mapping is ambiguous");
    }

    static void TestFlexiblePackages()
    {
        var service = Setup(); var input = Input();
        for (int n = 1; n < 125; n++)
        {
            var master = new Entity("re_repairpackage", Guid.NewGuid());
            foreach (var a in service.Rows[MasterPackage].Attributes) master[a.Key] = a.Value;
            master["re_packagenumber"] = "P" + n;
            master["re_istimematerial"] = n == 1;
            service.Add(master);
            input.packages.Add(new PackageInput { id = master.Id.ToString() });
        }
        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.packages.Count == 125, "Paging must not truncate packages");
        Assert(loaded.packages[1].isTimeMaterial, "T&M flag must roundtrip");
        Assert(service.Rows.Values.Where(r => r.LogicalName == "re_estimatepackage")
            .All(r => r.GetAttributeValue<OptionSetValue>("re_packagerole").Value <= 126110002), "Do not invent role choice values");
        var equipmentId = service.Rows.Values.Single(r => r.LogicalName == "re_estimateequipment").Id;
        input.version = loaded.version;
        Run(service, input);
        Assert(service.Rows.ContainsKey(equipmentId), "Equipment identity must remain stable");
        Assert(Load(service, input).packages.Count == 125, "Large package set must resave intact");
        input.version = Load(service, input).version;
        input.packages.Add(input.packages[0]);
        Reject(() => Run(service, input), "unique");
        input.packages = Enumerable.Range(0, 1000).Select(n => new PackageInput { id = Guid.NewGuid().ToString() }).ToList();
        Reject(() => Run(service, input), "technical processing budget");
    }

    static void TestPackageMaterialPricing()
    {
        var service = Setup(); var input = Input();
        service.PackagePricingSchema = true;
        service.Rows[MasterPackage]["re_iscustompackage"] = true;
        service.Rows[MasterPackage]["re_materialbeforemarkup"] = new Money(617.45m);
        service.Rows[MasterPackage]["re_materialmisctaxcost"] = new Money(849.77m);
        service.Add(new Entity("re_laborrate", Guid.NewGuid()) {
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_laborrole"] = new OptionSetValue(126110000),
            ["re_timecategory"] = new OptionSetValue(126110000), ["re_hourlycost"] = 100m,
            ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
        });
        input.laborLines = new List<LaborInput> { new LaborInput {
            packageId = MasterPackage.ToString(), role = 126110000, time = 126110000, hours = 1
        }};
        input.materialLines = new List<MaterialInput> {
            new MaterialInput { packageId = MasterPackage.ToString(), description = "Motor", part = "KM1", quantity = 50,
                pricingSource = "package", partType = "kone", unitCost = 0 },
            new MaterialInput { packageId = MasterPackage.ToString(), description = "Bracket", part = "MANUAL", quantity = 2,
                pricingSource = "manual", partType = "non-kone", unitCost = 10, sellingPrice = 20 }
        };
        service.PackagePricingSchema = false;
        Reject(() => Run(service, input), "Package material pricing is not deployed");
        service.PackagePricingSchema = true;
        input.materialLines[0].unitCost = 1;
        Reject(() => Run(service, input), "must not contain");
        input.id = Guid.NewGuid().ToString();
        input.materialLines[0].unitCost = 0;
        service.Rows[MasterPackage].Attributes.Remove("re_materialbeforemarkup");
        Reject(() => Run(service, input), "are required for KONE pricing");
        input.id = Guid.NewGuid().ToString();
        service.Rows[MasterPackage]["re_materialbeforemarkup"] = new Money(-1m);
        Reject(() => Run(service, input), "Before Markup is missing or invalid");
        input.id = Guid.NewGuid().ToString();
        service.Rows[MasterPackage]["re_materialbeforemarkup"] = new Money(617.45m);
        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.packages.Single().materialBeforeMarkup == 617.45m && loaded.packages.Single().material == 849.77m,
            "KONE package values must come from the server master, never client amounts");
        Assert(loaded.materialLines.Single(m => m.part == "KM1").pricingSource == "package" &&
            loaded.materialLines.Single(m => m.part == "KM1").unitCost == 0,
            "KONE part numbers must roundtrip as descriptive zero-cost references");
        Assert(loaded.materialLines.Single(m => m.part == "MANUAL").partType == "non-kone",
            "Manual non-KONE classification must persist without the separate catalog schema");
        var package = service.Rows.Values.Single(r => r.LogicalName == "re_estimatepackage");
        Assert(package.GetAttributeValue<bool>("re_packagepricedkone") &&
            package.GetAttributeValue<Money>("re_totalmaterial").Value == 617.45m,
            "Before-markup cost replaces the existing package material contribution");
        input.version = loaded.version;
        input.materialLines = loaded.materialLines; input.laborLines = loaded.laborLines;
        service.Rows[MasterPackage]["re_materialbeforemarkup"] = new Money(999m);
        service.Rows[MasterPackage]["re_materialmisctaxcost"] = new Money(1999m);
        input.equipment.Add(new EquipmentInput { number = "SECOND", matched = false });
        input.materialLines.Add(new MaterialInput { packageId = MasterPackage.ToString(), description = "Second reference",
            quantity = 99, part = "KM2", partType = "kone", pricingSource = "package" });
        Run(service, input);
        loaded = Load(service, input);
        Assert(loaded.packages.Single().materialBeforeMarkup == 617.45m && loaded.packages.Single().material == 849.77m,
            "Saved KONE cost/final pair must survive master changes and descriptive quantity edits");
        package = service.Rows.Values.Single(r => r.LogicalName == "re_estimatepackage");
        Assert(package.GetAttributeValue<Money>("re_totalmaterial").Value == 1234.90m,
            "Package cost scales by equipment only, not KONE reference count");
        input.version = loaded.version;
        input.materialLines = loaded.materialLines;
        var manualLine = input.materialLines.Single(m => m.part == "MANUAL");
        manualLine.unitCost = 10.12345678905m;
        manualLine.sellingPrice = 20.12345678905m;
        Run(service, input);
        loaded = Load(service, input);
        manualLine = loaded.materialLines.Single(m => m.part == "MANUAL");
        Assert(manualLine.unitCost == 10.1234567891m && manualLine.sellingPrice == 20.1234567891m,
            "Precise manual Non-KONE values must roundtrip.");
        input.version = loaded.version;
        input.materialLines = loaded.materialLines;
        manualLine = input.materialLines.Single(m => m.part == "MANUAL");
        manualLine.pricingSource = "package";
        manualLine.partType = "kone";
        manualLine.unitCost = 0;
        manualLine.sellingPrice = 0m;
        Run(service, input);
        var converted = service.Rows[Guid.Parse(manualLine.id)];
        Assert(converted.GetAttributeValue<decimal?>("re_unitcostprecise") == null &&
            converted.GetAttributeValue<decimal?>("re_sellingprice") == null,
            "Changing to a package reference must clear manual pricing snapshots.");
        loaded = Load(service, input);
        input.materialLines = loaded.materialLines;
        input.version = loaded.version;
        var savedSource = input.materialLines[0].pricingSource;
        input.materialLines[0].pricingSource = null;
        Reject(() => Run(service, input), "Reload the current app");
        input.materialLines[0].pricingSource = savedSource;
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.fields.Add(new Field { key = "re_konesparessalespricevk13", value = "100" });
        Reject(() => Run(service, input), "Do not mix");
        Console.WriteLine("Package KONE pricing cases passed: schema gate, trusted cost/final snapshots, mixed manual materials, no double count, equipment scaling and snapshot preservation.");
    }

    static void TestCustomLines()
    {
        var service = Setup(); var input = Input();
        service.Rows[MasterPackage]["re_iscustompackage"] = true;
        var rate = new Entity("re_laborrate", Guid.NewGuid()) {
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_laborrole"] = new OptionSetValue(126110001),
            ["re_timecategory"] = new OptionSetValue(126110001), ["re_hourlycost"] = 200m,
            ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
        };
        service.Add(rate);
        input.laborLines = new List<LaborInput> { new LaborInput {
            id = Guid.NewGuid().ToString(), role = 126110001, time = 126110001, hours = 2m, rate = 1m
        }};
        input.materialLines = new List<MaterialInput> { new MaterialInput {
            id = Guid.NewGuid().ToString(), description = "Motor", vendor = "KONE", part = "KM1", quantity = 2m, unitCost = 25m
        }};
        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.laborLines.Single().rate == 200m, "Never trust browser rate");
        Assert(loaded.materialLines.Single().unitCost == 25m, "Custom material roundtrip");
        Assert(service.Rows[Guid.Parse(input.id)].GetAttributeValue<OptionSetValue>("re_estimatepath").Value == 126110001,
            "Server must derive custom path");
        input.version = loaded.version;
        input.laborLines = loaded.laborLines; input.materialLines = loaded.materialLines;
        var lineId = input.laborLines[0].id;
        input.laborLines[0].hours = 15.125m;
        Run(service, input);
        loaded = Load(service, input);
        Assert(loaded.laborLines.Single().hours == 15.13m &&
            service.Rows[Guid.Parse(lineId)].GetAttributeValue<Money>("re_totalcost").Value == 3026m,
            "Labor hours round to two decimals before cost calculation and storage.");
        input = loaded;
        foreach (var invalid in new[] { .001m, 100000.001m })
        {
            input.laborLines[0].hours = invalid;
            Reject(() => Run(service, input), "Invalid labor");
            input = Load(service, input);
        }
        rate["re_hourlycost"] = 999m;
        input.laborLines[0].hours = 3m;
        Run(service, input);
        loaded = Load(service, input);
        Assert(loaded.laborLines.Single().rate == 200m && loaded.laborLines.Single().id == lineId,
            "Unchanged role/time must preserve rate and stable line identity");
        Assert(service.Rows[Guid.Parse(lineId)].GetAttributeValue<Money>("re_totalcost").Value == 600m, "Server labor cost");
        input.version = loaded.version;
        input.laborLines[0].hours = -1;
        Reject(() => Run(service, input), "Invalid labor");
        input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
        input.laborLines[0].hours = 2;
        input.materialLines[0].quantity = -1;
        Reject(() => Run(service, input), "whole number");
    }

    static void TestAllLaborCombinations()
    {
        var service = Setup(); var input = Input();
        service.Rows[MasterPackage]["re_iscustompackage"] = true;
        input.laborLines = new List<LaborInput>();
        input.materialLines = new List<MaterialInput> {
            new MaterialInput { description = "Material", part = "MANUAL-1", quantity = 1, unitCost = 1 }
        };
        for (int role = 0; role < 3; role++)
        for (int time = 0; time < 2; time++)
        {
            service.Add(new Entity("re_laborrate", Guid.NewGuid()) {
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_laborrole"] = new OptionSetValue(126110000 + role),
                ["re_timecategory"] = new OptionSetValue(126110000 + time),
                ["re_hourlycost"] = 100m + role * 50m + time * 75m, ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
            });
            for (int duplicate = 0; duplicate < 2; duplicate++)
                input.laborLines.Add(new LaborInput { id = Guid.NewGuid().ToString(),
                    role = 126110000 + role, time = 126110000 + time, hours = 2m, rate = 1m });
        }

        Run(service, input);
        var loaded = Load(service, input);
        Assert(loaded.laborLines.Count == 12 && loaded.laborLines.All(l =>
            l.rate == 100m + (l.role - 126110000) * 50m + (l.time - 126110000) * 75m),
            "All six role/time combinations must resolve the correct trusted rate");
        Assert(service.RateQueries == 6, "Rate lookups must be cached within the save");
    }

    static void TestRequiredCustomPackages()
        {
            var service = Setup(); var input = Input();
            service.Rows[MasterPackage]["re_iscustompackage"] = true;
            Reject(() => Run(service, input), "Please enter either Labor or Material. At least one is required.");
            service.Add(new Entity("re_laborrate", Guid.NewGuid()) {
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_laborrole"] = new OptionSetValue(126110000),
                ["re_timecategory"] = new OptionSetValue(126110000), ["re_hourlycost"] = 100m,
                ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
            });
            input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
            input.laborLines = new List<LaborInput> { new LaborInput { role = 126110000, time = 126110000, hours = 0 } };
            input.materialLines = new List<MaterialInput> { new MaterialInput { description = "Material", part = "MANUAL-1", quantity = 1, unitCost = 10 } };
            Reject(() => Run(service, input), "Invalid labor");
            input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
            input.laborLines[0].hours = 2;
            input.materialLines[0].unitCost = 0;
            Reject(() => Run(service, input), "Invalid material");
            input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
            input.materialLines[0].unitCost = 10;
            Run(service, input);
            var loaded = Load(service, input);
            Assert(loaded.laborLines[0].packageId == MasterPackage.ToString()
                && loaded.materialLines[0].packageId == MasterPackage.ToString(), "Single custom package must be assigned");
            var packageRow = service.Rows.Values.Single(r => r.LogicalName == "re_estimatepackage");
            Assert(service.Rows.Values.Where(r => r.LogicalName == "re_estimatelaborline" || r.LogicalName == "re_estimatematerialline")
                .All(r => r.GetAttributeValue<EntityReference>("re_estimatepackage")?.Id == packageRow.Id), "Store trusted package lookup");
            service.Rows[Guid.Parse(loaded.laborLines[0].id)].Attributes.Remove("re_estimatepackage");
            service.Rows[Guid.Parse(loaded.materialLines[0].id)].Attributes.Remove("re_estimatepackage");
            loaded = Load(service, input);
            Assert(loaded.laborLines[0].packageId == MasterPackage.ToString()
                && loaded.materialLines[0].packageId == MasterPackage.ToString(), "Legacy single-package lines must be assigned on load");
            var second = new Entity("re_repairpackage", Guid.NewGuid());
            foreach (var a in service.Rows[MasterPackage].Attributes) second[a.Key] = a.Value;
            second["re_packagenumber"] = "CSTM2"; service.Add(second);
            input.version = loaded.version;
            input.packages.Add(new PackageInput { id = second.Id.ToString() });
            input.laborLines = loaded.laborLines; input.materialLines = loaded.materialLines;
            input.laborLines[0].packageId = null;
            Reject(() => Run(service, input), "Assign each custom line");
            input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
            input.laborLines[0].packageId = MasterPackage.ToString();
            Reject(() => Run(service, input), "Please enter either Labor or Material. At least one is required.");
            input.version = service.Rows[Guid.Parse(input.id)].RowVersion;
            input.laborLines.Add(new LaborInput { packageId = second.Id.ToString(), role = 126110000, time = 126110000, hours = 3 });
            input.materialLines.Add(new MaterialInput { packageId = second.Id.ToString(), description = "Second", part = "MANUAL-2", quantity = 2, unitCost = 20 });
            Run(service, input);
            loaded = Load(service, input);
            Assert(loaded.laborLines.Select(l => l.packageId).Distinct().Count() == 2
                && loaded.materialLines.Select(l => l.packageId).Distinct().Count() == 2, "Custom packages must retain separate costs");
            input.version = loaded.version;
            input.packages.RemoveAt(0);
            input.laborLines = loaded.laborLines; input.materialLines = loaded.materialLines;
            foreach (var line in input.laborLines) line.packageId = second.Id.ToString();
            foreach (var line in input.materialLines) line.packageId = second.Id.ToString();
            Run(service, input);
            Assert(Load(service, input).laborLines.All(l => l.packageId == second.Id.ToString()),
                "Reassign lines before deleting the old package with Restrict Delete");
        }

    static void TestLaborOrMaterialOnlyCustomPackages()
    {
        foreach (var laborOnly in new[] { true, false })
        {
            var service = Setup(); var input = Input();
            service.Rows[MasterPackage]["re_iscustompackage"] = true;
            service.Add(new Entity("re_laborrate", Guid.NewGuid()) {
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_laborrole"] = new OptionSetValue(126110000),
                ["re_timecategory"] = new OptionSetValue(126110000), ["re_hourlycost"] = 100m,
                ["re_effectivefrom"] = DateTime.UtcNow.AddDays(-1)
            });
            input.laborLines = laborOnly
                ? new List<LaborInput> { new LaborInput { role = 126110000, time = 126110000, hours = 2 } }
                : new List<LaborInput>();
            input.materialLines = laborOnly
                ? new List<MaterialInput>()
                : new List<MaterialInput> { new MaterialInput { description = "Material", part = "MANUAL-1", quantity = 1, unitCost = 10 } };

            Run(service, input);
            var loaded = Load(service, input);
            Assert(laborOnly
                ? loaded.laborLines.Count == 1 && loaded.materialLines.Count == 0
                : loaded.laborLines.Count == 0 && loaded.materialLines.Count == 1,
                "A custom package with either valid labor or valid material must save and load");
        }
    }
    static void TestPresets()
    {
        var method = typeof(DraftPlugin).Assembly.GetType("RepairEstimator.Drafts.OpportunityPresets")
            .GetMethod("Execute", BindingFlags.Static | BindingFlags.NonPublic);
        Func<FakeService, Guid, Draft, PresetResult> call = (service, user, input) =>
            (PresetResult)method.Invoke(null, new object[] { service, user, input });
        var service = Setup();
        Reject(() => call(service, User, new Draft { mode = "presetlist", market = 126110000 }), "Deploy the private preset table");
        service.PresetSchema = true;
        var draft = Input();
        var values = new OpportunityValues {
            branchId = draft.branchId, stateId = draft.stateId, equipmentTypeId = draft.equipmentTypeId,
            jobTypeId = "", building = draft.building, customer = draft.customer, email = draft.email, accountId = draft.accountId,
            phone = "", market = draft.market,
            fields = new List<Field> { new Field { key = "re_proposallanguage", value = "126110000" } }
        };
        var save = new Draft { mode = "presetsave", presetName = "Office", opportunity = values };
        var result = call(service, User, save);
        Assert(result.presets.Single().name == "Office", "Preset create returns saved data");
        Assert(service.Rows.Values.Count(r => r.LogicalName == "re_opportunitypreset") == 1 &&
            !service.Rows.Values.Any(r => r.LogicalName == "re_repairestimate"), "Presets must not create drafts or masters");
        var list = new Draft { mode = "presetlist", market = draft.market };
        Assert(call(service, User, list).presets.Count == 1, "Owner lists own preset");
        var other = Guid.NewGuid();
        Assert(call(service, other, list).presets.Count == 0, "Other user cannot list private preset");
        Assert(call(service, User, new Draft { mode = "presetlist", market = 126110001 }).presets.Count == 0,
            "Preset lists must be market scoped");
        Reject(() => call(service, User, save), "already exists");
        var remove = new Draft { mode = "presetdelete", id = result.presets[0].id };
        Reject(() => call(service, other, remove), "Only the creator");
        values.fields.Add(new Field { key = "re_sellprice", value = "99" });
        Reject(() => call(service, User, save), "Invalid Opportunity preset fields");
        values.fields.RemoveAt(1);
        values.email = "";
        Reject(() => call(service, User, save), "Customer email is required");
        values.email = draft.email;
        values.fields.Add(new Field { key = "re_proposallanguage", value = "126110001" });
        Reject(() => call(service, User, save), "Duplicate");
        values.fields.RemoveAt(1);
        service.Rows[Branch]["statecode"] = new OptionSetValue(1);
        Reject(() => call(service, User, save), "inactive");
        service.Rows[Branch]["statecode"] = new OptionSetValue(0);
        call(service, User, remove);
        for (var index = 0; index < 51; index++) {
            save.presetName = "Preset " + index; call(service, User, save);
        }
        var first = call(service, User, list);
        Assert(first.presets.Count == 50 && !string.IsNullOrEmpty(first.nextToken), "Presets return real continuation token");
        var next = new Draft { mode = "presetlist", market = draft.market, nextToken = first.nextToken };
        Assert(call(service, User, next).presets.Count == 1, "Preset continuation returns remaining records");
        Reject(() => call(service, other, next), "Invalid preset paging token");
        service.Rows.Values.First(r => r.LogicalName == "re_opportunitypreset")["re_payload"] = "null";
        Reject(() => call(service, User, list), "Saved Opportunity preset is invalid");

        service = Setup(); draft = Input(); Run(service, draft);
        service.Rows[Guid.Parse(draft.id)]["re_estimatestatus"] = new OptionSetValue(126110001);
        Assert(((Draft)Read.Invoke(null, new object[] { service, Guid.Parse(draft.id), true })).status == 126110001,
            "Pending requests can be read as clone sources");
        Reject(() => Load(service, draft), "cannot be opened");
        Console.WriteLine("Private Opportunity preset ownership, validation, paging and pending clone cases passed.");
    }

    static void TestContractEquipment()
    {
        var read = typeof(DraftPlugin).Assembly.GetType("RepairEstimator.Drafts.ContractEquipment")
            .GetMethod("Read", BindingFlags.Static | BindingFlags.NonPublic);
        var service = Setup();
        var input = new Draft { mode = "contractcapabilities", branchId = Branch.ToString(), market = 126110000 };
        Func<ContractEquipmentResult> call = () => (ContractEquipmentResult)read.Invoke(null, new object[] { service, input });
        Assert(!call().available, "Missing contract schema must disable lookup explicitly.");
        service.ContractSchema = true;
        Assert(call().available, "Approved contract columns enable lookup.");
        input.mode = "contractsearch"; input.search = "001";
        service.Rows[MasterEquipment]["re_contractnumber"] = "C001";
        service.Rows[MasterEquipment]["re_contractstatus"] = "Active";
        var second = new Entity("re_equipment", Guid.NewGuid()) {
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_equipment"] = "E2",
            ["re_contractnumber"] = "C001", ["re_contractstatus"] = "Active"
        };
        service.Add(second);
        var otherBranch = new Entity("re_equipment", Guid.NewGuid()) {
            ["re_branch"] = new EntityReference("re_branch", Guid.NewGuid()), ["re_equipment"] = "OUT",
            ["re_contractnumber"] = "C001", ["re_contractstatus"] = "Active"
        };
        service.Add(otherBranch);
        var inactive = new Entity("re_equipment", Guid.NewGuid()) {
            ["re_branch"] = new EntityReference("re_branch", Branch), ["re_equipment"] = "INACTIVE",
            ["re_contractnumber"] = "C001", ["re_contractstatus"] = "Cancelled"
        };
        service.Add(inactive);
        Assert(call().contracts.SequenceEqual(new[] { "C001" }), "Search returns distinct branch-scoped Active contracts.");
        input.mode = "contractresolve"; input.contractNumbers = new List<string> { "C001", "MISSING" };
        var resolved = call();
        Assert(resolved.equipment.Count == 2 && resolved.equipment.All(e => e.matched) &&
            resolved.notFound.SequenceEqual(new[] { "MISSING" }), "Resolve all matching units, report missing contracts, never use another branch or cancelled contracts.");
        second["statecode"] = new OptionSetValue(1);
        Assert(call().equipment.Count == 1, "Inactive equipment must not be selected.");
        input.market = 126110001;
        Reject(() => call(), "selected market");
        input.market = 126110000;
        input.contractNumbers = new List<string> { "C%" };
        Reject(() => call(), "valid contract");
        input.contractNumbers = new List<string> { "C001" };
        for (var index = 0; index < 1000; index++)
            service.Add(new Entity("re_equipment", Guid.NewGuid()) {
                ["re_branch"] = new EntityReference("re_branch", Branch), ["re_equipment"] = "P" + index,
                ["re_contractnumber"] = "C001", ["re_contractstatus"] = "Active"
            });
        Reject(() => call(), "processing budget");
        Console.WriteLine("Contract equipment cases passed: schema gate, branch/market scope, Active status, distinct search, all units, paging and budget rejection.");
    }

    sealed class FakeService : IOrganizationService
    {
        public readonly Dictionary<Guid, Entity> Rows = new Dictionary<Guid, Entity>();
        public int Deletes;
        public int FinalCalculationTouches;
        public int RateQueries;
        public bool CatalogSchema;
        public bool PackagePricingSchema;
        public bool PresetSchema;
        public bool ContractSchema;
        public int SnapshotPrecision = 10;
        public int CatalogDetailsCapacity = 20000;
        public readonly Dictionary<string, int[]> ChoiceValues = new Dictionary<string, int[]> {
            {"re_papertype", new[] { 126110000, 126110001, 126110002, 727000042 }},
            {"re_re_leadsourcechoice", new[] { 126110000, 126110001, 126110002 }},
            {"re_yesnounknowchoice", new[] { 126110000, 126110001, 126110002 }},
            {"re_competingbidstatus", new[] { 126110000, 126110001, 126110002, 126110003 }},
            {"re_billingplan", new[] { 126110000, 126110001, 126110002, 126110003 }},
            {"re_yesno", new[] { 126110000, 126110001 }},
            {"re_workcenterrequestchoice", new[] { 126110000, 126110001 }},
            {"re_proposallanguagechoice", new[] { 126110000, 126110001 }},
            {"re_timecateogry", new[] { 126110000, 126110001 }},
        };
        public readonly List<string> ChoiceReads = new List<string>();
        public ConcurrencyBehavior LastConcurrency;
        long version;
        public void Add(Entity row) { row["statecode"] = new OptionSetValue(0); row.RowVersion = (++version).ToString(); Rows[row.Id] = row; }
        static Entity Clone(Entity row) { var clone = new Entity(row.LogicalName, row.Id) { RowVersion = row.RowVersion };
            foreach (var value in row.Attributes) clone[value.Key] = value.Value; return clone; }
        public Guid Create(Entity row) {
            if (row.Id == Guid.Empty) row.Id = Guid.NewGuid();
            if (Rows.ContainsKey(row.Id)) throw new InvalidPluginExecutionException("Duplicate record");
            var copy = Clone(row);
            if (row.LogicalName == "re_repairestimate") copy["re_name"] = "0000000042";
            Add(copy); return row.Id;
        }
        public Entity Retrieve(string name, Guid id, ColumnSet columns) => Clone(Rows[id]);
        public EntityCollection RetrieveMultiple(QueryBase query) {
            var q = (QueryExpression)query;
            if (q.EntityName == "re_laborrate") RateQueries++;
            if (q.EntityName == "re_plannergroup" && q.Criteria.Conditions.Any(c =>
                c.AttributeName == "re_mainbranch" && c.Values.Any(value => value is EntityReference)))
                throw new InvalidPluginExecutionException("Planner Group lookup filters require a Guid value.");
            var rows = Rows.Values.Where(r => r.LogicalName == q.EntityName && Matches(r, q.Criteria));
            var all = rows.ToList();
            if (q.Distinct) all = all.GroupBy(r => string.Join("|", q.ColumnSet.Columns.Select(c =>
                r.GetAttributeValue<string>(c)))).Select(g => g.First()).ToList();
            if (q.TopCount.HasValue) return new EntityCollection(all.Take(q.TopCount.Value).Select(Clone).ToList());
            var count = q.PageInfo?.Count ?? 0;
            if (count == 0) return new EntityCollection(all.Select(Clone).ToList());
            var offset = (q.PageInfo.PageNumber - 1) * count;
            return new EntityCollection(all.Skip(offset).Take(count).Select(Clone).ToList()) {
                MoreRecords = offset + count < all.Count, PagingCookie = "page" + q.PageInfo.PageNumber
            };
        }
        static object Scalar(object value) => value is EntityReference r ? (object)r.Id : value is OptionSetValue o ? o.Value : value;
        static bool Matches(Entity row, FilterExpression filter) {
            var results = filter.Conditions.Select(c => {
                row.Attributes.TryGetValue(c.AttributeName, out var value); value = Scalar(value);
                if (c.Operator == ConditionOperator.Null) return value == null;
                if (c.Operator == ConditionOperator.NotNull) return value != null;
                if (c.Operator == ConditionOperator.Equal) return Equals(value, Scalar(c.Values[0]));
                if (c.Operator == ConditionOperator.In) return c.Values.Any(v => Equals(value, Scalar(v)));
                if (c.Operator == ConditionOperator.BeginsWith)
                    return value is string text && text.StartsWith((string)c.Values[0], StringComparison.OrdinalIgnoreCase);
                if (c.Operator == ConditionOperator.Like)
                    return value is string match && match.IndexOf(((string)c.Values[0]).Trim('%'), StringComparison.OrdinalIgnoreCase) >= 0;
                if (value == null) return false;
                var comparison = ((IComparable)value).CompareTo(c.Values[0]);
                return c.Operator == ConditionOperator.LessEqual ? comparison <= 0 : comparison >= 0;
            }).Concat(filter.Filters.Select(f => Matches(row, f)));
            return filter.FilterOperator == LogicalOperator.And ? results.All(x => x) : results.Any(x => x);
        }
        public void Update(Entity row) {
            if (row.LogicalName == "re_repairestimate" && row.Attributes.Count == 1 &&
                row.Contains("re_calculatedon"))
                FinalCalculationTouches++;
            foreach (var value in row.Attributes) Rows[row.Id][value.Key] = value.Value;
            Rows[row.Id].RowVersion = (++version).ToString();
        }
        public void Delete(string name, Guid id) {
            if (name == "re_estimatepackage" && Rows.Values.Any(r =>
                r.GetAttributeValue<EntityReference>("re_estimatepackage")?.Id == id))
                throw new InvalidPluginExecutionException("Package deletion is restricted by linked custom lines.");
            Rows.Remove(id); Deletes++;
        }
        public OrganizationResponse Execute(OrganizationRequest request) {
            if (request is RetrieveAllEntitiesRequest) {
                var response = new RetrieveAllEntitiesResponse();
                response.Results["EntityMetadata"] = (CatalogSchema
                    ? new[] { "re_sparepart", "re_partpricingconfiguration", "re_estimatematerialline" }
                    : new string[0]).Concat(PresetSchema ? new[] { "re_opportunitypreset" } : new string[0])
                    .Select(name => new EntityMetadata { LogicalName = name }).ToArray();
                return response;
            }
            if (request is RetrieveEntityRequest entity) {
                if (entity.LogicalName == "re_equipment") {
                    var equipment = new EntityMetadata { LogicalName = entity.LogicalName };
                    typeof(EntityMetadata).GetProperty("Attributes").SetValue(equipment, ContractSchema
                        ? new AttributeMetadata[] {
                            new StringAttributeMetadata { LogicalName = "re_contractnumber", MaxLength = 100 },
                            new StringAttributeMetadata { LogicalName = "re_contractstatus", MaxLength = 100 }
                        } : new AttributeMetadata[0]);
                    var equipmentResponse = new RetrieveEntityResponse();
                    equipmentResponse.Results["EntityMetadata"] = equipment;
                    return equipmentResponse;
                }
                if (entity.LogicalName == "re_estimatepackage") {
                    var package = new EntityMetadata { LogicalName = entity.LogicalName };
                    typeof(EntityMetadata).GetProperty("Attributes").SetValue(package, PackagePricingSchema
                        ? new AttributeMetadata[] {
                            new MoneyAttributeMetadata { LogicalName = "re_materialbeforemarkup" },
                            new BooleanAttributeMetadata { LogicalName = "re_packagepricedkone" }
                        } : new AttributeMetadata[0]);
                    var packageResponse = new RetrieveEntityResponse();
                    packageResponse.Results["EntityMetadata"] = package;
                    return packageResponse;
                }
                if (entity.LogicalName == "re_opportunitypreset") {
                    var preset = new EntityMetadata { LogicalName = entity.LogicalName, OwnershipType = OwnershipTypes.UserOwned };
                    typeof(EntityMetadata).GetProperty("Attributes").SetValue(preset, new AttributeMetadata[] {
                        new StringAttributeMetadata { LogicalName = "re_name", MaxLength = 100 },
                        new MemoAttributeMetadata { LogicalName = "re_payload", MaxLength = 20000 },
                        new PicklistAttributeMetadata { LogicalName = "re_market", OptionSet = new OptionSetMetadata(new OptionMetadataCollection(
                            new[] { 126110000, 126110001, 126110002 }.Select(v => new OptionMetadata(new Label("", 1033), v)).ToList())) }
                    });
                    var presetResponse = new RetrieveEntityResponse();
                    presetResponse.Results["EntityMetadata"] = preset;
                    return presetResponse;
                }
                var type = typeof(DraftPlugin).Assembly.GetType("RepairEstimator.Drafts.PartCatalog");
                var field = entity.LogicalName == "re_sparepart" ? "PartColumns" :
                    entity.LogicalName == "re_partpricingconfiguration" ? "ConfigColumns" : "SnapshotColumns";
                var names = ((string[])type.GetField(field, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null))
                    .Concat(new[] { "re_estimatepackage" });
                var metadata = new EntityMetadata { LogicalName = entity.LogicalName };
                typeof(EntityMetadata).GetProperty("Attributes").SetValue(metadata, names.Select(name => {
                    AttributeMetadata attribute;
                    if (name == "re_unitcostprecise" || name == "re_unitpriceprecise" || name == "re_sellingprice")
                        attribute = new DecimalAttributeMetadata { Precision = SnapshotPrecision };
                    else if (new[] { "re_usdcost", "re_usdprice", "re_sourceusdcost", "re_sourceusdprice", "re_pricingunit" }.Contains(name))
                        attribute = new DecimalAttributeMetadata { Precision = 6 };
                    else if (new[] { "re_usdtocadfactor", "re_costonlyfactor", "re_markuppct", "re_defaultmarkuppct" }.Contains(name))
                        attribute = new DecimalAttributeMetadata { Precision = 2 };
                    else if (name == "re_sparepart" || name == "re_currency" || name == "re_estimatepackage")
                        attribute = new LookupAttributeMetadata { Targets = new[] { name == "re_currency" ? "transactioncurrency" : name } };
                    else if (name == "re_parttype" || name == "re_materialsource" || name == "re_materialscope" || name == "re_market")
                        attribute = new PicklistAttributeMetadata { OptionSet = new OptionSetMetadata(new OptionMetadataCollection(
                            new[] { 126110000, 126110001, 126110002 }.Select(value => new OptionMetadata(new Label("", 1033), value)).ToList())) };
                    else if (name == "re_catalogdetailsjson") attribute = new MemoAttributeMetadata { MaxLength = CatalogDetailsCapacity };
                    else if (name == "re_isenabled") attribute = new BooleanAttributeMetadata();
                    else if (name == "statecode") attribute = new StateAttributeMetadata();
                    else if (name == "re_effectivefrom" || name == "re_effectiveto" || name == "re_refreshedon") attribute = new DateTimeAttributeMetadata();
                    else attribute = new StringAttributeMetadata();
                    attribute.LogicalName = name;
                    return attribute;
                }).Concat(PackagePricingSchema && entity.LogicalName == "re_estimatematerialline"
                    ? new AttributeMetadata[] { new PicklistAttributeMetadata { LogicalName = "re_materialpricingmode",
                        OptionSet = new OptionSetMetadata(new OptionMetadataCollection(new[] { 126110000, 126110001 }
                            .Select(v => new OptionMetadata(new Label("", 1033), v)).ToList())) } }
                    : new AttributeMetadata[0]).ToArray());
                var response = new RetrieveEntityResponse();
                response.Results["EntityMetadata"] = metadata;
                return response;
            }
            if (request is RetrieveOptionSetRequest choice) {
                Assert(ChoiceValues.ContainsKey(choice.Name) && !choice.RetrieveAsIfPublished,
                    "Read only published global draft choices");
                ChoiceReads.Add(choice.Name);
                var metadata = new OptionSetMetadata();
                foreach (var value in ChoiceValues[choice.Name]) {
                    var label = new Label("Live " + choice.Name + " " + value, 1033);
                    label.LocalizedLabels.Add(new LocalizedLabel("Choix " + choice.Name, 1036));
                    metadata.Options.Add(new OptionMetadata(label, value));
                }
                var response = new RetrieveOptionSetResponse();
                response.Results["OptionSetMetadata"] = metadata;
                return response;
            }
            if (request is CreateRequest create) {
                var response = new CreateResponse();
                response.Results["id"] = Create(create.Target);
                return response;
            }
            if (request is DeleteRequest delete) {
                Delete(delete.Target.LogicalName, delete.Target.Id);
                return new DeleteResponse();
            }
            var update = (UpdateRequest)request;
            if (update.ConcurrencyBehavior == ConcurrencyBehavior.IfRowVersionMatches) {
                LastConcurrency = update.ConcurrencyBehavior;
                if (Rows[update.Target.Id].RowVersion != update.Target.RowVersion)
                    throw new InvalidPluginExecutionException("Row version conflict");
            }
            Update(update.Target); return new UpdateResponse();
        }
        public void Associate(string name, Guid id, Relationship relationship, EntityReferenceCollection entities) =>
            throw new NotSupportedException();
        public void Disassociate(string name, Guid id, Relationship relationship, EntityReferenceCollection entities) =>
            throw new NotSupportedException();
    }
}
