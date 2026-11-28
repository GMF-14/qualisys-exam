using PortalProveedores.Domain.Services;

namespace PortalProveedores.UnitTests.Domain;

public class BatchNumberGeneratorTests
{
    private static readonly DateOnly Date = new(2026, 11, 28);

    [Theory]
    [InlineData(null, "0000")]
    [InlineData("", "0000")]
    [InlineData("   ", "0000")]
    [InlineData("A", "0000")]
    [InlineData("ABC", "0000")]
    [InlineData("ABCD", "ABCD")]
    [InlineData("ABCDE", "BCDE")]
    [InlineData("PROV2024AB12", "AB12")]
    [InlineData("  AB12  ", "AB12")]
    [InlineData("prov2024ab12", "ab12")]
    public void Generate_ResolvesTagSuffixAccordingToBusinessRule(string? tag, string expectedSuffix)
    {
        var batchNumber = BatchNumberGenerator.Generate("ALM01", Date, tag);

        Assert.Equal($"ALM01-20261128-{expectedSuffix}", batchNumber);
    }

    [Fact]
    public void Generate_TagWithExactlyFourCharacters_UsesWholeTag()
    {
        // La regla de "0000" aplica solo a TAG con MENOS de 4 caracteres: 4 exactos se usan completos.
        Assert.Equal("ALM02-20261128-9876", BatchNumberGenerator.Generate("ALM02", Date, "9876"));
    }

    [Fact]
    public void Generate_SingleDigitMonthAndDay_PadsDateWithZeros()
    {
        var batchNumber = BatchNumberGenerator.Generate("ALM03", new DateOnly(2026, 1, 5), "XY12");

        Assert.Equal("ALM03-20260105-XY12", batchNumber);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Generate_MissingWarehouseCode_Throws(string? whsCode)
    {
        Assert.ThrowsAny<ArgumentException>(() => BatchNumberGenerator.Generate(whsCode!, Date, "ABCD"));
    }
}
