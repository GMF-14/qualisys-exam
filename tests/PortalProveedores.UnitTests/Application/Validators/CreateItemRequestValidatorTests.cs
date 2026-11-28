using PortalProveedores.Application.Items;

namespace PortalProveedores.UnitTests.Application.Validators;

public class CreateItemRequestValidatorTests
{
    private readonly CreateItemRequestValidator _validator = new();

    private static CreateItemRequest Valid() => new("ART-001", "Tornillo", "Caja con 100 piezas", 10.5m);

    [Fact]
    public void Validate_ValidRequest_HasNoErrors()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Fact]
    public void Validate_ZeroPriceAndNoDescription_IsValid()
    {
        var result = _validator.Validate(Valid() with { UnitPrice = 0m, Description = null });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ART-001")]
    [InlineData("ART-001 ")]
    public void Validate_InvalidItemCode_Fails(string? itemCode)
    {
        AssertFailsOn(Valid() with { ItemCode = itemCode }, nameof(CreateItemRequest.ItemCode));
    }

    [Fact]
    public void Validate_ItemCodeTooLong_Fails()
    {
        AssertFailsOn(Valid() with { ItemCode = new string('A', 51) }, nameof(CreateItemRequest.ItemCode));
    }

    [Fact]
    public void Validate_ItemCodeAtMaxLength_IsValid()
    {
        Assert.True(_validator.Validate(Valid() with { ItemCode = new string('A', 50) }).IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingItemName_Fails(string? itemName)
    {
        AssertFailsOn(Valid() with { ItemName = itemName }, nameof(CreateItemRequest.ItemName));
    }

    [Fact]
    public void Validate_ItemNameAndDescriptionTooLong_Fail()
    {
        var result = _validator.Validate(Valid() with
        {
            ItemName = new string('N', 201),
            Description = new string('D', 1001),
        });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateItemRequest.ItemName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateItemRequest.Description));
    }

    [Fact]
    public void Validate_NullPrice_Fails()
    {
        AssertFailsOn(Valid() with { UnitPrice = null }, nameof(CreateItemRequest.UnitPrice));
    }

    [Fact]
    public void Validate_NegativePrice_Fails()
    {
        AssertFailsOn(Valid() with { UnitPrice = -0.01m }, nameof(CreateItemRequest.UnitPrice));
    }

    [Fact]
    public void Validate_PriceWithMoreThanFourDecimals_Fails()
    {
        // La columna es decimal(18,4): más decimales se truncarían en silencio al guardar.
        AssertFailsOn(Valid() with { UnitPrice = 1.12345m }, nameof(CreateItemRequest.UnitPrice));
    }

    private void AssertFailsOn(CreateItemRequest request, string propertyName)
    {
        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == propertyName);
    }
}
