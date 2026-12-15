using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using RepairEstimator.Drafts;
using RepairEstimator.Plugins.Infrastructure;
using RepairEstimator.Plugins.Plugins;
using RepairEstimator.Plugins.Pricing;
using RepairEstimator.Plugins.Automation;
using Xunit;

namespace RepairEstimator.Tests
{
    public class PluginIntegrationTests
    {
        static SubmissionPdfAttachment ValidSubmissionPdf() => new SubmissionPdfAttachment {
            filename = "estimate.pdf", attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
        };

        static string WithSubmissionPdf(string json)
        {
            var input = ExportSnapshot.Deserialize<Draft>(json);
            input.submissionPdf = ValidSubmissionPdf();
            return ExportSnapshot.Serialize(input);
        }

        [Theory]
        [InlineData("save", null)]
        [InlineData("save", "")]
        [InlineData("submit", "   ")]
        [InlineData("save", "not-a-guid")]
        [InlineData("submit", "00000000-0000-0000-0000-000000000000")]
        public void Draft_save_and_submit_reject_missing_or_invalid_job_type(string mode, string jobTypeId)
        {
            var db = new Pipeline();
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.mode = mode;
            if (mode == "submit") request.submissionPdf = ValidSubmissionPdf();
            request.jobTypeId = jobTypeId;
            var error = Assert.Throws<InvalidPluginExecutionException>(() => db.Save(ExportSnapshot.Serialize(request)));
            Assert.Contains(string.IsNullOrWhiteSpace(jobTypeId) ? "Job type is required" : "Select a valid Job type", error.Message);
            Assert.False(db.Rows.ContainsKey(db.EstimateId));
        }

