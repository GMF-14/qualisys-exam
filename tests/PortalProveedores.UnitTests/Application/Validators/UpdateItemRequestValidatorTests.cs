using PortalProveedores.Application.Items;

namespace PortalProveedores.UnitTests.Application.Validators;

public class UpdateItemRequestValidatorTests
{
    private readonly UpdateItemRequestValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_HasNoErrors()
    {
        Assert.True(_validator.Validate(new UpdateItemRequest("Tornillo", 0m, null)).IsValid);
    }

    [Fact]
    public void Validate_MissingNameAndPrice_Fails()
    {
        var result = _validator.Validate(new UpdateItemRequest("", null, "Descripción"));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateItemRequest.ItemName));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateItemRequest.UnitPrice));
    }

    [Fact]
    public void Validate_NegativePrice_Fails()
    {
        var result = _validator.Validate(new UpdateItemRequest("Tornillo", -1m, null));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateItemRequest.UnitPrice));
    }
}
