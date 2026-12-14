using System;
using System.Linq;
using RepairEstimator.Plugins.Pricing;
using Xunit;

namespace RepairEstimator.Tests
{
    public class PricingEngineTests
    {
        private static readonly Guid RuleQq = Guid.NewGuid();
        private static readonly Guid RuleQr = Guid.NewGuid();
        private static readonly Guid SizeSmall = Guid.NewGuid();
        private static readonly Guid SizeMid = Guid.NewGuid();

        /// <summary>Package: 8 h + $108.3648 material, 1 unit, $170.95/h, 5% tax, 14% freight.
        /// Cost = 8 x 170.95 + 108.3648 x 1.19 = 1496.55.</summary>
        private static EstimateInput Baseline()
        {
            var i = new EstimateInput
            {
                EquipmentLineCount = 1,
                PrimaryEquipmentFound = true,
                PrimaryOem = "OTIS",
                PrimaryEquipmentAge = 10,
                RedundancyCount = 1,
                VerticalBand = Band.Medium,
                NationalAccount = "No",
                JobTypeRating = Band.Low,
                MechanicLaborRate = 170.95m,
                UseTaxPct = 0.05m,
                FreightPct = 0.14m,
                SellPrice = 0m,
                Emergency = "No",
                CustomerBudgeted = "No",
                PaperType = "KONE",
                CompetingBids = "No"
            };
            i.Packages.Add(new PackageInput { MechanicHoursPerUnit = 8m, MaterialCostPerUnit = 108.3648m });

            i.Parameters.Set(ParamCode.MedianQrMargin, 0.53m, null);
            i.Parameters.Set(ParamCode.QqThreshold, 5000m, null);
            i.Parameters.Set(ParamCode.AgeThreshold, 15m, null);
            i.Parameters.Set(ParamCode.MaterialMarginFloor, 0.65m, null);
            i.Parameters.Set(ParamCode.KoneSparesTax, 0.05m, null);
            i.Parameters.Set(ParamCode.KoneSparesFreight, 0.10m, null);
            i.Parameters.Set(ParamCode.KoneSparesMarkup, 0.10m, null);
            i.Parameters.Set(ParamCode.DownPaymentThreshold, 5000m, null);
            i.Parameters.Set(ParamCode.ApprovalDistrict, 150000m, null);
            i.Parameters.Set(ParamCode.ApprovalRegional, 250000m, null);
            i.Parameters.Set(ParamCode.OemDefaultBand, null, "Low");

            i.JobSizeBands.Add(new JobSizeBandRule { Id = SizeSmall, QuoteType = QuoteType.QR, Minimum = null, Maximum = 5000m, ComplexityBand = Band.High });
            i.JobSizeBands.Add(new JobSizeBandRule { Id = SizeMid, QuoteType = QuoteType.QR, Minimum = 5000m, Maximum = 10000m, ComplexityBand = Band.High });
            i.JobSizeBands.Add(new JobSizeBandRule { QuoteType = QuoteType.QR, Minimum = 10000m, Maximum = null, ComplexityBand = Band.Low });

            i.OemBandRules.Add(new OemBandRule { Keyword = "KONE", Band = Band.High });
            i.OemBandRules.Add(new OemBandRule { Keyword = "MONTGOMERY", Band = Band.High });

            i.RedundancyBands.Add(new RedundancyBandRule { MinimumEquipment = 1, MaximumEquipment = 1, Band = Band.High });
            i.RedundancyBands.Add(new RedundancyBandRule { MinimumEquipment = 2, MaximumEquipment = 2, Band = Band.Medium });
            i.RedundancyBands.Add(new RedundancyBandRule { MinimumEquipment = 3, MaximumEquipment = null, Band = Band.Low });

            i.BandMatrix.Add(new BandMatrixRule { MatrixType = MatrixType.Equipment, Input1 = Band.Low, Input2 = Band.Low, Result = Band.Medium });
            i.BandMatrix.Add(new BandMatrixRule { MatrixType = MatrixType.CustomerBase, Input1 = Band.Medium, Input2 = Band.High, Result = Band.High });
            i.BandMatrix.Add(new BandMatrixRule { MatrixType = MatrixType.CustomerFinal, Input1 = Band.High, Input2 = Band.High, Result = Band.Medium });
            i.BandMatrix.Add(new BandMatrixRule { MatrixType = MatrixType.JobType, Input1 = Band.Low, Input2 = Band.High, Result = Band.Medium });

            i.MarginRules.Add(new MarginRuleRow { Id = RuleQq, QuoteType = QuoteType.QQ, EquipmentBand = Band.Medium, CustomerBand = Band.Medium, TargetCm2 = 0.62m });
            i.MarginRules.Add(new MarginRuleRow { Id = RuleQr, QuoteType = QuoteType.QR, EquipmentBand = Band.Medium, CustomerBand = Band.Medium, JobTypeBand = Band.Medium, TargetCm2 = 0.55m });

            i.SituationalRules.Add(new SituationalRule { Type = "Emergency", InputValue = "Yes", Adjustment = 0.02m, IsApplied = true });
            i.SituationalRules.Add(new SituationalRule { Type = "Competing Bids", InputValue = "Yes", Adjustment = -0.03m, IsApplied = true, RequiresPaperType = "Non-KONE" });

            i.IncentiveRates.Add(new IncentiveRule { MinimumCmii = 0m, AmPayout = 0m, BdPayout = 0m });
            i.IncentiveRates.Add(new IncentiveRule { MinimumCmii = 0.60m, AmPayout = 0.028m, BdPayout = 0.0181m });
            i.IncentiveRates.Add(new IncentiveRule { MinimumCmii = 0.65m, AmPayout = 0.033m, BdPayout = 0.0215m });
            return i;
        }

