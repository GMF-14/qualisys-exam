using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using PortalProveedores.Application.Common.Time;

namespace PortalProveedores.UnitTests.Application;

public class BusinessClockTests
{
    private static BusinessClock CreateClock(DateTimeOffset utcNow) =>
        new(new FakeTimeProvider(utcNow),
            Options.Create(new BusinessTimeOptions { TimeZoneId = "America/Hermosillo" }));

    [Fact]
    public void BusinessToday_UtcAlreadyNextDay_ReturnsHermosilloDate()
    {
        // 05:30 UTC del 29 son las 22:30 del 28 en Hermosillo (UTC-7): el lote debe llevar el día 28.
        var clock = CreateClock(new DateTimeOffset(2026, 11, 29, 5, 30, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 11, 28), clock.BusinessToday);
    }

    [Fact]
    public void BusinessToday_AfterLocalMidnight_ReturnsSameDayAsUtc()
    {
        var clock = CreateClock(new DateTimeOffset(2026, 11, 29, 7, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 11, 29), clock.BusinessToday);
    }

    [Fact]
    public void UtcNow_ReturnsUtcKind()
    {
        var instant = new DateTimeOffset(2026, 11, 28, 18, 0, 0, TimeSpan.Zero);
        var clock = CreateClock(instant);

        Assert.Equal(DateTimeKind.Utc, clock.UtcNow.Kind);
        Assert.Equal(instant.UtcDateTime, clock.UtcNow);
    }
}
