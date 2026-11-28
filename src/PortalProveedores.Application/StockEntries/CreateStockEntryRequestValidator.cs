using FluentValidation;
using PortalProveedores.Domain.Entities;

namespace PortalProveedores.Application.StockEntries;

public sealed class CreateStockEntryRequestValidator : AbstractValidator<CreateStockEntryRequest>
{
    public CreateStockEntryRequestValidator()
    {
        RuleFor(x => x.ItemCode)
            .NotEmpty().WithMessage("El código del artículo es obligatorio.")
            .MaximumLength(Item.ItemCodeMaxLength)
            .WithMessage($"El código del artículo no debe exceder {Item.ItemCodeMaxLength} caracteres.");

        RuleFor(x => x.WhsCode)
            .NotEmpty().WithMessage("El código del almacén es obligatorio.")
            .MaximumLength(Warehouse.WhsCodeMaxLength)
            .WithMessage($"El código del almacén no debe exceder {Warehouse.WhsCodeMaxLength} caracteres.");

        RuleFor(x => x.Quantity)
            .NotNull().WithMessage("La cantidad es obligatoria.")
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.")
            .PrecisionScale(18, 4, ignoreTrailingZeros: true)
            .WithMessage("La cantidad admite hasta 14 enteros y 4 decimales.");

        // El enunciado define el TAG como "string alfanumérico". Se validan los caracteres
        // después de recortar espacios extremos, igual que lo hace el generador de lotes (A-02).
        RuleFor(x => x.Tag)
            .Must(tag => tag is null || tag.Trim().Length <= StockEntry.TagMaxLength)
            .WithMessage($"El TAG no debe exceder {StockEntry.TagMaxLength} caracteres.")
            .Must(tag => tag is null || tag.Trim().All(char.IsAsciiLetterOrDigit))
            .WithMessage("El TAG solo puede contener letras (A-Z, a-z) y números, sin espacios ni símbolos.");
    }
}