        [Fact]
        public void PackageSubsetsScaleIndependentlyAndPreserveLegacyDefaults()
        {
            var input = Baseline();
            input.EquipmentLineCount = 5;
            input.MechanicLaborRate = 100m;
            input.Packages.Clear();
            foreach (var quantity in new int?[] { 4, 3, null })
                input.Packages.Add(new PackageInput { EquipmentQuantity = quantity, MechanicHoursPerUnit = 1m, MaterialCostPerUnit = 100m });
            var result = PricingEngine.Calculate(input);
            Assert.Equal(5, result.NumberOfEquipment);
            Assert.Equal(12m, result.PackageLaborHours);
            Assert.Equal(1200m, result.PackageMaterialCost);
            Assert.Equal(2628m, result.TotalTrueCost);
            input.AdditionalEquipmentCount = 2;
            result = PricingEngine.Calculate(input);
            Assert.Equal(14m, result.PackageLaborHours);
            foreach (var invalid in new[] { 0, -1, 6 })
            {
                input.Packages[0].EquipmentQuantity = invalid;
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            }

        }

        [Fact]
        public void PackageSubsetControlsKoneSellingContributionAndStatedRateMargin()
        {
            var input = Baseline();
            input.EquipmentLineCount = 5;
            input.IsCustomPath = true;
            input.MechanicLaborRate = 100m;
            input.StatedLaborRate = 200m;
            input.FixedTargetCmii = .5m;
            input.Packages.Clear();
            input.Packages.Add(new PackageInput {
                IsCustom = true, EquipmentQuantity = 3, PackagePricedKone = true,
                MechanicHoursPerUnit = 2m, MaterialBeforeMarkup = 100m, MaterialCostPerUnit = 200m
            });
            var result = PricingEngine.Calculate(input);
            Assert.Equal(6m, result.PackageLaborHours);
            Assert.Equal(900m, result.TotalTrueCost);
            Assert.Equal(300m, result.KoneMaterialCost);
            Assert.Equal(600m, result.SuggestedPriceWithKoneMaterial.Value -
                decimal.Round(600m / (1m - result.RecommendedCmii.Value), 2, MidpointRounding.AwayFromZero));
            Assert.Equal((1200m + 300m / .35m - 900m) / (1200m + 300m / .35m), result.StatedRateMargin.Value);
        }

        [Fact]
        public void Package_kone_is_counted_once_per_equipment_without_additional_markup_tax_or_freight()
        {
            var input = Baseline();
            input.Packages.Clear();
            input.Packages.Add(new PackageInput { IsCustom = true, PackagePricedKone = true,
                MaterialBeforeMarkup = 617.45m, MaterialCostPerUnit = 849.77m, MechanicHoursPerUnit = 1m });
            input.IsCustomPath = true;
            input.EquipmentLineCount = 2;
            input.MechanicLaborRate = 100m;
            input.FixedTargetCmii = 0.5m;
            input.FreightPct = 0.10m;
            input.LaborLines.Add(new LaborLineInput { Hours = 1, Rate = 50 });
            foreach (var quantity in new[] { 1m, 99m })
                input.MaterialLines.Add(new MaterialLineInput { IsPackageReference = true, IsKone = true,
                    Quantity = quantity, UnitCost = 0 });
            input.MaterialLines.Add(new MaterialLineInput { IsKone = false, Quantity = 1, UnitCost = 10,
                TaxApplicable = true, FreightApplicable = true });
            var result = PricingEngine.Calculate(input);
            Assert.Equal(1234.90m, result.PackageMaterialCost);
            Assert.Equal(1234.90m, result.KoneMaterialCost);
            Assert.Equal(10m, result.CustomMaterialCost);
            Assert.Equal(0.50m, result.UseTaxAmount);
            Assert.Equal(1m, result.FreightAmount);
            Assert.Equal(1496.40m, result.TotalTrueCost);
            var nonKoneCost = 10m * 1.15m;
            var nonKoneSelling = nonKoneCost / (1m - Math.Max(
                input.Parameters.Get(ParamCode.MaterialMarginFloor), result.RecommendedCmii.Value));
            Assert.Equal(Math.Round((result.TotalTrueCost - result.KoneMaterialCost - nonKoneCost) /
                (1m - result.RecommendedCmii.Value) + nonKoneSelling + 849.77m * 2m,
                2, MidpointRounding.AwayFromZero), result.SuggestedPriceWithKoneMaterial);
            input.Parameters.Set(ParamCode.KoneSparesMarkup, 1m, null);
            input.Parameters.Set(ParamCode.KoneSparesTax, 1m, null);
            input.Parameters.Set(ParamCode.KoneSparesFreight, 1m, null);
            Assert.Equal(2232.40m, PricingEngine.Calculate(input).SuggestedPriceWithKoneMaterial);
        }

        [Fact]
        public void Package_kone_rejects_missing_cost_and_mixed_legacy_or_catalog_pricing()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            var package = new PackageInput { IsCustom = true, PackagePricedKone = true, MaterialCostPerUnit = 10 };
            input.Packages.Add(package);
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            package.MaterialBeforeMarkup = -1;
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            package.MaterialBeforeMarkup = 0;
            PricingEngine.Calculate(input);
            input.KoneSparesSalesPrice = 10;
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            input.KoneSparesSalesPrice = 0;
            input.MaterialLines.Add(new MaterialLineInput { IsKone = true, UnitSellingPrice = 10, MarkupPercent = 0 });
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            input.MaterialLines.Clear();
            input.MaterialLines.Add(new MaterialLineInput { Vendor = "KONE", Quantity = 1, UnitCost = 10 });
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
        }

