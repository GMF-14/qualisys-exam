using PortalProveedores.Application.StockEntries;

namespace PortalProveedores.UnitTests.Application.Validators;

public class CreateStockEntryRequestValidatorTests
{
    private readonly CreateStockEntryRequestValidator _validator = new();

    private static CreateStockEntryRequest Valid() => new("ART-001", "ALM01", 10m, "PROV2024AB12");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("AB12")]
    [InlineData("  AB12  ")]
    [InlineData("abc123XYZ")]
    public void Validate_AcceptedTags_AreValid(string? tag)
    {
        Assert.True(_validator.Validate(Valid() with { Tag = tag }).IsValid);
    }

    [Theory]
    [InlineData("AB-12")]
    [InlineData("AB 12")]
    [InlineData("AB_12")]
    [InlineData("ÁB12")]
    public void Validate_NonAlphanumericTag_Fails(string tag)
    {
        AssertFailsOn(Valid() with { Tag = tag }, nameof(CreateStockEntryRequest.Tag));
    }

    [Fact]
    public void Validate_TagAtMaxLength_IsValid()
    {
        Assert.True(_validator.Validate(Valid() with { Tag = new string('A', 50) }).IsValid);
    }

    [Fact]
    public void Validate_TagOverMaxLength_Fails()
    {
        AssertFailsOn(Valid() with { Tag = new string('A', 51) }, nameof(CreateStockEntryRequest.Tag));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_NonPositiveOrMissingQuantity_Fails(int? quantity)
    {
        AssertFailsOn(Valid() with { Quantity = quantity }, nameof(CreateStockEntryRequest.Quantity));
    }

    [Fact]
    public void Validate_QuantityWithMoreThanFourDecimals_Fails()
    {
        AssertFailsOn(Valid() with { Quantity = 0.00001m }, nameof(CreateStockEntryRequest.Quantity));
    }

    [Fact]
    public void Validate_MissingCodes_Fail()
    {
        var result = _validator.Validate(Valid() with { ItemCode = "", WhsCode = null });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateStockEntryRequest.ItemCode));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateStockEntryRequest.WhsCode));
    }

    private void AssertFailsOn(CreateStockEntryRequest request, string propertyName)
    {
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == propertyName);
    }
}
