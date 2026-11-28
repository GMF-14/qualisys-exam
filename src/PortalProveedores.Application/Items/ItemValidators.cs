using FluentValidation;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.Items;

/// <summary>Reglas compartidas por alta y modificación, para no duplicarlas.</summary>
internal static class ItemRules
{
    public static IRuleBuilderOptions<T, string?> ValidItemName<T>(this IRuleBuilder<T, string?> rule) =>
        rule.NotEmpty().WithMessage("El nombre del artículo es obligatorio.")
            .MaximumLength(Item.ItemNameMaxLength)
            .WithMessage($"El nombre del artículo no debe exceder {Item.ItemNameMaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string?> ValidDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Item.DescriptionMaxLength)
            .WithMessage($"La descripción no debe exceder {Item.DescriptionMaxLength} caracteres.");

    public static IRuleBuilderOptions<T, decimal?> ValidUnitPrice<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.NotNull().WithMessage("El precio unitario es obligatorio.")
            .GreaterThanOrEqualTo(0).WithMessage("El precio unitario no puede ser negativo.")
            .PrecisionScale(18, 4, ignoreTrailingZeros: true)
            .WithMessage("El precio unitario admite hasta 14 enteros y 4 decimales.");
}

public sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(x => x.ItemCode)
            .NotEmpty().WithMessage("El código del artículo es obligatorio.")
            .MaximumLength(Item.ItemCodeMaxLength)
            .WithMessage($"El código del artículo no debe exceder {Item.ItemCodeMaxLength} caracteres.")
            // Los espacios en los extremos producirían códigos que parecen iguales pero no lo son.
            .Must(code => code == code?.Trim())
            .WithMessage("El código del artículo no debe tener espacios al inicio ni al final.");

        RuleFor(x => x.ItemName).ValidItemName();
        RuleFor(x => x.Description).ValidDescription();
        RuleFor(x => x.UnitPrice).ValidUnitPrice();
    }
}

public sealed class UpdateItemRequestValidator : AbstractValidator<UpdateItemRequest>
{
    public UpdateItemRequestValidator()
    {
        RuleFor(x => x.ItemName).ValidItemName();
        RuleFor(x => x.Description).ValidDescription();
        RuleFor(x => x.UnitPrice).ValidUnitPrice();
    }
}