        [Fact]
        public void Package_kone_stated_rate_margin_uses_before_markup_cost_without_second_tax_or_freight()
        {
            var input = Baseline();
            input.Packages.Clear();
            input.Packages.Add(new PackageInput { IsCustom = true, PackagePricedKone = true,
                MaterialBeforeMarkup = 100m, MaterialCostPerUnit = 200m, MechanicHoursPerUnit = 1m });
            input.IsCustomPath = true;
            input.MechanicLaborRate = 100m;
            input.StatedLaborRate = 200m;
            var sell = 200m + 100m / .35m;
            Assert.Equal((sell - 200m) / sell, PricingEngine.Calculate(input).StatedRateMargin);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10)]
        [InlineData(100)]
        public void Itemized_kone_markup_applies_to_selling_only_and_overrides_text_classification(int markup)
        {
            var input = Baseline();
            input.IsCustomPath = true;
            input.MaterialLines.Add(new MaterialLineInput { Quantity = 2, UnitCost = 7.73178m,
                IsKone = true, UnitSellingPrice = 40.376m, MarkupPercent = markup, TaxApplicable = true, FreightApplicable = true });
            input.MaterialLines.Add(new MaterialLineInput { Quantity = 1, UnitCost = 10,
                IsKone = false, Vendor = "KONE", PartNumber = "KM123", TaxApplicable = true, FreightApplicable = true });
            var original = PricingEngine.Calculate(input);
            Assert.Equal(18.40m, original.KoneMaterialCost);
            Assert.Equal(25.46m, original.CustomMaterialCost);
            var nonKoneCost = Math.Round(10m * (1m + input.UseTaxPct + input.FreightPct), 2);
            var nonKoneSelling = nonKoneCost / (1m - Math.Max(
                input.Parameters.Get(ParamCode.MaterialMarginFloor), original.RecommendedCmii.Value));
            var expected = Math.Round((original.TotalTrueCost - original.KoneMaterialCost - nonKoneCost) /
                (1m - original.RecommendedCmii.Value) + 2m * 40.376m *
                (1m + input.UseTaxPct + input.FreightPct + markup / 100m) + nonKoneSelling,
                2, MidpointRounding.AwayFromZero);
            Assert.Equal(expected, original.SuggestedPriceWithKoneMaterial);
            input.MaterialLines[0].MarkupPercent = 100;
            var changed = PricingEngine.Calculate(input);
            Assert.Equal(original.TotalTrueCost, changed.TotalTrueCost);
            Assert.True(changed.SuggestedPriceWithKoneMaterial >= original.SuggestedPriceWithKoneMaterial);
            input.MaterialLines[0].MarkupPercent = 101;
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            input.MaterialLines[0].MarkupPercent = 10;
            input.KoneSparesSalesPrice = 100;
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            input.KoneSparesSalesPrice = 0;
            input.MaterialLines.Add(new MaterialLineInput { Vendor = "KONE", Quantity = 1, UnitCost = 1 });
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
        }

        [Fact]
        public void Non_kone_material_is_repriced_at_the_material_margin_floor()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            var part = new MaterialLineInput { IsKone = false, UsesCatalogSellingPrice = true,
                Quantity = 2, UnitCost = 10, UnitSellingPrice = 30,
                TaxApplicable = true, FreightApplicable = true };
            input.MaterialLines.Add(part);
            var original = PricingEngine.Calculate(input);
            var factor = 1m + input.UseTaxPct + input.FreightPct;
            var nonKoneCost = Math.Round(20m * factor, 2);
            var nonKoneMargin = Math.Max(input.Parameters.Get(ParamCode.MaterialMarginFloor),
                original.RecommendedCmii.Value);
            var expected = Math.Round((original.TotalTrueCost - nonKoneCost) /
                (1m - original.RecommendedCmii.Value) + nonKoneCost / (1m - nonKoneMargin),
                2, MidpointRounding.AwayFromZero);
            Assert.Equal(expected, original.SuggestedPrice);
            part.UnitSellingPrice = 40m;
            var changed = PricingEngine.Calculate(input);
            Assert.Equal(original.TotalTrueCost, changed.TotalTrueCost);
            Assert.Equal(expected, changed.SuggestedPrice);
            part.HasSellingPriceOverride = true;
            var explicitPrice = PricingEngine.Calculate(input);
            Assert.Equal(Math.Round((explicitPrice.TotalTrueCost - nonKoneCost) /
                (1m - explicitPrice.RecommendedCmii.Value) + 2m * 40m * factor,
                2, MidpointRounding.AwayFromZero), explicitPrice.SuggestedPrice);
            part.HasSellingPriceOverride = false;
            input.MaterialLines.Add(new MaterialLineInput { IsKone = true, Quantity = 3,
                UnitCost = 5, UnitSellingPrice = 50, MarkupPercent = 10 });
            var mixed = PricingEngine.Calculate(input);
            Assert.Equal(Math.Round((mixed.TotalTrueCost - mixed.KoneMaterialCost - nonKoneCost) /
                (1m - mixed.RecommendedCmii.Value) + nonKoneCost / (1m - nonKoneMargin)
                + 150m * 1.10m,
                2, MidpointRounding.AwayFromZero), mixed.SuggestedPriceWithKoneMaterial);
            foreach (var invalid in new decimal?[] { null, 0m, -1m, 1000000001m })
            {
                part.UnitSellingPrice = invalid;
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
            }
        }

        [Fact]
        public void Mixed_non_kone_overrides_and_fallback_prices_respect_line_tax_and_freight()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            input.MaterialLines.Add(new MaterialLineInput { IsKone = false, Quantity = 2,
                UnitCost = 10, UnitSellingPrice = 30, HasSellingPriceOverride = true,
                TaxApplicable = true, FreightApplicable = true });
            input.MaterialLines.Add(new MaterialLineInput { IsKone = false, Quantity = 3,
                UnitCost = 5, TaxApplicable = true });
            input.MaterialLines.Add(new MaterialLineInput { IsKone = true, Quantity = 1,
                UnitCost = 8, UnitSellingPrice = 20, MarkupPercent = 10 });
            var result = PricingEngine.Calculate(input);
            var pricedCost = 20m * (1m + input.UseTaxPct + input.FreightPct);
            var fallbackCost = 15m * (1m + input.UseTaxPct);
            var nonKoneCost = Math.Round(pricedCost + fallbackCost, 2, MidpointRounding.AwayFromZero);
            var nonKoneSell = 60m * (1m + input.UseTaxPct + input.FreightPct) +
                Math.Round(fallbackCost, 2, MidpointRounding.AwayFromZero) /
                (1m - Math.Max(input.Parameters.Get(ParamCode.MaterialMarginFloor), result.RecommendedCmii.Value));
            Assert.Equal(Math.Round((result.TotalTrueCost - nonKoneCost) /
                (1m - result.RecommendedCmii.Value) + nonKoneSell, 2, MidpointRounding.AwayFromZero), result.SuggestedPrice);
            Assert.Equal(Math.Round((result.TotalTrueCost - result.KoneMaterialCost - nonKoneCost) /
                (1m - result.RecommendedCmii.Value) + nonKoneSell + 22m, 2, MidpointRounding.AwayFromZero),
                result.SuggestedPriceWithKoneMaterial);
        }

        [Fact]
        public void Missing_itemized_kone_selling_price_uses_regular_margin_formula()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            input.MaterialLines.Add(new MaterialLineInput {
                IsKone = true, Quantity = 2, UnitCost = 10, MarkupPercent = 10
            });
            var result = PricingEngine.Calculate(input);
            Assert.Equal(Math.Round(result.TotalTrueCost / (1m - result.RecommendedCmii.Value), 2,
                MidpointRounding.AwayFromZero), result.SuggestedPriceWithKoneMaterial.Value);
        }

        [Fact]
        public void Request_material_rates_apply_to_catalog_and_standard_package_costs()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            input.UseTaxPct = 0.03m;
            input.FreightPct = 0.12m;
            input.MaterialLines.Add(new MaterialLineInput { Quantity = 2, UnitCost = 10,
                IsKone = true, UnitSellingPrice = 20, MarkupPercent = 10,
                TaxApplicable = true, FreightApplicable = true });
            var result = PricingEngine.Calculate(input);
            Assert.Equal(1515.22m, result.TotalTrueCost);
            Assert.Equal(23m, result.KoneMaterialCost);
            Assert.Equal(3.85m, result.UseTaxAmount);
            Assert.Equal(15.40m, result.FreightAmount);
            Assert.Equal(Math.Round((result.TotalTrueCost - 23m) / (1m - result.RecommendedCmii.Value)
                + 40m * 1.25m, 2, MidpointRounding.AwayFromZero), result.SuggestedPriceWithKoneMaterial);
        }

        [Fact]
        public void Negative_cmii_has_zero_incentives_without_discarding_valid_pricing()
        {
            var input = Baseline();
            input.SellPrice = 25m;
            var result = PricingEngine.Calculate(input);
            Assert.True(result.ActualCmii < 0m);
            Assert.Equal(0m, result.AmIncentive);
            Assert.Equal(0m, result.BdIncentive);
            Assert.NotNull(result.SuggestedPrice);
            Assert.Empty(result.Warnings);
            Assert.Contains("RE-101|MARGIN_COMMENT_REQUIRED", PricingEngine.Validate(input, result));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(1)]
        public void Missing_incentive_configuration_is_not_treated_as_valid_zero_payout(int costOffset)
        {
            var input = Baseline();
            input.SellPrice = 1496.55m + costOffset;
            input.IncentiveRates.Clear();
            var result = PricingEngine.Calculate(input);
            Assert.Contains("No Incentive Rate matched the actual CMII.", result.Warnings);
        }

        [Fact]
        public void Negative_cmii_requires_an_explicit_zero_payout_baseline()
        {
            var input = Baseline();
            input.SellPrice = 25m;
            input.IncentiveRates[0].AmPayout = 0.01m;
            var result = PricingEngine.Calculate(input);
            Assert.Contains("No Incentive Rate matched the actual CMII.", result.Warnings);
        }

        [Fact]
        public void Duplicate_matching_margin_rules_are_rejected()
        {
            var input = Baseline();
            input.MarginRules.Add(input.MarginRules[0]);
            Assert.Equal("MARGIN_RULE_AMBIGUOUS",
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input)).Key);
        }

        [Fact]
        public void Overlapping_job_size_bands_are_rejected()
        {
            var input = Baseline();
            input.JobSizeBands.Add(input.JobSizeBands[0]);
            Assert.Equal("JOB_SIZE_BAND_AMBIGUOUS",
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input)).Key);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Conflicting_matrix_rows_cannot_choose_a_margin_by_retrieval_order(bool reverse)
        {
            var input = Baseline();
            input.BandMatrix.Add(new BandMatrixRule {
                MatrixType = MatrixType.Equipment, Input1 = Band.Low, Input2 = Band.Low, Result = Band.High
            });
            if (reverse) input.BandMatrix.Reverse();
            Assert.Equal("BAND_MATRIX_AMBIGUOUS",
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input)).Key);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Overlapping_redundancy_bands_cannot_choose_a_margin_by_retrieval_order(bool reverse)
        {
            var input = Baseline();
            input.RedundancyBands.Add(new RedundancyBandRule {
                MinimumEquipment = 1, MaximumEquipment = 3, Band = Band.Low
            });
            if (reverse) input.RedundancyBands.Reverse();
            Assert.Equal("REDUNDANCY_BAND_AMBIGUOUS",
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input)).Key);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Duplicate_incentive_thresholds_cannot_choose_a_payout_by_retrieval_order(bool reverse)
        {
            var input = Baseline();
            input.SellPrice = 4000m;
            input.IncentiveRates.Add(new IncentiveRule {
                MinimumCmii = .60m, AmPayout = .5m, BdPayout = .4m
            });
            if (reverse) input.IncentiveRates.Reverse();
            Assert.Equal("INCENTIVE_RATE_AMBIGUOUS",
                Assert.Throws<PricingException>(() => PricingEngine.Calculate(input)).Key);
        }

        [Fact]
        public void Mixed_costs_reconcile_independently_with_subsets_exemptions_and_decimal_rounding()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            input.EquipmentLineCount = 3;
            input.MechanicLaborRate = 123.45m;
            input.UseTaxPct = .08m;
            input.FreightPct = .12m;
            input.AdditionalLaborHours = .25m;
            input.AdditionalMaterial = 12.34m;
            input.AdditionalMisc = 5.67m;
            input.Packages.Clear();
            input.Packages.Add(new PackageInput {
                EquipmentQuantity = 2, MechanicHoursPerUnit = 1.25m, MaterialCostPerUnit = 10.01m
            });
            input.Packages.Add(new PackageInput {
                IsCustom = true, EquipmentQuantity = 1, MechanicHoursPerUnit = .75m, MaterialCostPerUnit = 20.02m
            });
            input.LaborLines.Add(new LaborLineInput { Hours = .5m, Rate = 80m, Multiplier = 1.5m });
            input.MaterialLines.Add(new MaterialLineInput {
                IsKone = false, Quantity = 3, UnitCost = 2.25m, TaxApplicable = false, FreightApplicable = true
            });
            input.MaterialLines.Add(new MaterialLineInput {
                IsKone = false, Quantity = 2, UnitCost = 4.55m, TaxApplicable = true, FreightApplicable = false
            });
            var result = PricingEngine.Calculate(input);
            Assert.Equal(401.21m, result.PackageLaborCost);
            Assert.Equal(40.04m, result.PackageMaterialCost);
            Assert.Equal(449.26m, result.PackageEstimatedCost);
            Assert.Equal(30.86m, result.AdditionalLaborCost);
            Assert.Equal(60m, result.CustomLaborCost);
            Assert.Equal(5.37m, result.UseTaxAmount);
            Assert.Equal(7.78m, result.FreightAmount);
            Assert.Equal(129.86m, result.TotalAdditionalCost);
            Assert.Equal(579.12m, result.TotalTrueCost);
            input.FixedTargetCmii = .4m;
            input.SellPrice = 1000m;
            result = PricingEngine.Calculate(input);
            var nonKoneCost = Math.Round(3m * 2.25m * 1.12m + 2m * 4.55m * 1.08m, 2);
            var expectedSelling = Math.Round((result.TotalTrueCost - nonKoneCost) /
                (1m - result.RecommendedCmii.Value) + nonKoneCost /
                (1m - Math.Max(input.Parameters.Get(ParamCode.MaterialMarginFloor),
                    result.RecommendedCmii.Value)), 2, MidpointRounding.AwayFromZero);
            Assert.Equal(expectedSelling, result.SuggestedPrice);
            Assert.Equal(.4209m, result.ActualCmii);
            Assert.Equal(.4209m - Math.Round((result.SuggestedPrice.Value - result.TotalTrueCost) /
                result.SuggestedPrice.Value, 4, MidpointRounding.AwayFromZero), result.CmiiVariance);
        }

        [Fact]
        public void Variance_is_measured_against_suggested_price_margin_when_material_is_priced_near_cost()
        {
            var input = Baseline();
            input.IsCustomPath = true;
            input.FixedTargetCmii = .6321m;
            input.MaterialLines.Add(new MaterialLineInput {
                IsKone = false, Quantity = 1, UnitCost = 150000m, UnitSellingPrice = 150010m,
                HasSellingPriceOverride = true, TaxApplicable = false, FreightApplicable = false
            });
            input.SellPrice = 1m;
            var suggested = PricingEngine.Calculate(input).SuggestedPrice.Value;

            input.SellPrice = Math.Round(suggested * 1.1m, 2);
            var above = PricingEngine.Calculate(input);
            Assert.True(above.ActualCmii < above.RecommendedCmii);
            Assert.True(above.CmiiVariance > 0m);
            Assert.DoesNotContain(PricingEngine.Validate(input, above), e => e.StartsWith("RE-101"));

            input.SellPrice = Math.Round(suggested * .9m, 2);
            var below = PricingEngine.Calculate(input);
            Assert.True(below.CmiiVariance < 0m);
            Assert.Contains(PricingEngine.Validate(input, below), e => e.StartsWith("RE-101"));
        }

        [Fact]
        public void Selling_price_above_suggested_price_produces_positive_variance()
        {
            var input = Baseline();
            input.FixedTargetCmii = .6321m;
            input.SellPrice = 420000m;
            var result = PricingEngine.Calculate(input);
            Assert.True(result.SuggestedPrice < input.SellPrice);
            Assert.True(result.ActualCmii > result.RecommendedCmii);
            Assert.True(result.CmiiVariance > 0m);
            Assert.Equal(Math.Round((input.SellPrice - result.TotalTrueCost) / input.SellPrice, 4,
                MidpointRounding.AwayFromZero), result.ActualCmii);
            Assert.Equal(result.ActualCmii - Math.Round((result.SuggestedPrice.Value - result.TotalTrueCost) /
                result.SuggestedPrice.Value, 4, MidpointRounding.AwayFromZero), result.CmiiVariance);
        }

        [Fact]
        public void Standard_package_cost_includes_tax_and_freight_on_material()
        {
            var r = PricingEngine.Calculate(Baseline());

            Assert.Equal(1, r.NumberOfEquipment);
            Assert.Equal(1367.60m, r.PackageLaborCost);
            Assert.Equal(1496.55m, r.TotalTrueCost);
            Assert.Equal(5.42m, r.UseTaxAmount);
            Assert.Equal(15.17m, r.FreightAmount);
        }

        [Fact]
        public void Request_rates_change_all_eligible_package_and_additional_material_once()
        {
            var input = Baseline();
            input.AdditionalLaborHours = 2m;
            input.AdditionalMaterial = 100m;
            input.AdditionalMisc = 50m;
            var before = PricingEngine.Calculate(input);
            input.UseTaxPct = .08m;
            input.FreightPct = .20m;
            var after = PricingEngine.Calculate(input);
            Assert.Equal(before.PackageEstimatedCost + 9.76m, after.PackageEstimatedCost);
            Assert.Equal(before.PackageLaborCost, after.PackageLaborCost);
            Assert.Equal(before.AdditionalLaborCost, after.AdditionalLaborCost);
            Assert.Equal(before.TotalAdditionalCost + 13.50m, after.TotalAdditionalCost);
            Assert.Equal(before.TotalTrueCost + 23.26m, after.TotalTrueCost);
            Assert.Equal(before.UseTaxAmount + 7.75m, after.UseTaxAmount);
            Assert.Equal(before.FreightAmount + 15.50m, after.FreightAmount);
            input.UseTaxPct = 0m;
            input.FreightPct = 0m;
            var zero = PricingEngine.Calculate(input);
            Assert.Equal(before.PackageEstimatedCost - 20.59m, zero.PackageEstimatedCost);
            Assert.Equal(before.TotalAdditionalCost - 28.50m, zero.TotalAdditionalCost);
        }

        [Fact]
        public void Equipment_count_adds_comma_separated_additional_equipment_and_multiplies_package_costs()
        {
            var i = Baseline();
            i.EquipmentLineCount = 2;
            i.AdditionalEquipmentCount = 1;

            var r = PricingEngine.Calculate(i);

            Assert.Equal(3, r.NumberOfEquipment);
            Assert.Equal(24m, r.PackageLaborHours);
            Assert.Equal(4489.66m, r.TotalTrueCost);
        }

        [Fact]
        public void Equipment_count_never_drops_below_one()
        {
            var i = Baseline();
            i.EquipmentLineCount = 0;
            Assert.Equal(1, PricingEngine.Calculate(i).NumberOfEquipment);
        }

        [Fact]
        public void Small_job_is_a_quick_quote_and_uses_the_qq_margin_rule_without_job_type_band()
        {
            var r = PricingEngine.Calculate(Baseline());

            Assert.Equal(QuoteType.QQ, r.QuoteType);
            Assert.Equal(Band.Low, r.OemBand);
            Assert.Equal(Band.Low, r.EquipmentAgeBand);
            Assert.Equal(Band.Medium, r.EquipmentBand);
            Assert.Equal(Band.High, r.RedundancyBand);
            Assert.Equal(Band.Medium, r.CustomerBand);
            Assert.Equal(RuleQq, r.MarginRuleId);
            Assert.Equal(0.62m, r.RecommendedCmii);
            Assert.Equal(3938.29m, r.SuggestedPrice);
            Assert.Empty(r.Warnings);
        }

        [Fact]
        public void Large_job_is_a_QR_and_needs_the_job_type_band()
        {
            var i = Baseline();
            i.Packages[0].MechanicHoursPerUnit = 20m; // cost 3547.95, median 7548 -> $5,000-$10,000 band

            var r = PricingEngine.Calculate(i);

            Assert.Equal(QuoteType.QR, r.QuoteType);
            Assert.Equal(SizeMid, r.JobSizeBandId);
            Assert.Equal(Band.Medium, r.JobTypeBand);
            Assert.Equal(RuleQr, r.MarginRuleId);
            Assert.Equal(0.55m, r.RecommendedCmii);
        }

        [Fact]
        public void Kone_oem_old_unit_and_missing_equipment_raise_the_bands()
        {
            var i = Baseline();
            i.PrimaryOem = "KONE ELEVATOR";
            i.PrimaryEquipmentAge = 15;
            var r = PricingEngine.Calculate(i);
            Assert.Equal(Band.High, r.OemBand);
            Assert.Equal(Band.High, r.EquipmentAgeBand);

            i.PrimaryEquipmentFound = false;
            r = PricingEngine.Calculate(i);
            Assert.Equal(Band.High, r.EquipmentBand);
            Assert.Equal(Band.Medium, r.CustomerBand);
        }

        [Fact]
        public void Situational_adjustments_apply_and_competing_bids_require_non_kone_paper()
        {
            var i = Baseline();
            i.Emergency = "Yes";
            i.CompetingBids = "Yes";

            var kone = PricingEngine.Calculate(i);
            Assert.Equal(0.02m, kone.SituationalAdjustment);
            Assert.Equal(0.64m, kone.RecommendedCmii);

            i.PaperType = "Non-KONE";
            var nonKone = PricingEngine.Calculate(i);
            Assert.Equal(-0.01m, nonKone.SituationalAdjustment);
            Assert.Equal(0.61m, nonKone.RecommendedCmii);
        }

        [Fact]
        public void Actual_cmii_variance_and_incentives_come_from_sell_price()
        {
            var i = Baseline();
            i.SellPrice = 4000m;

            var r = PricingEngine.Calculate(i);

            Assert.Equal(0.6259m, r.ActualCmii);
            Assert.Equal(0.0059m, r.CmiiVariance);
            Assert.Equal(112m, r.AmIncentive);
            Assert.Equal(75m, r.BdIncentive);
            Assert.Equal(ApprovalLevel.None, r.ApprovalLevel);
        }

        [Theory]
        [InlineData(499, 15, 10)]
        [InlineData(500, 75, 75)]
        [InlineData(5000, 150, 100)]
        [InlineData(5001, 150, 100)]
        public void Incentive_minimum_applies_only_to_positive_payouts_in_inclusive_500_to_5000_range(
            int sell, int expectedAm, int expectedBd)
        {
            var i = Baseline();
            i.Packages[0].MechanicHoursPerUnit = 0m;
            i.Packages[0].MaterialCostPerUnit = 0m;
            i.SellPrice = sell;
            i.IncentiveRates.Clear();
            i.IncentiveRates.Add(new IncentiveRule {
                MinimumCmii = 0m, AmPayout = .03m, BdPayout = .02m
            });

            var r = PricingEngine.Calculate(i);

            Assert.Equal(expectedAm, r.AmIncentive);
            Assert.Equal(expectedBd, r.BdIncentive);
        }

        [Theory]
        [InlineData(149999, ApprovalLevel.None)]
        [InlineData(150000, ApprovalLevel.District)]
        [InlineData(249999, ApprovalLevel.District)]
        [InlineData(250000, ApprovalLevel.Regional)]
        public void Approval_level_follows_the_sell_price_thresholds(int sell, string expected)
        {
            var i = Baseline();
            i.SellPrice = sell;
            Assert.Equal(expected, PricingEngine.Calculate(i).ApprovalLevel);
        }

        [Fact]
        public void Stated_labor_rate_switches_recommended_cmii_to_the_stated_rate_margin()
        {
            var i = Baseline();
            i.StatedLaborRate = 220m;

            var r = PricingEngine.Calculate(i);

            // H = 8, M = 108.3648 x 1.19, Sell = 8 x 220 + M / (1 - max(0.65, 0.62)); margin = (Sell - Cost) / Sell
            decimal m = 108.3648m * 1.19m;
            decimal sell = 8m * 220m + m / (1m - 0.65m);
            decimal expected = (sell - (8m * 170.95m + m)) / sell;
            Assert.Equal(expected, r.StatedRateMargin.Value, 10);
            Assert.Equal(r.StatedRateMargin, r.RecommendedCmii);
        }

        [Fact]
        public void Stated_rate_cost_uses_saved_custom_labor_rates()
        {
            var i = Baseline();
            i.IsCustomPath = true;
            i.StatedLaborRate = 220m;
            i.LaborLines.Add(new LaborLineInput { Hours = 2m, Rate = 200m });

            var r = PricingEngine.Calculate(i);
            decimal material = 108.3648m * 1.19m;
            decimal sell = 10m * 220m + material / .35m;
            decimal expected = (sell - (8m * 170.95m + 2m * 200m + material)) / sell;

            Assert.Equal(expected, r.StatedRateMargin.Value, 10);
        }

        [Fact]
        public void Fixed_equipment_type_target_overrides_the_matrix_target()
        {
            var i = Baseline();
            i.FixedTargetCmii = 0.45m;
            Assert.Equal(0.45m, PricingEngine.Calculate(i).RecommendedCmii);
        }

        [Fact]
        public void Missing_margin_rule_leaves_pricing_empty_and_warns_instead_of_throwing()
        {
            var i = Baseline();
            i.MarginRules.Clear();

            var r = PricingEngine.Calculate(i);

            Assert.Null(r.RecommendedCmii);
            Assert.Null(r.SuggestedPrice);
            Assert.Contains(r.Warnings, w => w.Contains("Margin Rule"));
            Assert.Contains("RE-102|PRICING_NOT_AVAILABLE", PricingEngine.Validate(i, r));
        }

        [Fact]
        public void Missing_required_parameter_throws_a_coded_error()
        {
            var i = Baseline();
            i.Parameters = new ParameterSet();

            var ex = Assert.Throws<PricingException>(() => PricingEngine.Calculate(i));
            Assert.Equal("RE-110", ex.Code);
        }

        [Fact]
        public void Zero_request_rates_remove_tax_and_freight_from_standard_packages()
        {
            var i = Baseline();
            i.UseTaxPct = 0m;
            i.FreightPct = 0m;
            var r = PricingEngine.Calculate(i);
            Assert.Equal(1475.96m, r.PackageEstimatedCost);
            Assert.Equal(0m, r.UseTaxAmount);
            Assert.Equal(0m, r.FreightAmount);
        }

        [Fact]
        public void Request_rates_update_standard_and_custom_stated_margin_material()
        {
            var i = Baseline();
            i.StatedLaborRate = 220m;
            var standard = PricingEngine.Calculate(i);
            i.IsCustomPath = true;
            i.Packages.Add(new PackageInput { IsCustom = true });
            i.UseTaxPct = 0.08m;
            i.FreightPct = 0.20m;
            var mixed = PricingEngine.Calculate(i);
            Assert.NotEqual(standard.StatedRateMargin, mixed.StatedRateMargin);
            Assert.NotEqual(standard.PackageEstimatedCost, mixed.PackageEstimatedCost);
        }

        [Fact]
        public void Mixed_packages_use_one_request_level_material_rate_pair()
        {
            var i = Baseline();
            i.IsCustomPath = true;
            i.EquipmentLineCount = 2;
            i.UseTaxPct = 0.08m;
            i.FreightPct = 0.20m;
            i.Packages.Clear();
            i.Packages.Add(new PackageInput { MaterialCostPerUnit = 100m });
            i.Packages.Add(new PackageInput { IsCustom = true, MaterialCostPerUnit = 50m });
            i.MaterialLines.Add(new MaterialLineInput { Quantity = 1m, UnitCost = 25m, TaxApplicable = true, FreightApplicable = true });
            var r = PricingEngine.Calculate(i);
            Assert.Equal(384m, r.PackageEstimatedCost);
            Assert.Equal(26m, r.UseTaxAmount);
            Assert.Equal(65m, r.FreightAmount);
            Assert.Equal(416m, r.TotalTrueCost);
        }

        [Fact]
        public void Mixed_packages_scale_by_equipment_but_custom_lines_and_additions_count_once()
        {
            var i = Baseline();
            i.IsCustomPath = true;
            i.EquipmentLineCount = 2;
            i.MechanicLaborRate = 100m;
            i.Packages.Clear();
            i.Packages.Add(new PackageInput { MechanicHoursPerUnit = 3m, MaterialCostPerUnit = 200m });
            i.Packages.Add(new PackageInput { MechanicHoursPerUnit = 1m, MaterialCostPerUnit = 100m });
            i.Packages.Add(new PackageInput()); // CSTM/T&M templates have no predefined costs.
            i.AdditionalLaborHours = 2m;
            i.AdditionalMaterial = 50m;
            i.AdditionalMisc = 20m;
            i.LaborLines.Add(new LaborLineInput { Hours = 4m, Rate = 150m });
            i.MaterialLines.Add(new MaterialLineInput { Quantity = 2m, UnitCost = 25m, TaxApplicable = true, FreightApplicable = true });
            var r = PricingEngine.Calculate(i);
            Assert.Equal(8m, r.PackageLaborHours);
            Assert.Equal(1514m, r.PackageEstimatedCost); // 800 + 600 * 1.19
            Assert.Equal(600m, r.CustomLaborCost);
            Assert.Equal(50m, r.CustomMaterialCost);
            Assert.Equal(942.8m, r.TotalAdditionalCost); // 200 + 600 + (50 + 50 + 20) * 1.19
            Assert.Equal(2456.8m, r.TotalTrueCost);
            Assert.Equal(36m, r.UseTaxAmount);
            Assert.Equal(100.8m, r.FreightAmount);
        }

        [Fact]
        public void Many_packages_are_summed_without_truncation()
        {
            var i = Baseline();
            i.Packages.Clear();
            for (var n = 0; n < 125; n++)
                i.Packages.Add(new PackageInput { MechanicHoursPerUnit = 1m, MaterialCostPerUnit = 10m });
            i.EquipmentLineCount = 2;
            var r = PricingEngine.Calculate(i);
            Assert.Equal(250m, r.PackageLaborHours);
            Assert.Equal(2500m, r.PackageMaterialCost);
            Assert.Equal(45712.5m, r.TotalTrueCost);
        }

        [Fact]
        public void Invalid_custom_values_are_rejected()
        {
            var i = Baseline();
            i.IsCustomPath = true;
            i.MaterialLines.Add(new MaterialLineInput { Quantity = -1m });
            Assert.Equal("PRICING_INPUT_INVALID", Assert.Throws<PricingException>(() => PricingEngine.Calculate(i)).Key);
            i.MaterialLines.Clear();
            i.LaborLines.Add(new LaborLineInput { Hours = 1m, Rate = -1m });
            Assert.Equal("PRICING_INPUT_INVALID", Assert.Throws<PricingException>(() => PricingEngine.Calculate(i)).Key);
        }

        [Fact]
        public void Custom_path_costs_lines_and_splits_kone_material()
        {
            var i = Baseline();
            i.IsCustomPath = true;
            i.Packages.Clear();
            i.LaborLines.Add(new LaborLineInput { Hours = 10m });                           // default rate 170.95
            i.LaborLines.Add(new LaborLineInput { Hours = 2m, Rate = 200m, Multiplier = 2m }); // 800
            i.MaterialLines.Add(new MaterialLineInput { Quantity = 2m, UnitCost = 50m, TaxApplicable = true, FreightApplicable = true, Vendor = "Acme" });
            i.MaterialLines.Add(new MaterialLineInput { Quantity = 1m, UnitCost = 100m, TaxApplicable = false, FreightApplicable = false, Vendor = "KONE Spares" });
            i.KoneSparesSalesPrice = 150m;

            var r = PricingEngine.Calculate(i);

            Assert.Equal(2509.50m, r.CustomLaborCost);
            Assert.Equal(200m, r.CustomMaterialCost);
            Assert.Equal(100m, r.KoneMaterialCost);
            Assert.Equal(2509.50m + 119m + 100m, r.TotalTrueCost);
            Assert.NotNull(r.SuggestedPriceWithKoneMaterial);
            var nonKoneCost = 119m;
            var expectedSelling = Math.Round((r.TotalTrueCost - 100m - nonKoneCost) /
                (1m - r.RecommendedCmii.Value) + 150m * 1.25m + nonKoneCost /
                (1m - Math.Max(i.Parameters.Get(ParamCode.MaterialMarginFloor),
                    r.RecommendedCmii.Value)), 2, MidpointRounding.AwayFromZero);
            Assert.Equal(expectedSelling, r.SuggestedPriceWithKoneMaterial);
        }

        [Fact]
        public void Validation_requires_sell_price_comments_and_billing_plan()
        {
            var i = Baseline();
            var empty = PricingEngine.Calculate(i);
            Assert.Contains("RE-100|SELL_PRICE_REQUIRED", PricingEngine.Validate(i, empty));

            i.SellPrice = 3000m; // below the 0.62 recommendation
            var low = PricingEngine.Calculate(i);
            var errors = PricingEngine.Validate(i, low);
            Assert.Contains("RE-101|MARGIN_COMMENT_REQUIRED", errors);
            Assert.DoesNotContain("RE-103|BILLING_PLAN_REQUIRED", errors);

            i.MarginComments = "Contract rate cap";
            i.SellPrice = 6000m;
            var big = PricingEngine.Calculate(i);
            Assert.Contains("RE-103|BILLING_PLAN_REQUIRED", PricingEngine.Validate(i, big));

            i.BillingPlanSelected = true;
            Assert.DoesNotContain("RE-103|BILLING_PLAN_REQUIRED", PricingEngine.Validate(i, PricingEngine.Calculate(i)));
        }

        [Theory]
        [InlineData("Kone Paper", "KONE_PAPER", .03)]
        [InlineData("Customer Paper", "NON_KONE_PAPER", .02)]
        public void Live_paper_labels_match_imported_adjustment_codes(string paper, string code, double adjustment)
        {
            var input = Baseline();
            input.PaperType = paper;
            input.SituationalRules.Clear();
            input.SituationalRules.Add(new SituationalRule {
                Type = "Paper Type", InputValue = code, Adjustment = (decimal)adjustment, IsApplied = true
            });
            Assert.Equal((decimal)adjustment, PricingEngine.Calculate(input).SituationalAdjustment);
        }

        [Theory]
        [InlineData("Customer Paper", -.03)]
        [InlineData("Kone Paper", 0)]
        public void Known_competition_applies_only_to_customer_paper(string paper, double expected)
        {
            var input = Baseline();
            input.PaperType = paper;
            input.CompetingBids = "Known";
            input.SituationalRules.Clear();
            input.SituationalRules.Add(new SituationalRule {
                Type = "Competing Bids", InputValue = "KNOWN", RequiresPaperType = "Non-KONE Paper",
                Adjustment = -.03m, IsApplied = true
            });
            Assert.Equal((decimal)expected, PricingEngine.Calculate(input).SituationalAdjustment);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.1)]
        [InlineData(-.1)]
        public void Invalid_margins_cannot_produce_a_zero_suggested_price(double margin)
        {
            var input = Baseline();
            input.FixedTargetCmii = (decimal)margin;
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
        }

        [Fact]
        public void Material_floor_of_one_cannot_divide_by_zero()
        {
            var input = Baseline();
            input.StatedLaborRate = 220m;
            input.Parameters.Set(ParamCode.MaterialMarginFloor, 1m, null);
            Assert.Throws<PricingException>(() => PricingEngine.Calculate(input));
        }
    }
}
