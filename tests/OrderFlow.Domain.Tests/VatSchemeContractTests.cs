using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class VatSchemeContractTests
{
    public static TheoryData<VatScheme, decimal> ContractCases => new()
    {
        { new StandardVat(), 0m }, { new StandardVat(), 12.90m }, { new StandardVat(), 12_500m },
        { new ReducedVat(), 0m }, { new ReducedVat(), 12.90m }, { new ReducedVat(), 12_500m },
        { new ReverseChargeVat(), 0m }, { new ReverseChargeVat(), 12.90m }, { new ReverseChargeVat(), 12_500m },
        { new ExportVat(), 0m }, { new ExportVat(), 12.90m }, { new ExportVat(), 12_500m },
        { new AllowanceVat(), 0m }, { new AllowanceVat(), 12.90m }, { new AllowanceVat(), 12_500m },
    };

    public static TheoryData<decimal, decimal> AllowanceCases => new()
    {
        { 0m, 0m }, { 12.90m, 0m }, { 2500m, 100m }, { 10000m, 1600m }
    };

    [Theory]
    [MemberData(nameof(ContractCases))]
    public void Every_scheme_returns_vat_between_zero_and_taxable_amount(VatScheme scheme, decimal taxable)
    {
        var vat = scheme.VatFor(taxable);
        Assert.InRange(vat, 0m, taxable);
    }

    [Theory]
    [MemberData(nameof(AllowanceCases))]
    public void Allowance_scheme_taxes_only_amount_above_allowance(decimal taxable, decimal expected)
        => new AllowanceVat().VatFor(taxable).Should().Be(expected);

    [Fact]
    public void Reverse_charge_and_export_are_zero_rated()
    {
        new ReverseChargeVat().VatFor(123.45m).Should().Be(0m);
        new ExportVat().VatFor(123.45m).Should().Be(0m);
    }
}
