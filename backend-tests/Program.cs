using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xrm.Sdk;
using RepairEstimator.Drafts;

class Program
{
    static readonly MethodInfo Apply = typeof(DraftPlugin).GetMethod("ApplyFields", BindingFlags.Static | BindingFlags.NonPublic);
    static List<Field> Valid() => new List<Field> {
        new Field { key = "re_proposallanguage", value = "126110000" },
        new Field { key = "re_timecategory", value = "126110000" },
        new Field { key = "re_leadsource", value = "126110000" },
        new Field { key = "re_leadcontactname", value = "Repair Requestor" },
        new Field { key = "re_leadsourceemail", value = "requestor@example.invalid" },
        new Field { key = "re_usetax", value = "5" },
        new Field { key = "re_freight", value = "14" },
    };
    static void Assert(bool value, string message) { if (!value) throw new Exception(message); }
    static void Reject(List<Field> fields)
    {
        try { Apply.Invoke(null, new object[] { new Entity(), fields, true }); }
        catch (TargetInvocationException e) when (e.InnerException is InvalidPluginExecutionException) { return; }
        throw new Exception("Invalid field input was accepted.");
    }
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--catalog")
        {
            DraftServiceTests.TestCatalogParts();
            DraftServiceTests.TestCatalogTransparency();
            return;
        }
        if (args.Length == 1 && args[0] == "--customer-defaults")
        {
            DraftServiceTests.TestCustomerDefaults();
            Console.WriteLine("Customer defaults, eligibility, scope and truncation cases passed.");
            return;
        }
        if (args.Length == 1 && args[0] == "--customer-phone")
        {
            DraftServiceTests.TestCustomerPhoneValidation();
            Console.WriteLine("Customer phone validation cases passed.");
            return;
        }
        if (args.Length == 1 && args[0] == "--package-equipment")
        {
            DraftServiceTests.TestPackageEquipment();
            Console.WriteLine("Package equipment persistence and validation cases passed.");
            return;
        }
        if (args.Length == 1 && args[0] == "--planner-group-equipment")
        {
            DraftServiceTests.TestPlannerGroupEquipmentScope();
            Console.WriteLine("Planner Group equipment scope cases passed.");
            return;
        }
        if (args.Length != 0) throw new ArgumentException("Unknown test selector.");
        var header = new Entity();
        Apply.Invoke(null, new object[] { header, Valid(), true });
        Assert((decimal)header["re_usetax"] == .05m && (decimal)header["re_freight"] == .14m, "Percentage conversion");
        Reject(new List<Field>());
        var fields = Valid(); fields.Add(new Field { key = "re_sellprice", value = "-1" }); Reject(fields);
        fields = Valid(); fields.Add(new Field { key = "re_estimatestatus", value = "126110002" }); Reject(fields);
        fields = Valid(); fields.RemoveAll(field => field.key == "re_leadsource"); Reject(fields);
        fields = Valid(); fields.Find(field => field.key == "re_leadsource").value = "126110003"; Reject(fields);
        fields = Valid(); fields.Find(field => field.key == "re_leadsourceemail").value = "not-an-email"; Reject(fields);
        fields = Valid(); fields.Add(new Field { key = "re_numberoftechs", value = "4" }); Reject(fields);
        fields = Valid(); fields.Add(new Field { key = "re_usetax", value = "10" }); Reject(fields);
        fields = Valid(); fields[2].value = "101"; Reject(fields);
        fields = Valid(); fields.Add(new Field { key = "re_billingplan", value = "126110003" });
        Apply.Invoke(null, new object[] { new Entity(), fields, true });
        fields = Valid(); fields.Add(new Field { key = "re_competingbids", value = "126110003" });
        Apply.Invoke(null, new object[] { new Entity(), fields, true });
        Console.WriteLine("Backend field validation cases passed.");
        DraftServiceTests.RunAll();
    }
}