        [Fact]
        public void Existing_draft_requires_active_job_type_before_saving()
        {
            var db = new Pipeline();
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(db.DraftJson()));
            db.Rows[db.EstimateId].Attributes.Remove(Names.Estimate.JobType);
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.True(string.IsNullOrEmpty(loaded.jobTypeId));
            loaded.mode = "save";
            Assert.Contains("Job type is required",
                Assert.Throws<InvalidPluginExecutionException>(() => db.Save(ExportSnapshot.Serialize(loaded))).Message);
            loaded.jobTypeId = db.JobTypeId.ToString();
            db.Rows[db.JobTypeId]["statecode"] = new OptionSetValue(1);
            Assert.Contains("inactive",
                Assert.Throws<InvalidPluginExecutionException>(() => db.Save(ExportSnapshot.Serialize(loaded))).Message);
            db.Rows[db.JobTypeId]["statecode"] = new OptionSetValue(0);
            var updated = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(loaded)));
            Assert.Equal(saved.jobTypeId, updated.jobTypeId);
        }

        [Fact]
        public void Request_rates_roundtrip_and_apply_to_package_and_additional_material()
        {
            var db = new Pipeline();
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            request.fields.Single(f => f.key == "re_usetax").value = "8";
            request.fields.Single(f => f.key == "re_freight").value = "20";
            request.fields.Add(new Field { key = "re_additionalmaterial", value = "100" });
            request.fields.Add(new Field { key = "re_additionalmiscellaneous", value = "50" });
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            var header = db.Rows[db.EstimateId];
            Assert.Equal(.08m, header.GetAttributeValue<decimal>(Names.Estimate.UseTax));
            Assert.Equal(.20m, header.GetAttributeValue<decimal>(Names.Estimate.Freight));
            Assert.Equal(328m, header.GetAttributeValue<Money>(Names.Estimate.PackageEstimatedCost).Value);
            Assert.Equal(192m, header.GetAttributeValue<Money>(Names.Estimate.TotalAdditionalCost).Value);
            Assert.Equal(520m, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            loaded.mode = "save";
            loaded.fields.RemoveAll(f => f.key == "re_usetax" || f.key == "re_freight");
            db.Save(ExportSnapshot.Serialize(loaded));
            header = db.Rows[db.EstimateId];
            Assert.Equal(0m, header.GetAttributeValue<decimal>(Names.Estimate.UseTax));
            Assert.Equal(0m, header.GetAttributeValue<decimal>(Names.Estimate.Freight));
            db.Add(Names.IncentiveRate.Entity,
                (Names.IncentiveRate.MinimumCmii, 0m),
                (Names.IncentiveRate.AmPayout, 0m),
                (Names.IncentiveRate.BdPayout, 0m));
            Assert.Equal(300m, header.GetAttributeValue<Money>(Names.Estimate.PackageEstimatedCost).Value);
            Assert.Equal(450m, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Catalog_selling_override_reaches_saved_pricing_and_frozen_exports(bool kone)
        {
            var db = new Pipeline();
            db.Rows[db.BranchId]["re_branchnumber"] = "SYNTHETIC";
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            AddCustomDescriptionLines(request);
            db.Save(ExportSnapshot.Serialize(request));
            var line = db.Rows.Values.Single(e => e.LogicalName == "re_estimatematerialline");
            line.Attributes.Remove("re_materialpricingmode");
            line["re_parttype"] = new OptionSetValue(kone ? 126110000 : 126110001);
            line["re_sparepart"] = new EntityReference("re_sparepart", Guid.NewGuid());
            line["re_unitpriceprecise"] = 20m;
            line["re_sellingprice"] = 30m;
            if (kone) line["re_markuppct"] = 10m;
            var column = kone ? Names.Estimate.SuggestedPriceKoneMaterial : Names.Estimate.SuggestedPrice;
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            var firstPrice = db.Rows[db.EstimateId].GetAttributeValue<Money>(column).Value;
            var firstCost = db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value;
            line["re_sellingprice"] = 40m;
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            Assert.Equal(firstCost, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(firstPrice + (kone ? 11m : 10m) * line.GetAttributeValue<decimal>("re_quantity"),
                db.Rows[db.EstimateId].GetAttributeValue<Money>(column).Value);
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Equal(20m, loaded.materialLines[0].unitPrice);
            Assert.Equal(40m, loaded.materialLines[0].sellingPrice);
            var frozen = ExportSnapshot.Capture(db.Caller, db.Rows[db.EstimateId], Guid.NewGuid(), "sample");
            Assert.Equal(20m, frozen.materials[0].cells.Single(c => c.key == "re_unitpriceprecise").number);
            Assert.Equal(40m, frozen.materials[0].cells.Single(c => c.key == "re_sellingprice").number);
            line["re_sellingprice"] = null;
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            if (kone)
                Assert.Equal(firstPrice - 11m * line.GetAttributeValue<decimal>("re_quantity"),
                    db.Rows[db.EstimateId].GetAttributeValue<Money>(column).Value);
            else
                Assert.NotEqual(firstPrice, db.Rows[db.EstimateId].GetAttributeValue<Money>(column).Value);
        }

        [Fact]
        public void Manual_non_kone_precise_cost_and_selling_price_roundtrip_and_affect_pricing()
        {
            var db = new Pipeline();
            db.Rows[db.BranchId]["re_branchnumber"] = "SYNTHETIC";
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            AddCustomDescriptionLines(request);
            var material = request.materialLines.Single();
            material.partType = "non-kone";
            material.pricingSource = "manual";
            material.unitCost = 25.1234567891m;
            material.sellingPrice = 30m;
            db.Save(ExportSnapshot.Serialize(request));
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            var saved = Assert.Single(loaded.materialLines);
            Assert.Equal(25.1234567891m, saved.unitCost);
            Assert.Equal(30m, saved.sellingPrice);
            var header = db.Rows[db.EstimateId];
            var initial = header.GetAttributeValue<Money>(Names.Estimate.SuggestedPrice).Value;
            var cost = header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value;
            loaded.mode = "save";
            saved.sellingPrice = 40m;
            db.Save(ExportSnapshot.Serialize(loaded));
            header = db.Rows[db.EstimateId];
            Assert.Equal(cost, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(initial + 10m * saved.quantity, header.GetAttributeValue<Money>(Names.Estimate.SuggestedPrice).Value);
            var frozen = ExportSnapshot.Capture(db.Caller, header, Guid.NewGuid(), "sample");
            Assert.Equal(25.1234567891m, frozen.materials.Single().cells.Single(c => c.key == "re_unitcostprecise").number);
            Assert.Equal(40m, frozen.materials.Single().cells.Single(c => c.key == "re_sellingprice").number);
        }

        [Fact]
        public void Manual_kone_selling_price_round_trips_and_uses_itemized_markup_without_vk13()
        {
            var db = new Pipeline();
            db.Rows[db.BranchId]["re_branchnumber"] = "SYNTHETIC";
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            AddCustomDescriptionLines(request);
            var material = request.materialLines.Single();
            material.partType = "kone";
            material.pricingSource = "manual";
            material.unitCost = 25m;
            material.sellingPrice = 30m;
            material.markupPercent = 10m;
            db.Save(ExportSnapshot.Serialize(request));

            var header = db.Rows[db.EstimateId];
            var line = db.Rows.Values.Single(e => e.LogicalName == "re_estimatematerialline");
            var firstPrice = header.GetAttributeValue<Money>(Names.Estimate.SuggestedPriceKoneMaterial).Value;
            var firstCost = header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value;
            Assert.Equal(800m + 33m * material.quantity, firstPrice);
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            var saved = Assert.Single(loaded.materialLines);
            Assert.Equal("manual", saved.pricingSource);
            Assert.Equal("kone", saved.partType);
            Assert.Equal(25m, saved.unitCost);
            Assert.Equal(30m, saved.sellingPrice);
            Assert.Null(saved.catalogPartId);
            Assert.Null(saved.unitPrice);

            line["re_sellingprice"] = 40m;
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            Assert.Equal(firstCost, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(firstPrice + 11m * material.quantity,
                db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.SuggestedPriceKoneMaterial).Value);
            var frozen = ExportSnapshot.Capture(db.Caller, db.Rows[db.EstimateId], Guid.NewGuid(), "sample");
            Assert.Equal(40m, frozen.materials[0].cells.Single(c => c.key == "re_sellingprice").number);
        }

        [Fact]
        public void Completed_catalog_price_with_zero_source_VK13_reaches_pricing_and_frozen_export()
        {
            foreach (var kone in new[] { true, false })
            {
                var db = new Pipeline();
                db.Rows[db.BranchId]["re_branchnumber"] = "SYNTHETIC";
                db.Rows[db.PackageId]["re_iscustompackage"] = true;
                var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
                request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                    ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
                AddCustomDescriptionLines(request);
                db.Save(ExportSnapshot.Serialize(request));
                var line = db.Rows.Values.Single(e => e.LogicalName == "re_estimatematerialline");
                line.Attributes.Remove("re_materialpricingmode");
                line["re_parttype"] = new OptionSetValue(kone ? 126110000 : 126110001);
                line["re_sparepart"] = new EntityReference("re_sparepart", Guid.NewGuid());
                line["re_unitcostprecise"] = line.GetAttributeValue<Money>("re_unitcost").Value;
                line["re_unitpriceprecise"] = 0m;
                line["re_sellingprice"] = 30m;
                line["re_catalogdetailsjson"] = ExportSnapshot.Serialize(new CatalogDetails {
                    number = "SYNTHETIC", sourcePrice = 0m, unitPrice = 0m, requiresSellingPrice = true,
                    issues = new List<string> { "inactive", "invalid-price" }
                });
                if (kone) line["re_markuppct"] = 10m;
                var column = kone ? Names.Estimate.SuggestedPriceKoneMaterial : Names.Estimate.SuggestedPrice;
                db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
                var firstPrice = db.Rows[db.EstimateId].GetAttributeValue<Money>(column).Value;
                var firstCost = db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value;
                line["re_sellingprice"] = 40m;
                db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
                Assert.Equal(firstCost, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
                Assert.Equal(firstPrice + (kone ? 11m : 10m) * line.GetAttributeValue<decimal>("re_quantity"),
                    db.Rows[db.EstimateId].GetAttributeValue<Money>(column).Value);
                var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
                Assert.Equal(0m, loaded.materialLines.Single().unitPrice);
                Assert.Equal(40m, loaded.materialLines.Single().sellingPrice);
                Assert.Equal(0m, loaded.materialLines.Single().catalogDetails.sourcePrice);
                Assert.Contains("invalid-price", loaded.materialLines.Single().catalogDetails.issues);
                var frozen = ExportSnapshot.Capture(db.Caller, db.Rows[db.EstimateId], Guid.NewGuid(), "sample");
                Assert.Equal(line.GetAttributeValue<string>("re_catalogdetailsjson"),
                    frozen.materials.Single().cells.Single(c => c.key == "re_catalogdetailsjson").text);
            }
        }

        [Fact]
        public void Catalog_KONE_with_zero_saved_VK13_and_no_override_uses_markup_fallback()
        {
            var db = new Pipeline();
            db.Rows[db.BranchId]["re_branchnumber"] = "SYNTHETIC";
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            AddCustomDescriptionLines(request);
            db.Save(ExportSnapshot.Serialize(request));
            var line = db.Rows.Values.Single(e => e.LogicalName == "re_estimatematerialline");
            line.Attributes.Remove("re_materialpricingmode");
            line.Attributes.Remove("re_sellingprice");
            line["re_parttype"] = new OptionSetValue(126110000);
            line["re_sparepart"] = new EntityReference("re_sparepart", Guid.NewGuid());
            line["re_unitcostprecise"] = line.GetAttributeValue<Money>("re_unitcost").Value;
            line["re_unitpriceprecise"] = 0m;
            line["re_markuppct"] = 10m;
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            Assert.Equal(PricingEngine.Version,
                db.Rows[db.EstimateId].GetAttributeValue<string>(Names.Estimate.CalculationVersion));
            Assert.NotNull(db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.SuggestedPriceKoneMaterial));
        }

        [Fact]
        public void Unlisted_KONE_saves_reloads_and_prices_manual_amounts_at_fixed_markup()
        {
            var db = new Pipeline();
            db.Rows[db.BranchId]["re_branchnumber"] = "SYNTHETIC";
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            AddCustomDescriptionLines(request);
            var material = request.materialLines.Single();
            material.part = "UNLISTED-01";
            material.partType = "kone";
            material.pricingSource = "manual";
            material.unitCost = 25.12345m;
            material.sellingPrice = 30m;
            material.markupPercent = 10m;
            db.Save(ExportSnapshot.Serialize(request));
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            var saved = loaded.materialLines.Single();
            Assert.Equal("kone", saved.partType);
            Assert.Equal("manual", saved.pricingSource);
            Assert.Equal(25.12345m, saved.unitCost);
            Assert.Equal(30m, saved.sellingPrice);
            Assert.Null(saved.catalogPartId);
            Assert.Null(saved.unitPrice);
            Assert.Null(saved.catalogDetails);
            var header = db.Rows[db.EstimateId];
            var column = Names.Estimate.SuggestedPriceKoneMaterial;
            var firstPrice = header.GetAttributeValue<Money>(column).Value;
            var firstCost = header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value;
            loaded.mode = "save";
            saved.sellingPrice = 40m;
            db.Save(ExportSnapshot.Serialize(loaded));
            header = db.Rows[db.EstimateId];
            Assert.Equal(firstCost, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(firstPrice + 11m * material.quantity, header.GetAttributeValue<Money>(column).Value);
            var line = db.Rows.Values.Single(e => e.LogicalName == "re_estimatematerialline");
            line["re_unitpriceprecise"] = 20m;
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            Assert.Equal("unavailable", db.Rows[db.EstimateId].GetAttributeValue<string>(Names.Estimate.CalculationVersion));
        }

        [Fact]
        public void Custom_cost_equipment_links_roundtrip_clear_and_export_without_master_lookup()
        {
            var db = new Pipeline();
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            request.equipment[0].number = "0000123";
            request.equipment[0].matched = false;
            request.equipment[0].id = "";
            AddCustomDescriptionLines(request);
            request.laborLines[0].equipmentNumber = request.materialLines[0].equipmentNumber = "0000123";
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal("0000123", saved.laborLines.Single().equipmentNumber);
            Assert.Equal("0000123", saved.materialLines.Single().equipmentNumber);
            var snapshotRow = db.Rows.Values.Single(e => e.LogicalName == "re_estimateequipment");
            foreach (var row in db.Rows.Values.Where(e => e.LogicalName == "re_estimatelaborline" || e.LogicalName == "re_estimatematerialline"))
                Assert.Equal(snapshotRow.Id, row.GetAttributeValue<EntityReference>("re_estimateequipment").Id);
            var exported = ExportSnapshot.Capture(db.Caller, db.Rows[db.EstimateId], Guid.NewGuid(), "sample");
            Assert.Equal("0000123", exported.labor.Single().cells.Single(c => c.key == "re_equipmentnumber").text);
            Assert.Equal("0000123", exported.materials.Single().cells.Single(c => c.key == "re_equipmentnumber").text);
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            loaded.mode = "save";
            loaded.laborLines[0].equipmentNumber = loaded.materialLines[0].equipmentNumber = null;
            var preserved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(loaded)));
            Assert.Equal("0000123", preserved.materialLines[0].equipmentNumber);
            Assert.Equal("0000123", preserved.laborLines[0].equipmentNumber);
            preserved.mode = "save";
            preserved.laborLines[0].equipmentNumber = preserved.materialLines[0].equipmentNumber = "";
            var cleared = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(preserved)));
            Assert.Null(cleared.materialLines[0].equipmentNumber);
            Assert.Null(cleared.laborLines[0].equipmentNumber);
            var broken = db.Rows.Values.Single(e => e.LogicalName == "re_estimatematerialline");
            broken["re_estimateequipment"] = new EntityReference("re_estimateequipment", Guid.NewGuid());
            Assert.Contains("equipment outside", Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}")).Message);
            Assert.Contains("EXPORT_LINE_EQUIPMENT_INVALID", Assert.Throws<InvalidPluginExecutionException>(() =>
                ExportSnapshot.Capture(db.Caller, db.Rows[db.EstimateId], Guid.NewGuid(), "sample")).Message);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Custom_cost_equipment_must_be_in_its_package(bool labor)
        {
            var db = new Pipeline();
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            AddCustomDescriptionLines(request);
            if (labor) request.laborLines[0].equipmentNumber = "NOT-SELECTED";
            else request.materialLines[0].equipmentNumber = "NOT-SELECTED";
            Assert.Contains("equipment must be selected", Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Save(ExportSnapshot.Serialize(request))).Message);
            request.equipment.Add(new EquipmentInput { id = "", number = "SECOND", matched = false });
            request.packages[0].equipmentNumbers = new List<string> { request.equipment[0].number };
            request.packages[0].allEquipment = false;
            if (labor) request.laborLines[0].equipmentNumber = "SECOND";
            else request.materialLines[0].equipmentNumber = "SECOND";
            // Fake Pipeline does not roll back failed requests: start with a fresh ID/version.
            request.version = db.Rows[db.EstimateId].RowVersion;
            Assert.Contains("equipment must be selected", Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Save(ExportSnapshot.Serialize(request))).Message);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Custom_package_descriptions_save_reload_and_clear_without_changing_master(bool custom)
        {
            var db = new Pipeline();
            db.Rows[db.PackageId]["re_iscustompackage"] = custom;
            var masterName = db.Rows[db.PackageId].GetAttributeValue<string>("re_packagenameen");
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            request.packages[0].nameEn = "Estimate custom name";
            request.packages[0].nameFr = "Estimate French name";
            request.packages[0].scopeEn = "First line\nSecond line";
            request.packages[0].scopeFr = "French scope";
            if (custom) AddCustomDescriptionLines(request);
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal(custom ? request.packages[0].nameEn : masterName, saved.packages[0].nameEn);
            Assert.Equal(masterName, db.Rows[db.PackageId].GetAttributeValue<string>("re_packagenameen"));
            if (!custom) return;
            Assert.Equal(request.packages[0].nameFr, saved.packages[0].nameFr);
            Assert.Equal(request.packages[0].scopeEn, saved.packages[0].scopeEn);
            Assert.Equal(request.packages[0].scopeFr, saved.packages[0].scopeFr);
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Equal(saved.packages[0].scopeEn, loaded.packages[0].scopeEn);
            loaded.mode = "save";
            loaded.packages[0].nameEn = "";
            loaded.packages[0].scopeEn = "";
            loaded.packages[0].nameFr = "";
            loaded.packages[0].scopeFr = "";
            var cleared = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(loaded)));
            Assert.Equal("", cleared.packages[0].nameEn);
            Assert.Equal("", cleared.packages[0].scopeEn);
            Assert.Equal("", cleared.packages[0].nameFr);
            Assert.Equal("", cleared.packages[0].scopeFr);
            var reloaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Equal("", reloaded.packages[0].nameFr);
            Assert.Equal("", reloaded.packages[0].scopeFr);
            reloaded.mode = "save";
            reloaded.packages[0].nameFr = null;
            reloaded.packages[0].scopeFr = null;
            var omitted = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(reloaded)));
            Assert.Equal("", omitted.packages[0].nameFr);
            Assert.Equal("", omitted.packages[0].scopeFr);
            omitted.mode = "save";
            omitted.packages[0].nameFr = "Restored";
            omitted.packages[0].scopeFr = "Restored scope";
            var restored = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(omitted)));
            Assert.Equal("Restored", restored.packages[0].nameFr);
            Assert.Equal("Restored scope", restored.packages[0].scopeFr);
        }

        [Theory]
        [InlineData(500, 10000, true)]
        [InlineData(501, 10000, false)]
        [InlineData(500, 10001, false)]
        public void Custom_package_description_limits_are_enforced(int nameLength, int scopeLength, bool valid)
        {
            var db = new Pipeline();
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            request.packages[0].nameEn = new string('n', nameLength);
            request.packages[0].scopeEn = new string('s', scopeLength);
            AddCustomDescriptionLines(request);
            if (valid)
            {
                var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
                Assert.Equal(request.packages[0].nameEn, saved.packages[0].nameEn);
                Assert.Equal(request.packages[0].scopeEn, saved.packages[0].scopeEn);
            }
            else
            {
                var error = Assert.Throws<InvalidPluginExecutionException>(() => db.Save(ExportSnapshot.Serialize(request)));
                Assert.Contains((nameLength > 500 ? 500 : 10000) + " characters", error.Message);
            }
        }

        static void AddCustomDescriptionLines(Draft request)
        {
            request.laborLines = new List<LaborInput> {
                new LaborInput { id = "custom-labor", packageId = request.packages[0].id,
                    role = 126110000, time = 126110000, hours = 1 }
            };
            request.materialLines = new List<MaterialInput> {
                new MaterialInput { id = "custom-material", packageId = request.packages[0].id,
                    description = "Manual part", vendor = "Independent", part = "P1",
                    quantity = 1, unitCost = 25, sellingPrice = 30, pricingSource = "manual", partType = "non-kone" }
            };
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Optional_location_save_reload_clear_and_submit_preserve_required_email(string location)
        {
            var db = new Pipeline();
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            saved.mode = "save";
            saved.building = location;
            var cleared = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(saved)));
            Assert.Equal("", cleared.building);
            Assert.Null(db.Rows[db.EstimateId].GetAttributeValue<string>("re_buildingname"));
            var loaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Equal("", loaded.building);
            Assert.Equal(saved.email, loaded.email);
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            loaded.mode = "submit";
            loaded.submissionPdf = ValidSubmissionPdf();
            loaded.fields.RemoveAll(field => field.key == "re_sellprice" || field.key == "re_billingplan");
            loaded.fields.Add(new Field { key = "re_sellprice", value = "1000" });
            loaded.fields.Add(new Field { key = "re_billingplan", value = "126110000" });
            var submitted = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(loaded)));
            Assert.Equal(Labels.SubmittedStatus, submitted.status);
            Assert.Equal("", submitted.building);
            Assert.Equal(saved.email, submitted.email);
        }

        [Fact]
        public void Optional_location_still_enforces_300_character_limit()
        {
            var db = new Pipeline();
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            request.building = new string('x', 300);
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal(request.building, saved.building);
            saved.mode = "save";
            saved.building = new string('x', 301);
            var error = Assert.Throws<InvalidPluginExecutionException>(() => db.Save(ExportSnapshot.Serialize(saved)));
            Assert.Contains("300 characters", error.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Opportunity_presets_allow_blank_location_but_require_email(string location)
        {
            var db = new Pipeline();
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account")).Id.ToString();
            var values = new OpportunityValues {
                branchId = request.branchId, stateId = request.stateId, equipmentTypeId = request.equipmentTypeId,
                jobTypeId = "", building = location, customer = request.customer, email = request.email,
                phone = "", market = request.market, accountId = request.accountId, contactId = request.contactId,
                fields = request.fields.Where(field => field.key == "re_proposallanguage").ToList()
            };
            var validate = typeof(DraftPlugin).Assembly.GetType("RepairEstimator.Drafts.OpportunityPresets")
                .GetMethod("Validate", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var result = (OpportunityValues)validate.Invoke(null, new object[] { db.Caller, values });
            Assert.Equal("", result.building);
            Assert.False(string.IsNullOrWhiteSpace(result.email));
            values.contactId = null;
            values.email = "";
            var error = Assert.Throws<System.Reflection.TargetInvocationException>(() =>
                validate.Invoke(null, new object[] { db.Caller, values }));
            Assert.Contains("Customer email is required", error.InnerException.Message);
        }

        [Fact]
        public void Customer_search_includes_partial_linked_contacts_without_email()
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account"));
            var contact = db.Add("contact", ("re_salesforcecontactid", "source-contact"), ("re_sourceactive", true),
                ("parentcustomerid", account.ToEntityReference()), ("re_salesforcename", "Master Customer"),
                ("telephone1", " "), ("mobilephone", "123"));
            db.Add("contact", ("re_salesforcecontactid", "inactive"), ("re_sourceactive", false),
                ("parentcustomerid", account.ToEntityReference()), ("re_salesforcename", "Inactive"));
            db.Add("contact", ("re_salesforcecontactid", "other-parent"), ("re_sourceactive", true),
                ("parentcustomerid", new EntityReference("account", Guid.NewGuid())), ("re_salesforcename", "Other"));
            var response = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(new Draft {
                mode = "contactsearch", search = "", accountId = account.Id.ToString()
            })));
            var result = Assert.Single(response.contacts);
            Assert.Equal(contact.Id.ToString("D"), result.id);
            Assert.Equal("Master Customer", result.name);
            Assert.Equal("", result.email);
            Assert.Equal("123", result.phone);
        }

        [Fact]
        public void Customer_manual_selection_clears_previous_contact_lookup_without_deleting_master()
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account"));
            var contact = db.Add("contact", ("re_salesforcecontactid", "source-contact"), ("re_sourceactive", true),
                ("parentcustomerid", account.ToEntityReference()), ("re_salesforcename", "Master Customer"),
                ("emailaddress1", "master@example.invalid"));
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = account.Id.ToString(); request.contactId = contact.Id.ToString();
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            saved.mode = "save"; saved.contactId = null;
            saved.customer = "Manual Customer"; saved.email = "manual@example.invalid"; saved.phone = "123";
            var updated = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(saved)));
            Assert.Null(updated.contactId);
            Assert.Null(updated.contactMaster);
            Assert.Null(db.Rows[db.EstimateId].GetAttributeValue<EntityReference>("re_customercontact"));
            Assert.Equal("Manual Customer", updated.customer);
            Assert.Equal("manual@example.invalid", updated.email);
            Assert.Equal("master@example.invalid", contact.GetAttributeValue<string>("emailaddress1"));
            Assert.Single(db.Rows.Values, row => row.LogicalName == "contact");
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void Customer_missing_details_save_reload_and_update_without_master_writes(bool linked, bool complete)
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account"));
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = account.Id.ToString();
            request.customer = "Manual Customer"; request.email = "manual@example.invalid"; request.phone = "123";
            Entity contact = null;
            if (linked)
            {
                contact = db.Add("contact", ("re_salesforcecontactid", "source-contact"), ("re_sourceactive", true),
                    ("parentcustomerid", account.ToEntityReference()), ("re_salesforcename", "Master Customer"),
                    ("emailaddress1", complete ? "master@example.invalid" : "   "),
                    ("telephone1", complete ? "456" : " "));
                request.contactId = contact.Id.ToString();
            }
            var response = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal(linked ? "Master Customer" : "Manual Customer", response.customer);
            Assert.Equal(complete ? "master@example.invalid" : "manual@example.invalid", response.email);
            Assert.Equal(complete ? "456" : "123", response.phone);
            Assert.Equal(request.contactId, response.contactId);
            Assert.Equal(account.Id, db.Rows[db.EstimateId].GetAttributeValue<EntityReference>("re_customeraccount").Id);
            Assert.Equal(contact?.Id, db.Rows[db.EstimateId].GetAttributeValue<EntityReference>("re_customercontact")?.Id);
            Assert.Equal(linked ? 1 : 0, db.Rows.Values.Count(row => row.LogicalName == "contact"));
            if (linked && !complete)
            {
                Assert.Equal("   ", contact.GetAttributeValue<string>("emailaddress1"));
                Assert.Equal("   ", response.contactMaster.email);
            }
            var reloaded = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Equal(response.email, reloaded.email);
            reloaded.mode = "save"; reloaded.email = "updated@example.invalid"; reloaded.phone = "789";
            var updated = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(reloaded)));
            Assert.Equal(complete ? "master@example.invalid" : "updated@example.invalid", updated.email);
            Assert.Equal(complete ? "456" : "789", updated.phone);
            Assert.Equal(PricingEngine.Version, updated.pricingState);
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            updated.mode = "submit";
            updated.submissionPdf = ValidSubmissionPdf();
            updated.fields.RemoveAll(field => field.key == "re_sellprice");
            updated.fields.Add(new Field { key = "re_sellprice", value = "1000" });
            var submitted = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(updated)));
            Assert.Equal(Labels.SubmittedStatus, submitted.status);
            Assert.Equal(updated.email, submitted.email);
            Assert.Equal(updated.contactId, submitted.contactId);
            Assert.Equal(linked ? 1 : 0, db.Rows.Values.Count(row => row.LogicalName == "contact"));
        }

        [Theory]
        [InlineData("", "manual@example.invalid", "Customer name is required")]
        [InlineData("Manual", "", "Customer email is required")]
        [InlineData("Manual", "   ", "Customer email is required")]
        [InlineData("Manual", "invalid-email", "valid email address")]
        public void Customer_manual_details_reject_invalid_required_values(string name, string email, string error)
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account"));
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = account.Id.ToString(); request.customer = name; request.email = email;
            Assert.Contains(error, Assert.Throws<InvalidPluginExecutionException>(
                () => db.Save(ExportSnapshot.Serialize(request))).Message);
            Assert.False(db.Rows.ContainsKey(db.EstimateId));
        }

        [Theory]
        [InlineData("wrong-parent")]
        [InlineData("inactive")]
        [InlineData("wrong-market")]
        [InlineData("malformed-contact")]
        public void Customer_manual_fallback_does_not_bypass_master_validation(string scenario)
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", scenario == "wrong-market" ? "CKE" : "MKOF"),
                ("accountnumber", "A1"), ("name", "Account"));
            var contact = db.Add("contact", ("re_salesforcecontactid", "source-contact"),
                ("re_sourceactive", scenario != "inactive"),
                ("parentcustomerid", new EntityReference("account", scenario == "wrong-parent" ? Guid.NewGuid() : account.Id)));
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = account.Id.ToString();
            request.contactId = scenario == "malformed-contact" ? "invalid" : contact.Id.ToString();
            Assert.Throws<InvalidPluginExecutionException>(() => db.Save(ExportSnapshot.Serialize(request)));
            Assert.False(db.Rows.ContainsKey(db.EstimateId));
        }

        [Fact]
        public void Package_equipment_subset_is_loaded_calculated_and_frozen_in_export()
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account"));
            var contact = db.Add("contact", ("re_salesforcecontactid", "source-contact"), ("re_sourceactive", true),
                ("parentcustomerid", account.ToEntityReference()), ("re_salesforcename", "Customer"),
                ("emailaddress1", "customer@example.invalid"));
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = account.Id.ToString(); request.contactId = contact.Id.ToString();
            request.equipment = Enumerable.Range(1, 5).Select(n => new EquipmentInput { number = "E" + n, matched = false }).ToList();
            request.packages[0].equipmentNumbers = new List<string> { "E1", "E2", "E3", "E4" };
            var response = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal(request.packages[0].equipmentNumbers, response.packages[0].equipmentNumbers);
            Assert.Equal(PricingEngine.Version, response.pricingState);
            Assert.Equal(1200m, db.Rows[db.EstimateId].GetAttributeValue<Money>("re_totaltruecost").Value);
            var snapshot = ExportSnapshot.Capture(db.Caller, db.Rows[db.EstimateId], Guid.NewGuid(), "sample");
            var package = Assert.Single(snapshot.packages);
            Assert.Equal(4m, package.cells.Single(c => c.key == "re_quantity").number);
            Assert.Contains("E4", package.cells.Single(c => c.key == "re_equipmentnumbers").text);
        }

        [Fact]
        public void Draft_submit_uses_enabled_configuration_and_returns_locked_pending_delivery_not_submitted()
        {
            var db = new Pipeline(true);
            db.Add("re_exportconfiguration", ("re_name", "RepairEstimator"), ("statecode", new OptionSetValue(0)),
                ("re_enabled", true), ("re_outputmode", "sample"), ("re_flowuser", new EntityReference("systemuser", db.UserId)));
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            var json = db.DraftJson().Replace("\"mode\":\"save\"", "\"mode\":\"submit\"")
                .Replace("\"fields\":[", "\"fields\":[{\"key\":\"re_sellprice\",\"value\":\"1000\"},");
            var input = ExportSnapshot.Deserialize<Draft>(json);
            input.submissionPdf = new SubmissionPdfAttachment {
                filename = "REQ-42-submitted.pdf", attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
            };
            var record = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(input)));
            Assert.Equal(Labels.DraftStatus, record.status);
            Assert.Equal(ExportState.Pending, record.exportDelivery.state);
            var queued = Assert.Single(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
            var payload = ExportSnapshot.Deserialize<ExportPayload>(queued.GetAttributeValue<string>("re_payload"));
            Assert.Equal("REQ-42-submitted.pdf", payload.submissionPdf.filename);
            Assert.Equal("JVBERi0xLjQKJcTl8uXrCg==", payload.submissionPdf.attachmentBase64);
            Assert.Throws<InvalidPluginExecutionException>(() => db.Save(db.DraftJson(record.version)));
            var clone = ExportSnapshot.Deserialize<Draft>(db.Save("{\"mode\":\"clonesource\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Null(clone.exportDelivery);
        }

        [Fact]
        public void Draft_submit_with_pdf_stores_attachment_and_submits_without_workbook_queue()
        {
            var db = new Pipeline(true);
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            var input = ExportSnapshot.Deserialize<Draft>(db.DraftJson().Replace("\"mode\":\"save\"", "\"mode\":\"submit\"")
                .Replace("\"fields\":[", "\"fields\":[{\"key\":\"re_sellprice\",\"value\":\"1000\"},"));
            input.submissionPdf = new SubmissionPdfAttachment {
                filename = "REQ-42-submitted.pdf", attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
            };
            var result = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(input)));
            Assert.Equal(Labels.SubmittedStatus, result.status);
            Assert.Null(result.exportDelivery);
            var stored = Assert.Single(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
            Assert.Equal("submissionpdf", stored.GetAttributeValue<string>("re_outputmode"));
            Assert.Equal("submissionpdf:" + db.EstimateId.ToString("D"), stored.GetAttributeValue<string>("re_submissionkey"));
            var payload = ExportSnapshot.Deserialize<ExportPayload>(stored.GetAttributeValue<string>("re_payload"));
            Assert.Equal(input.submissionPdf.filename, payload.submissionPdf.filename);
            Assert.Equal(input.submissionPdf.attachmentBase64, payload.submissionPdf.attachmentBase64);
            Assert.Null(db.Rows[db.EstimateId].GetAttributeValue<EntityReference>(ExportRequestPlugin.HeaderRequest));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Draft_submit_without_pdf_fails_before_writes(bool queueEnabled)
        {
            var db = new Pipeline();
            if (queueEnabled)
                db.Add("re_exportconfiguration", ("re_name", "RepairEstimator"), ("statecode", new OptionSetValue(0)),
                    ("re_enabled", true), ("re_outputmode", "sample"), ("re_flowuser", new EntityReference("systemuser", db.UserId)));
            db.Save(db.DraftJson());
            var version = db.Rows[db.EstimateId].RowVersion;
            var json = db.DraftJson(version).Replace("\"mode\":\"save\"", "\"mode\":\"submit\"");
            var error = Assert.Throws<InvalidPluginExecutionException>(() => db.Save(json));
            Assert.Contains("RE-151|SUBMISSION_PDF_REQUIRED", error.Message);
            Assert.Equal(version, db.Rows[db.EstimateId].RowVersion);
            Assert.Equal(Labels.DraftStatus, db.Rows[db.EstimateId].GetAttributeValue<OptionSetValue>(Names.Estimate.Status).Value);
            Assert.DoesNotContain(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
        }

        [Fact]
        public void Submission_pdf_cannot_be_stored_by_a_direct_export_api_call()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            var command = new ExportCommand {
                operation = "submissionpdf", estimateId = db.EstimateId.ToString("D"),
                filename = "estimate.pdf", attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
            };
            Assert.Throws<InvalidPluginExecutionException>(() => db.Invoke(new ExportRequestPlugin(),
                ExportRequestPlugin.Api, null, null, 1, ExportSnapshot.Serialize(command)));
            Assert.DoesNotContain(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
        }

        [Fact]
        public void Export_guard_allows_new_drafts_but_rejects_reserved_export_fields_on_create()
        {
            var db = new Pipeline(true);
            var draft = new Entity(Names.Estimate.Entity, Guid.NewGuid());
            draft[Names.Estimate.Status] = new OptionSetValue(Labels.DraftStatus);
            Assert.Equal(draft.Id, db.Caller.Create(draft));
            var reserved = new Entity(Names.Estimate.Entity, Guid.NewGuid());
            reserved[ExportRequestPlugin.LockVersion] = 1;
            Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Create(reserved));
        }

        [Fact]
        public void Export_queues_frozen_validated_data_locks_all_writes_and_finalizes_only_after_acceptance()
        {
            var db = new Pipeline(true);
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            db.Save(db.DraftJson().Replace("\"fields\":[", "\"fields\":[{\"key\":\"re_sellprice\",\"value\":\"1000\"},"));
            var plugin = new ExportRequestPlugin(db.UserId.ToString("D"), null);
            Func<ExportCommand, ExportResponse> invoke = command => ExportSnapshot.Deserialize<ExportResponse>(
                (string)db.Invoke(plugin, ExportRequestPlugin.Api, null, null, 1, ExportSnapshot.Serialize(command))["ResultJson"]);
            var queued = invoke(new ExportCommand {
                operation = "queue", estimateId = db.EstimateId.ToString(), mode = "sample",
                filename = "REQ-42-submitted.pdf", attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
            });
            Assert.Equal(ExportState.Pending, queued.state);
            Assert.Equal(Labels.DraftStatus, db.Rows[db.EstimateId].GetAttributeValue<OptionSetValue>(Names.Estimate.Status).Value);
            Assert.Equal(queued.requestId, invoke(new ExportCommand {
                operation = "queue", estimateId = db.EstimateId.ToString(), mode = "expanded" }).requestId);
            Assert.Single(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
            Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) {
                [Names.Estimate.SellPrice] = new Money(2000) }));
            var child = db.Rows.Values.First(row => row.LogicalName == Names.EstimatePackage.Entity);
            Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Update(new Entity(child.LogicalName, child.Id) {
                [Names.EstimatePackage.Hours] = 9m }));
            Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Delete(child.LogicalName, child.Id));
            var claim = invoke(new ExportCommand { operation = "claim", requestId = queued.requestId, runId = "flow-1" });
            Assert.True(claim.claimed);
            Assert.Equal(claim.hash, ExportSnapshot.Hash(claim.payload));
            Assert.Contains("\"key\":\"re_sellprice\"", claim.payload);
            var frozenPayload = ExportSnapshot.Deserialize<ExportPayload>(claim.payload);
            Assert.Equal("REQ-42-submitted.pdf", frozenPayload.submissionPdf.filename);
            Assert.Equal("JVBERi0xLjQKJcTl8uXrCg==", frozenPayload.submissionPdf.attachmentBase64);
            Assert.False(invoke(new ExportCommand { operation = "claim", requestId = queued.requestId, runId = "flow-2" }).claimed);
            var command = new ExportCommand { requestId = queued.requestId, runId = "flow-1", operation = "finalize" };
            Assert.Throws<InvalidPluginExecutionException>(() => invoke(command));
            command.operation = "generated";
            command.workbookUrl = "https://kone.sharepoint.com/sites/Automation_Testing62/Shared%20Documents/RepairEstimator/Generated/test.xlsx";
            Assert.Equal(ExportState.Generated, invoke(command).state);
            command.operation = "sending";
            Assert.Equal(ExportState.Sending, invoke(command).state);
            Assert.Throws<InvalidPluginExecutionException>(() => invoke(command));
            command.operation = "accepted"; command.receipt = "flow-1:Send_email:Succeeded";
            Assert.Equal(ExportState.Accepted, invoke(command).state);
            var frozenCost = db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value;
            db.Rows[db.BranchId].Attributes.Remove(Names.Branch.MarginGroup);
            command.operation = "finalize";
            Assert.Equal(ExportState.Completed, invoke(command).state);
            Assert.Equal(ExportState.Completed, invoke(command).state);
            Assert.Equal(Labels.SubmittedStatus, db.Rows[db.EstimateId].GetAttributeValue<OptionSetValue>(Names.Estimate.Status).Value);
            Assert.Equal(frozenCost, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.False(invoke(new ExportCommand { operation = "claim", requestId = queued.requestId, runId = "flow-1" }).claimed);
        }

        [Fact]
        public void Share_queues_valid_pdf_without_locking_or_requiring_export_configuration()
        {
            var db = new Pipeline(true);
            db.Save(db.DraftJson());
            var plugin = new ExportRequestPlugin(db.UserId.ToString("D"), null);
            var command = new ExportCommand {
                operation = "share", estimateId = db.EstimateId.ToString(),
                recipient = "manager@example.invalid; approver@example.invalid",
                subject = "Repair estimate review",
                message = "Please review the attached estimate.",
                filename = "estimate.pdf",
                attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
            };
            var response = ExportSnapshot.Deserialize<ExportResponse>((string)db.Invoke(
                plugin, ExportRequestPlugin.Api, null, null, 1, ExportSnapshot.Serialize(command))["ResultJson"]);
            var request = Assert.Single(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
            Assert.Equal(response.requestId, request.Id.ToString("D"));
            Assert.Equal("share", request.GetAttributeValue<string>("re_outputmode"));
            Assert.Equal(ExportState.Pending, request.GetAttributeValue<string>("re_deliverystate"));
            Assert.Null(db.Rows[db.EstimateId].GetAttributeValue<EntityReference>(ExportRequestPlugin.HeaderRequest));
            var payload = request.GetAttributeValue<string>("re_payload");
            Assert.Contains("manager@example.invalid", payload);
            Assert.Contains("JVBERi0xLjQKJcTl8uXrCg==", payload);
        }

        [Fact]
        public void Share_rejects_invalid_attachments_and_recipients()
        {
            var db = new Pipeline(true);
            db.Save(db.DraftJson());
            var plugin = new ExportRequestPlugin(db.UserId.ToString("D"), null);
            var valid = new ExportCommand {
                operation = "share", estimateId = db.EstimateId.ToString(),
                recipient = "manager@example.invalid", subject = "Review", message = "Please review.",
                filename = "estimate.pdf", attachmentBase64 = "JVBERi0xLjQKJcTl8uXrCg=="
            };
            var invalidRecipient = ExportSnapshot.Serialize(new ExportCommand {
                operation = valid.operation, estimateId = valid.estimateId, recipient = "not-an-email",
                subject = valid.subject, message = valid.message, filename = valid.filename,
                attachmentBase64 = valid.attachmentBase64
            });
            var invalidPdf = ExportSnapshot.Serialize(new ExportCommand {
                operation = valid.operation, estimateId = valid.estimateId, recipient = valid.recipient,
                subject = valid.subject, message = valid.message, filename = valid.filename,
                attachmentBase64 = "bm90IGEgcGRm"
            });
            Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Invoke(plugin, ExportRequestPlugin.Api, null, null, 1, invalidRecipient));
            Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Invoke(plugin, ExportRequestPlugin.Api, null, null, 1, invalidPdf));
            Assert.DoesNotContain(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
        }

        [Fact]
        public void Export_rejects_invalid_submission_before_creating_an_outbox_request()
        {
            var db = new Pipeline(true);
            db.Save(db.DraftJson());
            var plugin = new ExportRequestPlugin(db.UserId.ToString("D"), null);
            Assert.Throws<InvalidPluginExecutionException>(() => db.Invoke(plugin, ExportRequestPlugin.Api, null, null, 1,
                ExportSnapshot.Serialize(new ExportCommand { operation = "queue", estimateId = db.EstimateId.ToString(), mode = "sample" })));
            Assert.DoesNotContain(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
        }

        [Fact]
        public void Export_queue_rejects_invalid_submission_pdf_before_creating_an_outbox_request()
        {
            var db = new Pipeline(true);
            db.Save(db.DraftJson());
            var plugin = new ExportRequestPlugin(db.UserId.ToString("D"), null);
            var command = new ExportCommand {
                operation = "queue", estimateId = db.EstimateId.ToString(), mode = "sample",
                filename = "estimate.pdf", attachmentBase64 = "bm90IGEgcGRm"
            };
            Assert.Throws<InvalidPluginExecutionException>(() => db.Invoke(
                plugin, ExportRequestPlugin.Api, null, null, 1, ExportSnapshot.Serialize(command)));
            Assert.DoesNotContain(db.Rows.Values, row => row.LogicalName == ExportRequestPlugin.Table);
        }

        [Fact]
        public void Choice_read_mode_returns_published_metadata_for_every_draft_choice_without_writing_estimates()
        {
            var db = new Pipeline();
            var before = db.Rows.Count;
            var response = db.Save("{\"mode\":\"choices\"}");
            Assert.Contains("\"mode\":\"choices\"", response);
            foreach (var key in new[] { "re_workcenterrequest", "re_hasbeenapproved", "re_nationalaccount", "re_emergency",
                "re_customerbudgeted", "re_papertype", "re_consultantinvolved", "re_competingbids",
                "re_proposallanguage", "re_timecategory", "re_billingplan" })
                Assert.Contains("\"key\":\"" + key + "\"", response);
            Assert.Contains("\"en\":\"Non KONE Paper\",\"fr\":\"FR Non KONE Paper\",\"value\":126110000", response);
            Assert.Equal(before, db.Rows.Count);
            Assert.Equal(0, db.Calculations);
        }

        [Fact]
        public void Choice_selection_roundtrips_and_invalid_metadata_values_fail_before_writes()
        {
            var db = new Pipeline();
            var invalid = db.DraftJson().Replace("\"fields\":[",
                "\"fields\":[{\"key\":\"re_papertype\",\"value\":\"99\"},");
            Assert.Contains("Invalid published choice for re_papertype",
                Assert.Throws<InvalidPluginExecutionException>(() => db.Save(invalid)).Message);
            Assert.False(db.Rows.ContainsKey(db.EstimateId));
            var response = db.Save(invalid.Replace("\"value\":\"99\"", "\"value\":\"126110001\""));
            Assert.Contains("\"key\":\"re_papertype\",\"value\":\"126110001\"", response);
        }

        [Fact]
        public void Submit_saves_current_inputs_validates_prices_and_locks_parent_and_children()
        {
            var db = new Pipeline();
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            var json = db.DraftJson().Replace("\"mode\":\"save\"", "\"mode\":\"submit\"")
                .Replace("\"fields\":[", "\"fields\":[{\"key\":\"re_sellprice\",\"value\":\"1000\"},");
            var response = db.Save(WithSubmissionPdf(json));
            Assert.Contains("\"status\":126110002", response);
            var header = db.Rows[db.EstimateId];
            Assert.Equal(Labels.SubmittedStatus, header.GetAttributeValue<OptionSetValue>(Names.Estimate.Status).Value);
            Assert.True(header.Contains(Names.Estimate.SubmittedOn));
            Assert.Contains("\"status\":126110002", db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}"));
            Assert.Throws<InvalidPluginExecutionException>(() => db.Save(db.DraftJson(header.RowVersion)));
            var line = db.Rows.Values.First(e => e.LogicalName == Names.EstimatePackage.Entity);
            Assert.Throws<InvalidPluginExecutionException>(() => db.Invoke(new ChildLockPlugin(), "Update",
                new Entity(line.LogicalName, line.Id)));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Submission_enforces_configured_billing_plan_threshold(bool billingPlan)
        {
            var db = new Pipeline();
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            var fields = "{\"key\":\"re_sellprice\",\"value\":\"6000\"}," +
                (billingPlan ? "{\"key\":\"re_billingplan\",\"value\":\"126110000\"}," : "");
            var json = db.DraftJson().Replace("\"mode\":\"save\"", "\"mode\":\"submit\"")
                .Replace("\"fields\":[", "\"fields\":[" + fields);
            json = WithSubmissionPdf(json);
            if (billingPlan) Assert.Contains("\"status\":126110002", db.Save(json));
            else Assert.Contains("RE-103", Assert.Throws<InvalidPluginExecutionException>(() => db.Save(json)).Message);
        }

        [Fact]
        public void Submission_rejects_stale_versions_and_unavailable_pricing()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            var version = db.Rows[db.EstimateId].RowVersion;
            db.Save(db.DraftJson(version));
            Assert.Contains("version conflict", Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Save(WithSubmissionPdf(db.DraftJson(version).Replace("\"mode\":\"save\"", "\"mode\":\"submit\"")))).Message);
            db.RemoveTable(Names.LaborRate.Entity);
            var json = WithSubmissionPdf(db.DraftJson(db.Rows[db.EstimateId].RowVersion).Replace("\"mode\":\"save\"", "\"mode\":\"submit\""));
            Assert.Contains("RE-102", Assert.Throws<InvalidPluginExecutionException>(() => db.Save(json)).Message);
        }

        [Theory]
        [InlineData("0", null, "RE-100")]
        [InlineData("100", null, "RE-101")]
        [InlineData("100", "Required justification", null)]
        public void Submission_applies_server_price_and_margin_justification_checks(string price, string comment, string error)
        {
            var db = new Pipeline();
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            var fields = "{\"key\":\"re_sellprice\",\"value\":\"" + price + "\"},";
            if (comment != null) fields += "{\"key\":\"re_margincomments\",\"value\":\"" + comment + "\"},";
            var json = db.DraftJson().Replace("\"mode\":\"save\"", "\"mode\":\"submit\"")
                .Replace("\"fields\":[", "\"fields\":[" + fields);
            json = WithSubmissionPdf(json);
            if (error == null) Assert.Contains("\"status\":126110002", db.Save(json));
            else {
                var ex = Assert.Throws<InvalidPluginExecutionException>(() => db.Save(json));
                Assert.Contains(error, ex.Message);
                Assert.Equal(Labels.DraftStatus, db.Rows[db.EstimateId].GetAttributeValue<OptionSetValue>(Names.Estimate.Status).Value);
            }
        }

        [Theory]
        [InlineData(true, true, true)]
        [InlineData(false, true, false)]
        [InlineData(true, false, false)]
        public void Request_tag_requires_matching_estimate_and_trusted_api_ancestry(
            bool trustedApi, bool matchingId, bool expected)
        {
            var id = Guid.NewGuid();
            var root = new Mock<IPluginExecutionContext>();
            root.SetupGet(c => c.MessageName).Returns(trustedApi ? "re_DraftEstimate" : "Update");
            root.SetupGet(c => c.SharedVariables).Returns(new ParameterCollection());
            var operation = new Mock<IPluginExecutionContext>();
            operation.SetupGet(c => c.MessageName).Returns("Create");
            operation.SetupGet(c => c.SharedVariables).Returns(new ParameterCollection {
                ["tag"] = "RepairEstimator.DraftBatch:" + (matchingId ? id : Guid.NewGuid()).ToString("D")
            });
            operation.SetupGet(c => c.ParentContext).Returns(root.Object);
            var step = new Mock<IPluginExecutionContext>();
            step.SetupGet(c => c.MessageName).Returns("Create");
            step.SetupGet(c => c.SharedVariables).Returns(new ParameterCollection());
            step.SetupGet(c => c.ParentContext).Returns(operation.Object);
            step.SetupGet(c => c.InputParameters).Returns(new ParameterCollection {
                ["Target"] = new Entity(Names.EstimateEquipment.Entity, Guid.NewGuid()) {
                    [Names.ChildParentLookup] = new EntityReference(Names.Estimate.Entity, id)
                }
            });
            var factory = new Mock<IOrganizationServiceFactory>();
            var trace = new Mock<ITracingService>();
            var provider = new Mock<IServiceProvider>();
            provider.Setup(p => p.GetService(typeof(IPluginExecutionContext))).Returns(step.Object);
            provider.Setup(p => p.GetService(typeof(IOrganizationServiceFactory))).Returns(factory.Object);
            provider.Setup(p => p.GetService(typeof(ITracingService))).Returns(trace.Object);
            var error = Record.Exception(() => new EstimateEquipmentSnapshotPlugin().Execute(provider.Object));
            if (expected) Assert.Null(error);
            else Assert.Contains("RE-141", Assert.IsType<InvalidPluginExecutionException>(error).Message);
        }

        [Fact]
        public void Real_draft_api_runs_one_final_calculation_and_preserves_snapshots_on_update()
        {
            var db = new Pipeline();
            db.Add(Names.IncentiveRate.Entity,
                (Names.IncentiveRate.MinimumCmii, 0m),
                (Names.IncentiveRate.AmPayout, 0m),
                (Names.IncentiveRate.BdPayout, 0m));
            var request = db.DraftJson();
            var result = db.Save(request);
            Assert.Contains("\"pricingState\":\"" + PricingEngine.Version + "\"", result);
            Assert.Equal(1, db.Calculations);
            var header = db.Rows[db.EstimateId];
            Assert.Equal(300m, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(600m, header.GetAttributeValue<Money>(Names.Estimate.SuggestedPrice).Value);
            Assert.Equal(0m, header.GetAttributeValue<decimal>(Names.Estimate.UseTax));
            Assert.Equal(0m, header.GetAttributeValue<decimal>(Names.Estimate.Freight));
            var first = ExportSnapshot.Deserialize<Draft>(db.Save(db.DraftJson(header.RowVersion)
                .Replace("\"fields\":[", "\"fields\":[{\"key\":\"re_sellprice\",\"value\":\"420000\"},")));
            Assert.Equal(420000m, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.SellPrice).Value);
            Assert.Equal(
                Math.Round((420000m - db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value) / 420000m,
                    4, MidpointRounding.AwayFromZero),
                db.Rows[db.EstimateId].GetAttributeValue<decimal?>(Names.Estimate.ActualCmii));
            Assert.True(db.Rows[db.EstimateId].GetAttributeValue<decimal?>(Names.Estimate.CmiiVariance) >= 0m);
            Assert.Equal(first.version, db.Rows[db.EstimateId].RowVersion);
            db.Rows[db.PackageId]["re_mechanichours"] = 999m;
            db.Rows[db.PackageId]["re_materialmisctaxcost"] = new Money(999m);
            var version = db.Rows[db.EstimateId].RowVersion;
            db.Save(db.DraftJson(version));
            Assert.Equal(3, db.Calculations);
            Assert.Equal(300m, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Throws<InvalidPluginExecutionException>(() => db.Save(db.DraftJson(version)));
            Assert.Equal(3, db.Calculations);
        }

        [Fact]
        public void Below_cost_sell_price_keeps_server_pricing_and_negative_actual_margin()
        {
            var db = new Pipeline();
            db.Add(Names.IncentiveRate.Entity,
                (Names.IncentiveRate.MinimumCmii, 0m),
                (Names.IncentiveRate.AmPayout, 0m),
                (Names.IncentiveRate.BdPayout, 0m));
            db.Save(db.DraftJson());
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) {
                [Names.Estimate.SellPrice] = new Money(25m)
            });
            var header = db.Rows[db.EstimateId];
            Assert.Equal(PricingEngine.Version, header.GetAttributeValue<string>(Names.Estimate.CalculationVersion));
            Assert.Equal(600m, header.GetAttributeValue<Money>(Names.Estimate.SuggestedPrice).Value);
            Assert.Equal(-11m, header.GetAttributeValue<decimal>(Names.Estimate.ActualCmii));
            Assert.Equal(0m, header.GetAttributeValue<Money>(Names.Estimate.AmIncentive).Value);
            Assert.Equal(0m, header.GetAttributeValue<Money>(Names.Estimate.BdIncentive).Value);
        }

        [Fact]
        public void Missing_rate_keeps_draft_but_clears_stale_pricing_and_returns_unavailable()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            db.RemoveTable(Names.LaborRate.Entity);
            var result = db.Save(db.DraftJson(db.Rows[db.EstimateId].RowVersion));
            Assert.Contains("\"pricingState\":\"unavailable\"", result);
            Assert.Null(db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.SuggestedPrice));
            Assert.Null(db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost));
            Assert.Contains(db.Traces, t => t.Contains("LABOR_RATE_MISSING"));
        }

        [Fact]
        public void Missing_configuration_does_not_prevent_draft_capture()
        {
            var db = new Pipeline();
            db.RemoveTable(Names.PricingParameter.Entity);
            Assert.Contains("\"pricingState\":\"unavailable\"", db.Save(db.DraftJson()));
            Assert.Single(db.Rows.Values, r => r.LogicalName == Names.EstimatePackage.Entity);
        }

        [Theory]
        [InlineData("re_bandmatrix", "BAND_MATRIX_AMBIGUOUS")]
        [InlineData("re_redundancyband", "REDUNDANCY_BAND_AMBIGUOUS")]
        [InlineData("re_incentiverate", "INCENTIVE_RATE_AMBIGUOUS")]
        public void Ambiguous_financial_configuration_clears_draft_outputs_and_blocks_submission(string table, string key)
        {
            var db = new Pipeline();
            var account = db.Add("account", ("re_salesforceaccountid", "source-account"),
                ("re_salesorganizations", "MKOF"), ("accountnumber", "A1"), ("name", "Account"));
            var contact = db.Add("contact", ("re_salesforcecontactid", "source-contact"), ("re_sourceactive", true),
                ("parentcustomerid", account.ToEntityReference()), ("re_salesforcename", "Customer"),
                ("emailaddress1", "customer@example.invalid"));
            db.Add(Names.IncentiveRate.Entity, ("re_minimumcmii", 0m), ("re_ampayout", 0m), ("re_bdpayout", 0m));
            var request = ExportSnapshot.Deserialize<Draft>(db.DraftJson());
            request.accountId = account.Id.ToString();
            request.contactId = contact.Id.ToString();
            request.fields.Add(new Field { key = "re_sellprice", value = "1000" });
            var saved = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal(PricingEngine.Version, saved.pricingState);
            Assert.NotNull(db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost));
            foreach (var row in db.Rows.Values.Where(row => row.LogicalName == table).ToList())
                db.Add(table, row.Attributes.Where(a => a.Key != "statecode")
                    .Select(a => (a.Key, a.Value)).ToArray());
            request.version = saved.version;
            var unavailable = ExportSnapshot.Deserialize<Draft>(db.Save(ExportSnapshot.Serialize(request)));
            Assert.Equal("unavailable", unavailable.pricingState);
            foreach (var field in new[] { Names.Estimate.TotalTrueCost, Names.Estimate.SuggestedPrice,
                Names.Estimate.ActualCmii, Names.Estimate.AmIncentive, Names.Estimate.BdIncentive })
                Assert.Null(db.Rows[db.EstimateId][field]);
            Assert.Contains(db.Traces, trace => trace.Contains(key));
            var error = Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) {
                    [Names.Estimate.Status] = new OptionSetValue(Labels.SubmittedStatus)
                }));
            Assert.Contains(key, error.Message);
        }

        [Fact]
        public void Missing_pricing_blocks_submission()
        {
            var db = new Pipeline();
            db.RemoveTable(Names.LaborRate.Entity);
            db.Save(db.DraftJson());
            var target = new Entity(Names.Estimate.Entity, db.EstimateId) {
                [Names.Estimate.Status] = new OptionSetValue(Labels.SubmittedStatus)
            };
            Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Update(target));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void Submitted_estimates_are_locked_even_for_nested_admin_operations(int depth)
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            db.Rows[db.EstimateId][Names.Estimate.Status] = new OptionSetValue(Labels.SubmittedStatus);
            var target = new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.SellPrice] = new Money(1m) };
            var error = Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Invoke(new EstimateLockPlugin(), "Update", target, null, depth));
            Assert.Contains("ESTIMATE_LOCKED", error.Message);
        }

        [Fact]
        public void Moving_child_checks_old_locked_parent_as_well_as_new_parent()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            var child = db.Rows.Values.First(r => r.LogicalName == Names.EstimateEquipment.Entity);
            var nextParent = db.Add(Names.Estimate.Entity, (Names.Estimate.Status, new OptionSetValue(Labels.DraftStatus)));
            db.Rows[db.EstimateId][Names.Estimate.Status] = new OptionSetValue(Labels.SubmittedStatus);
            var target = new Entity(child.LogicalName, child.Id) {
                [Names.ChildParentLookup] = nextParent.ToEntityReference()
            };
            Assert.Throws<InvalidPluginExecutionException>(() => db.Invoke(new ChildLockPlugin(), "Update", target, null, 3));
        }

        [Fact]
        public void Direct_snapshot_writes_are_rejected_outside_the_draft_api()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            var child = db.Rows.Values.First(r => r.LogicalName == Names.EstimatePackage.Entity);
            var target = new Entity(child.LogicalName, child.Id) { [Names.EstimatePackage.Material] = new Money(1m) };
            Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Invoke(new EstimatePackageSnapshotPlugin(), "Update", target));
        }

        [Fact]
        public void Matched_equipment_uses_location_not_sold_to_for_redundancy()
        {
            var db = new Pipeline();
            db.UseMatchedEquipment = true;
            db.Add(Names.Equipment.Entity, ("re_functionallocation", "SITE-A"), ("re_equipment", "E2"), ("re_soldtonumber", "OTHER"));
            db.Add(Names.Equipment.Entity, ("re_functionallocation", "SITE-B"), ("re_equipment", "E3"), ("re_soldtonumber", "CUSTOMER"));
            db.Save(db.DraftJson());
            Assert.Equal(2, db.Rows[db.EstimateId].GetAttributeValue<int>(Names.Estimate.RedundancyCount));
        }

        [Fact]
        public void Configuration_services_never_read_customer_or_estimate_rows()
        {
            var db = new Pipeline();
            db.UseMatchedEquipment = true;
            db.Save(db.DraftJson());
            Assert.DoesNotContain(db.ConfigReads, name => name == Names.Equipment.Entity ||
                name == Names.Estimate.Entity || name == Names.Branch.Entity ||
                name == Names.EstimateEquipment.Entity || name == Names.EstimatePackage.Entity);
        }

        [Fact]
        public void Missing_snapshot_never_falls_back_to_the_package_master()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            var child = db.Rows.Values.Single(r => r.LogicalName == Names.EstimatePackage.Entity);
            child.Attributes.Remove(Names.EstimatePackage.Hours);
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) {
                [Names.Estimate.NumberOfEquipment] = 1
            });
            Assert.Equal("unavailable", db.Rows[db.EstimateId].GetAttributeValue<string>(Names.Estimate.CalculationVersion));
            Assert.Contains(db.Traces, t => t.Contains("PACKAGE_SNAPSHOT_MISSING"));
        }

        [Fact]
        public void Mixed_draft_save_and_reload_use_one_request_rate_pair()
        {
            var db = new Pipeline();
            var custom = db.Add(Names.RepairPackage.Entity,
                ("re_packagenumber", "CSTM"), ("re_packagenameen", "Custom"),
                ("re_proposalscopeen", "Custom scope"), ("re_mechanichours", 0m),
                ("re_materialmisctaxcost", new Money(50m)), ("re_iscustompackage", true),
                ("re_currency", db.Rows[db.PackageId]["re_currency"]));
            var json = db.DraftJson()
                .Replace("\"key\":\"re_usetax\",\"value\":\"0\"", "\"key\":\"re_usetax\",\"value\":\"8\"")
                .Replace("\"key\":\"re_freight\",\"value\":\"0\"", "\"key\":\"re_freight\",\"value\":\"20\"");
            json = json.Substring(0, json.Length - 2) + ",{\"id\":\"" + custom.Id + "\"}]," +
                "\"laborLines\":[{\"id\":\"l\",\"packageId\":\"" + custom.Id + "\",\"role\":126110000,\"time\":126110000,\"hours\":1}]," +
                "\"materialLines\":[{\"id\":\"m\",\"packageId\":\"" + custom.Id + "\",\"description\":\"Motor\",\"part\":\"MOTOR-1\",\"quantity\":1,\"unitCost\":25}]}";
            db.Save(json);
            var header = db.Rows[db.EstimateId];
            // 200 labor + (100 standard material + 50 CSTM snapshot + 25 custom material) * 1.28 + 100 custom labor.
            Assert.Equal(524m, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(0.08m, header.GetAttributeValue<decimal>(Names.Estimate.UseTax));
            Assert.Equal(0.20m, header.GetAttributeValue<decimal>(Names.Estimate.Freight));
            var reloaded = db.Save("{\"mode\":\"load\",\"id\":\"" + db.EstimateId + "\"}");
            Assert.Contains("\"key\":\"re_usetax\",\"value\":\"8", reloaded);
            Assert.Contains("\"key\":\"re_freight\",\"value\":\"20", reloaded);
        }

        [Fact]
        public void Package_kone_save_load_and_recalculate_use_trusted_immutable_package_amounts()
        {
            var db = new Pipeline();
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            db.Rows[db.PackageId]["re_materialbeforemarkup"] = new Money(617.45m);
            db.Rows[db.PackageId]["re_materialmisctaxcost"] = new Money(849.77m);
            var json = db.DraftJson()
                .Replace("\"key\":\"re_usetax\",\"value\":\"0\"", "\"key\":\"re_usetax\",\"value\":\"5\"")
                .Replace("\"key\":\"re_freight\",\"value\":\"0\"", "\"key\":\"re_freight\",\"value\":\"14\"");
            json = json.Substring(0, json.Length - 1) +
                ",\"laborLines\":[{\"role\":126110000,\"time\":126110000,\"hours\":1}]," +
                "\"materialLines\":[{\"packageId\":\"" + db.PackageId +
                "\",\"description\":\"Motor\",\"part\":\"KM1\",\"quantity\":50,\"unitCost\":0,\"partType\":\"kone\",\"pricingSource\":\"package\"}," +
                "{\"packageId\":\"" + db.PackageId +
                "\",\"description\":\"Bracket\",\"part\":\"BRACKET-1\",\"quantity\":2,\"unitCost\":10,\"sellingPrice\":34,\"partType\":\"non-kone\",\"pricingSource\":\"manual\"}]}";
            var response = db.Save(json);
            Assert.Contains("\"materialBeforeMarkup\":617.45", response);
            Assert.Contains("\"pricingSource\":\"package\"", response);
            Assert.Contains("\"pricingState\":\"" + PricingEngine.Version + "\"", response);
            var header = db.Rows[db.EstimateId];
            Assert.Equal(941.25m, header.GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            Assert.Equal(1530.69m, header.GetAttributeValue<Money>(Names.Estimate.SuggestedPriceKoneMaterial).Value);
            db.Rows[db.PackageId]["re_materialbeforemarkup"] = new Money(999m);
            db.Rows[db.PackageId]["re_materialmisctaxcost"] = new Money(1999m);
            response = db.Save(response);
            Assert.Contains("\"materialBeforeMarkup\":617.45", response);
            Assert.Equal(941.25m, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            var package = db.Rows.Values.Single(r => r.LogicalName == Names.EstimatePackage.Entity);
            package.Attributes.Remove("re_materialbeforemarkup");
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) { [Names.Estimate.NumberOfEquipment] = 1 });
            Assert.Equal("unavailable", db.Rows[db.EstimateId].GetAttributeValue<string>(Names.Estimate.CalculationVersion));
        }

        [Fact]
        public void Custom_draft_api_uses_trusted_rates_and_calculates_once_with_package_costs()
        {
            var db = new Pipeline();
            db.Rows[db.PackageId]["re_iscustompackage"] = true;
            var json = db.DraftJson();
            json = json.Substring(0, json.Length - 1) +
                ",\"laborLines\":[{\"id\":\"new-labor\",\"role\":126110000,\"time\":126110000,\"hours\":3,\"rate\":1}]," +
                "\"materialLines\":[{\"id\":\"new-material\",\"description\":\"Motor\",\"vendor\":\"KONE\",\"part\":\"KM1\",\"quantity\":2,\"unitCost\":25}]}";
            var result = db.Save(json);
            Assert.Equal(1, db.Calculations);
            Assert.Contains("\"rate\":100", result);
            Assert.Equal(650m, db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value);
            var labor = db.Rows.Values.Single(e => e.LogicalName == Names.EstimateLaborLine.Entity);
            Assert.Equal(100m, labor.GetAttributeValue<Money>(Names.EstimateLaborLine.Rate).Value);
            var error = Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Update(
                new Entity(labor.LogicalName, labor.Id) { ["re_hourlycost"] = new Money(1m) }));
            Assert.Contains("RE-141", error.Message);
        }

        [Theory]
        [InlineData("re_estimatelaborline")]
        [InlineData("re_estimatematerialline")]
        public void Custom_line_direct_creation_cannot_bypass_the_draft_api(string table)
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            var error = Assert.Throws<InvalidPluginExecutionException>(() => db.Caller.Create(
                new Entity(table) { ["re_repairestimate"] = new EntityReference(Names.Estimate.Entity, db.EstimateId) }));
            Assert.Contains("RE-141", error.Message);
        }

        [Fact]
        public void Oversized_draft_fails_before_creating_records()
        {
            var db = new Pipeline();
            var error = Assert.Throws<InvalidPluginExecutionException>(() =>
                db.Save(db.DraftJson().Replace("\"title\":\"Draft\"", "\"title\":\"" + new string('x', 200000) + "\"")));
            Assert.Contains("request budget", error.Message);
            Assert.False(db.Rows.ContainsKey(db.EstimateId));
        }

        [Fact]
        public void Custom_path_loads_lines_and_keeps_package_costs()
        {
            var db = new Pipeline();
            db.Save(db.DraftJson());
            db.Caller.Update(new Entity(Names.Estimate.Entity, db.EstimateId) {
                [Names.Estimate.Path] = new OptionSetValue(126110001)
            });
            Assert.NotEqual("unavailable", db.Rows[db.EstimateId].GetAttributeValue<string>(Names.Estimate.CalculationVersion));
            Assert.True(db.Rows[db.EstimateId].GetAttributeValue<Money>(Names.Estimate.TotalTrueCost).Value > 0);
        }

        sealed class Pipeline
        {
            public readonly Dictionary<Guid, Entity> Rows = new Dictionary<Guid, Entity>();
            public readonly List<string> Traces = new List<string>(), ConfigReads = new List<string>();
            public readonly Guid EstimateId = Guid.NewGuid(), BranchId = Guid.NewGuid(), StateId = Guid.NewGuid(),
                CountryId = Guid.NewGuid(), CurrencyId = Guid.NewGuid(), TypeId = Guid.NewGuid(), JobTypeId = Guid.NewGuid(),
                PackageId = Guid.NewGuid(), EquipmentId = Guid.NewGuid(), UserId = Guid.NewGuid(), AccountId = Guid.NewGuid();
            public IOrganizationService Caller { get; }
            readonly IOrganizationService config;
            IPluginExecutionContext current;
            string requestTag;
            long version;
            public int Calculations;
            public bool UseMatchedEquipment;
            readonly bool exportEnabled;

            public Pipeline(bool exportEnabled = false)
            {
                this.exportEnabled = exportEnabled;
                var caller = new Mock<IOrganizationService>(MockBehavior.Strict);
                Caller = caller.Object;
                caller.Setup(s => s.Retrieve(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<ColumnSet>()))
                    .Returns((string name, Guid id, ColumnSet cols) => Select(Rows[id], cols));
                caller.Setup(s => s.RetrieveMultiple(It.IsAny<QueryBase>())).Returns((QueryBase q) => Query((QueryExpression)q));
                caller.Setup(s => s.Create(It.IsAny<Entity>())).Returns((Entity e) => Write(e, true));
                caller.Setup(s => s.Update(It.IsAny<Entity>())).Callback((Entity e) => Write(e, false));
                caller.Setup(s => s.Delete(It.IsAny<string>(), It.IsAny<Guid>())).Callback((string name, Guid id) => {
                    var row = Rows[id];
                    if (exportEnabled) Invoke(new ExportLockPlugin(), "Delete", row.ToEntityReference());
                    Invoke(new ChildLockPlugin(), "Delete", row.ToEntityReference());
                    Rows.Remove(id);
                    Invoke(new ChildChangeTriggerPlugin(), "Delete", row.ToEntityReference(), row);
                });
                caller.Setup(s => s.Execute(It.IsAny<OrganizationRequest>())).Returns((OrganizationRequest r) => {
                    if (r is RetrieveEntityRequest entity) {
                        var metadata = new EntityMetadata { LogicalName = entity.LogicalName };
                        typeof(EntityMetadata).GetProperty("Attributes").SetValue(metadata,
                            entity.LogicalName == Names.EstimatePackage.Entity
                            ? new AttributeMetadata[] {
                                new MoneyAttributeMetadata { LogicalName = "re_materialbeforemarkup" },
                                new BooleanAttributeMetadata { LogicalName = "re_packagepricedkone" }
                            }
                            : new AttributeMetadata[] { new DecimalAttributeMetadata { LogicalName = "re_unitcostprecise", Precision = 10 },
                              new DecimalAttributeMetadata { LogicalName = "re_sellingprice", Precision = 10 },
                              new PicklistAttributeMetadata { LogicalName = "re_materialpricingmode",
                                OptionSet = new OptionSetMetadata(new OptionMetadataCollection(new[] { 126110000, 126110001 }
                                    .Select(v => new OptionMetadata(new Label("", 1033), v)).ToList())) } });
                        var response = new RetrieveEntityResponse();
                        response.Results["EntityMetadata"] = metadata;
                        return response;
                    }
                    if (r is RetrieveOptionSetRequest choice) {
                        Assert.False(choice.RetrieveAsIfPublished);
                        var metadata = new OptionSetMetadata();
                        var labels = DraftLabelsFor(choice.Name);
                        for (var n = 0; n < labels.Length; n++) {
                            var label = new Label(labels[n], 1033);
                            label.LocalizedLabels.Add(new LocalizedLabel("FR " + labels[n], 1036));
                            metadata.Options.Add(new OptionMetadata(label, 126110000 + n));
                        }
                        var response = new RetrieveOptionSetResponse();
                        response.Results["OptionSetMetadata"] = metadata;
                        return response;
                    }
                    var previousTag = requestTag;
                    requestTag = r.Parameters.Contains("tag") ? (string)r["tag"] : null;
                    try
                    {
                        if (r.RequestName == ExportRequestPlugin.Api)
                        {
                            var output = Invoke(new ExportRequestPlugin(), ExportRequestPlugin.Api, null, null, 1,
                                (string)r["InputJson"]);
                            var response = new OrganizationResponse();
                            response.Results["ResultJson"] = output["ResultJson"];
                            return response;
                        }
                        if (r is CreateRequest create) {
                            var response = new CreateResponse();
                            response.Results["id"] = Write(create.Target, true);
                            return response;
                        }
                        if (r is DeleteRequest delete) {
                            Caller.Delete(delete.Target.LogicalName, delete.Target.Id);
                            return new DeleteResponse();
                        }
                        var update = (UpdateRequest)r;
                        if (update.ConcurrencyBehavior == ConcurrencyBehavior.IfRowVersionMatches &&
                            Rows[update.Target.Id].RowVersion != update.Target.RowVersion)
                            throw new InvalidPluginExecutionException("Row version conflict");
                        Write(update.Target, false); return new UpdateResponse();
                    }
                    finally { requestTag = previousTag; }
                });
                var system = new Mock<IOrganizationService>(MockBehavior.Strict);
                config = system.Object;
                system.Setup(s => s.Retrieve(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<ColumnSet>()))
                    .Returns((string name, Guid id, ColumnSet cols) => Caller.Retrieve(name, id, cols));
                system.Setup(s => s.Create(It.IsAny<Entity>())).Returns((Entity e) => Caller.Create(e));
                system.Setup(s => s.Update(It.IsAny<Entity>())).Callback((Entity e) => Caller.Update(e));
                system.Setup(s => s.RetrieveMultiple(It.IsAny<QueryBase>())).Returns((QueryBase q) => {
                    var query = (QueryExpression)q; ConfigReads.Add(query.EntityName); return Query(query);
                });
                system.Setup(s => s.Execute(It.IsAny<OrganizationRequest>())).Returns((OrganizationRequest r) => {
                    if (!(r is RetrieveOptionSetRequest)) return Caller.Execute(r);
                    var request = (RetrieveOptionSetRequest)r;
                    var labels = LabelsFor(request.Name);
                    var meta = new OptionSetMetadata { Name = request.Name };
                    for (var n = 0; n < labels.Length; n++)
                        meta.Options.Add(new OptionMetadata(new Label(labels[n], 1033), 126110000 + n));
                    var response = new RetrieveOptionSetResponse();
                    response.Results["OptionSetMetadata"] = meta; return response;
                });
                Seed();
            }

            public string Save(string json)
            {
                var output = Invoke(new DraftPlugin(), "re_DraftEstimate", null, null, 1, json);
                return (string)output["ResultJson"];
            }

            public ParameterCollection Invoke(IPlugin plugin, string message, object target, Entity pre = null,
                int depth = 2, string json = null)
            {
                var input = new ParameterCollection();
                if (target != null) input["Target"] = target;
                if (json != null) input["InputJson"] = json;
                var output = new ParameterCollection();
                var images = new EntityImageCollection();
                if (pre != null) images["pre"] = Select(pre, new ColumnSet(true));
                var context = new Mock<IPluginExecutionContext>();
                context.SetupGet(c => c.MessageName).Returns(message);
                context.SetupGet(c => c.PrimaryEntityName).Returns(
                    target is Entity e ? e.LogicalName : (target as EntityReference)?.LogicalName);
                context.SetupGet(c => c.InputParameters).Returns(input);
                context.SetupGet(c => c.OutputParameters).Returns(output);
                context.SetupGet(c => c.PreEntityImages).Returns(images);
                var shared = new ParameterCollection();
                if (requestTag != null) shared["tag"] = requestTag;
                context.SetupGet(c => c.SharedVariables).Returns(shared);
                context.SetupGet(c => c.ParentContext).Returns(current);
                context.SetupGet(c => c.UserId).Returns(UserId);
                context.SetupGet(c => c.InitiatingUserId).Returns(UserId);
                context.SetupGet(c => c.Depth).Returns(depth);
                context.SetupGet(c => c.IsInTransaction).Returns(true);
                var factory = new Mock<IOrganizationServiceFactory>();
                factory.Setup(f => f.CreateOrganizationService(It.IsAny<Guid?>()))
                    .Returns((Guid? id) => id.HasValue ? Caller : config);
                var trace = new Mock<ITracingService>();
                trace.Setup(t => t.Trace(It.IsAny<string>(), It.IsAny<object[]>()))
                    .Callback((string format, object[] args) => Traces.Add(string.Format(format, args)));
                var provider = new Mock<IServiceProvider>();
                provider.Setup(p => p.GetService(typeof(IPluginExecutionContext))).Returns(context.Object);
                provider.Setup(p => p.GetService(typeof(IOrganizationServiceFactory))).Returns(factory.Object);
                provider.Setup(p => p.GetService(typeof(ITracingService))).Returns(trace.Object);
                var previous = current; current = context.Object;
                try { plugin.Execute(provider.Object); return output; }
                finally { current = previous; }
            }

            Guid Write(Entity target, bool create)
            {
                if (target.Id == Guid.Empty) target.Id = Guid.NewGuid();
                var pre = create ? null : Select(Rows[target.Id], new ColumnSet(true));
                var message = create ? "Create" : "Update";
                if (target.LogicalName == Names.Estimate.Entity)
                {
                    if (exportEnabled) Invoke(new ExportLockPlugin(), message, target);
                    if (!create) Invoke(new EstimateLockPlugin(), message, target);
                    if (!IsBatch(target.Id)) Calculations++;
                    Invoke(new EstimateCalculationPlugin(), message, target, pre);
                }
                else if (target.LogicalName == ExportRequestPlugin.Table)
                {
                    Invoke(new ExportLockPlugin(), message, target);
                }
                else
                {
                    if (exportEnabled) Invoke(new ExportLockPlugin(), message, target);
                    Invoke(new ChildLockPlugin(), message, target, pre);
                    IPlugin guard = target.LogicalName == Names.EstimateEquipment.Entity
                        ? (IPlugin)new EstimateEquipmentSnapshotPlugin() : target.LogicalName == Names.EstimatePackage.Entity
                        ? new EstimatePackageSnapshotPlugin() : (IPlugin)new EstimateCustomLineSnapshotPlugin();
                    Invoke(guard, message, target, pre);
                }
                var row = pre ?? new Entity(target.LogicalName, target.Id);
                foreach (var a in target.Attributes) row[a.Key] = a.Value;
                if (create) {
                    row["statecode"] = new OptionSetValue(0);
                    row["ownerid"] = new EntityReference("systemuser", UserId);
                    if (target.LogicalName == Names.Estimate.Entity) row["re_name"] = "0000000042";
                }
                row.RowVersion = (++version).ToString(); Rows[row.Id] = row;
                if (target.LogicalName != Names.Estimate.Entity && target.LogicalName != ExportRequestPlugin.Table)
                    Invoke(new ChildChangeTriggerPlugin(), message, target, pre);
                return row.Id;
            }

            bool IsBatch(Guid id) => requestTag == "RepairEstimator.DraftBatch:" + id.ToString("D");

            static Entity Select(Entity row, ColumnSet cols) {
                var copy = new Entity(row.LogicalName, row.Id) { RowVersion = row.RowVersion };
                foreach (var a in row.Attributes)
                    if (cols.AllColumns || cols.Columns.Contains(a.Key)) copy[a.Key] = a.Value;
                return copy;
            }
            EntityCollection Query(QueryExpression q) {
                var rows = Rows.Values.Where(e => e.LogicalName == q.EntityName && Matches(e, q.Criteria));
                if (q.TopCount.HasValue) rows = rows.Take(q.TopCount.Value);
                return new EntityCollection(rows.Select(e => Select(e, q.ColumnSet)).ToList());
            }
            static object Scalar(object value) => value is EntityReference r ? (object)r.Id :
                value is OptionSetValue o ? o.Value : value;
            static bool Matches(Entity row, FilterExpression f) {
                var values = f.Conditions.Select(c => {
                    row.Attributes.TryGetValue(c.AttributeName, out var value); value = Scalar(value);
                    if (c.Operator == ConditionOperator.Null) return value == null;
                    if (c.Operator == ConditionOperator.NotNull) return value != null;
                    if (c.Operator == ConditionOperator.Equal) return Equals(value, Scalar(c.Values[0]));
                    if (value == null) return false;
                    var comparison = ((IComparable)value).CompareTo(c.Values[0]);
                    return c.Operator == ConditionOperator.LessEqual ? comparison <= 0 : comparison >= 0;
                }).Concat(f.Filters.Select(child => Matches(row, child)));
                return f.FilterOperator == LogicalOperator.And ? values.All(v => v) : values.Any(v => v);
            }
            public Entity Add(string table, params (string key, object value)[] values) {
                var row = new Entity(table, Guid.NewGuid()) { ["statecode"] = new OptionSetValue(0),
                    [Names.EffectiveFrom] = DateTime.UtcNow.AddDays(-1) };
                foreach (var value in values) row[value.key] = value.value;
                Rows[row.Id] = row; return row;
            }
            void Fixed(Guid id, string table, params (string key, object value)[] values) {
                var row = Add(table, values); Rows.Remove(row.Id); row.Id = id; Rows[id] = row;
            }
            public void RemoveTable(string table) {
                foreach (var id in Rows.Values.Where(e => e.LogicalName == table).Select(e => e.Id).ToList()) Rows.Remove(id);
            }
            void Seed() {
                var group = Guid.NewGuid();
                Fixed(BranchId, Names.Branch.Entity, ("re_branchnumber", "SYNTHETIC"),
                    ("re_country", new EntityReference("re_country", CountryId)),
                    ("re_currency", new EntityReference("transactioncurrency", CurrencyId)),
                    ("re_market", new OptionSetValue(126110000)), ("re_margingroup", new EntityReference("re_margingroup", group)));
                Fixed(StateId, Names.StateProvince.Entity, ("re_country", new EntityReference("re_country", CountryId)));
                Fixed(TypeId, Names.EquipmentType.Entity);
                Fixed(JobTypeId, Names.JobType.Entity);
                Fixed(PackageId, Names.RepairPackage.Entity, ("re_packagenumber", "P1"), ("re_packagenameen", "Package"),
                    ("re_proposalscopeen", "Scope"), ("re_mechanichours", 2m), ("re_materialmisctaxcost", new Money(100m)),
                    ("re_currency", new EntityReference("transactioncurrency", CurrencyId)));
                Fixed(EquipmentId, Names.Equipment.Entity, ("re_equipment", "E1"), ("re_branch", new EntityReference("re_branch", BranchId)),
                    ("re_functionallocation", "SITE-A"), ("re_oem", "OTIS"), ("re_equipmentage", 10), ("re_soldtonumber", "CUSTOMER"));
                Add(Names.LaborRate.Entity, ("re_branch", new EntityReference("re_branch", BranchId)),
                    ("re_laborrole", new OptionSetValue(126110000)), ("re_timecategory", new OptionSetValue(126110000)), ("re_hourlycost", 100m));
                foreach (var pair in new[] { (ParamCode.MedianQrMargin, .5m), (ParamCode.QqThreshold, 5000m),
                    (ParamCode.AgeThreshold, 15m), (ParamCode.MaterialMarginFloor, .65m),
                    (ParamCode.ApprovalDistrict, 150000m), (ParamCode.ApprovalRegional, 250000m),
                    (ParamCode.DownPaymentThreshold, 5000m) })
                    Add(Names.PricingParameter.Entity, ("re_name", pair.Item1), ("re_decimalvalue", pair.Item2));
                foreach (var band in new[] { 126110000, 126110001, 126110002 })
                    Add(Names.MarginRule.Entity, ("re_margingroup", new EntityReference("re_margingroup", group)),
                        ("re_quotetype", new OptionSetValue(126110000)), ("re_equipmentband", new OptionSetValue(band)),
                        ("re_customerband", new OptionSetValue(126110001)), ("re_targetcm2", .5m));
                Add(Names.JobSizeBand.Entity, ("re_quotetype", new OptionSetValue(126110001)),
                    ("re_minimumamount", new Money(0)), ("re_complexityband", new OptionSetValue(126110000)));
                foreach (var type in new[] { 126110000, 126110001, 126110002, 126110003 })
                    foreach (var b1 in new[] { 126110000, 126110001, 126110002 })
                        foreach (var b2 in new[] { 126110000, 126110001, 126110002 })
                            Add(Names.BandMatrix.Entity, ("re_matrixtype", new OptionSetValue(type)),
                                ("re_input1band", new OptionSetValue(b1)), ("re_input2band", new OptionSetValue(b2)),
                                ("re_resultband", new OptionSetValue(126110001)));
                Add(Names.RedundancyBand.Entity, ("re_minimumequipment", 1), ("re_redundancyband", new OptionSetValue(126110000)));
            }
            public string DraftJson(string rowVersion = null) {
                if (!Rows.ContainsKey(AccountId))
                    Fixed(AccountId, "account", ("re_salesforceaccountid", "integration-fixture-account"),
                        ("re_salesorganizations", "MKOF"), ("accountnumber", "00001"), ("name", "Fixture Account"));
                return "{\"mode\":\"save\",\"id\":\"" + EstimateId + "\",\"version\":" +
                    (rowVersion == null ? "null" : "\"" + rowVersion + "\"") +
                    ",\"title\":\"Draft\",\"building\":\"Building\",\"customer\":\"Customer\",\"email\":\"customer@example.invalid\",\"accountId\":\"" +
                    AccountId + "\",\"branchId\":\"" +
                    BranchId + "\",\"stateId\":\"" + StateId + "\",\"equipmentTypeId\":\"" + TypeId +
                    "\",\"jobTypeId\":\"" + JobTypeId + "\",\"market\":126110000,\"fields\":[{\"key\":\"re_proposallanguage\",\"value\":\"126110000\"}," +
                    "{\"key\":\"re_timecategory\",\"value\":\"126110000\"},{\"key\":\"re_leadsource\",\"value\":\"126110000\"}," +
                    "{\"key\":\"re_leadcontactname\",\"value\":\"Repair Requestor\"}," +
                    "{\"key\":\"re_leadsourceemail\",\"value\":\"requestor@example.invalid\"}," +
                    "{\"key\":\"re_usetax\",\"value\":\"0\"}," +
                    "{\"key\":\"re_freight\",\"value\":\"0\"}],\"equipment\":[{\"number\":\"E1\",\"matched\":" +
                    (UseMatchedEquipment ? "true,\"id\":\"" + EquipmentId + "\"" : "false") +
                    "}],\"packages\":[{\"id\":\"" + PackageId + "\"}]}";
            }
            static string[] DraftLabelsFor(string set) {
                switch (set) {
                    case "re_yesno": case "re_papertype": return LabelsFor(set);
                    case "re_yesnounknowchoice": return new[] { "Yes", "No", "Unknown" };
                    case "re_competingbidstatus": return new[] { "None", "Known", "Suspected", "Unknown" };
                    case "re_billingplan": return new[] { "50% / 50%", "60% / 40%", "Final 100%", "Other: See Notes" };
                    case "re_workcenterrequestchoice": return new[] { "Route", "Repair" };
                    case "re_proposallanguagechoice": return new[] { "English", "French" };
                    case "re_timecateogry": return new[] { "Straight Time", "Double Time" };
                    case "re_re_leadsourcechoice": return new[] { "Sales Lead/Rep", "Supervisor", "Technician" };
                    default: throw new Exception("Unexpected draft choice query " + set);
                }
            }
            static string[] LabelsFor(string set) {
                switch (set) {
                    case "re_pricingband": return new[] { "High", "Medium", "Low" };
                    case "re_quotetype": case "re_quotetypechoice": return new[] { "QQ", "QR" };
                    case "re_laborrole": return new[] { "Mechanic" };
                    case "re_estimatepathchoice": return new[] { "Standard", "Custom" };
                    case "re_approvallevel": return new[] { "None", "District", "Regional" };
                    case "re_yesno": return new[] { "Yes", "No" };
                    case "re_papertype": return new[] { "Non KONE Paper", "Kone Paper", "NA" };
                    case "re_bandmatrixtype": return new[] { "Equipment", "Job Type", "Customer Base", "Customer Final" };
                    case "re_estimatestatuschoice": return new[] { "Draft", "Pending", "Submitted" };
                    default: throw new Exception("Unexpected metadata query " + set);
                }
            }
        }
    }
}
