namespace Wolfgang.Extensions.DateTime.Tests.Unit.Globalization;


using System;
using System.Globalization;
using Xunit;

/// <summary>
/// The parameterless <c>FirstOfWeek()</c> / <c>EndOfWeek()</c> overloads read
/// <see cref="CultureInfo.CurrentCulture"/>'s <c>FirstDayOfWeek</c>. These theories set that
/// value and expect the same rows the explicit-<see cref="DayOfWeek"/> overloads are checked
/// against in <see cref="WeekCases"/>.
/// </summary>
/// <remarks>
/// Lives in <see cref="CultureCollection"/> because it swaps the ambient culture: xunit runs
/// classes in parallel, and a test that reads the culture while this one has changed it would
/// observe the change. The culture is restored in <see cref="Dispose"/> on every path.
/// </remarks>
[Collection(CultureCollection.Name)]
public sealed class CurrentCultureWeekOverloadTests : IDisposable
{
    private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;



    [Theory]
    [MemberData(nameof(WeekCases.FirstOfWeek), MemberType = typeof(WeekCases))]
    public void FirstOfWeek_when_culture_defines_the_first_day_returns_the_first_day_of_the_containing_week
    (
        DateTime testValue,
        DayOfWeek firstDayOfWeek,
        DateTime expectedResult
    )
    {
        CultureInfo.CurrentCulture = CultureWithFirstDay(firstDayOfWeek);

        var actualResult = testValue.FirstOfWeek();

        Assert.Equal(expectedResult, actualResult);
    }



    [Theory]
    [MemberData(nameof(WeekCases.EndOfWeek), MemberType = typeof(WeekCases))]
    public void EndOfWeek_when_culture_defines_the_first_day_returns_the_last_tick_of_the_containing_week
    (
        DateTime testValue,
        DayOfWeek firstDayOfWeek,
        DateTime expectedResult
    )
    {
        CultureInfo.CurrentCulture = CultureWithFirstDay(firstDayOfWeek);

        var actualResult = testValue.EndOfWeek();

        Assert.Equal(expectedResult, actualResult);
    }



    /// <summary>
    /// Uses the real culture data rather than a clone with a set first day. A trimmed or
    /// native-AOT binary that lost its globalization data would answer as though every culture
    /// were invariant (Sunday), so de-DE starting on Monday proves the data is there. Tests.Aot
    /// runs this as a native binary. Only cultures whose first day NLS and ICU agree on are used,
    /// because Stage 2 runs .NET Framework on NLS.
    /// </summary>
    [Theory]
    [InlineData("de-DE", 21, 27)]
    [InlineData("en-US", 20, 26)]
    public void The_parameterless_week_overloads_read_the_first_day_from_real_culture_data
    (
        string cultureName,
        int expectedFirstDay,
        int expectedLastDay
    )
    {
        // A Wednesday.
        var testValue = new DateTime(2026, 9, 23, 12, 0, 0, DateTimeKind.Utc);
        // GetCultureInfo ignores Windows user overrides (Control Panel "First day of week"),
        // so the expected days hold on every machine, not only on default settings.
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

        Assert.Equal
        (
            new DateTime(2026, 9, expectedFirstDay, 0, 0, 0, DateTimeKind.Utc),
            testValue.FirstOfWeek()
        );
        Assert.Equal
        (
            new DateTime(2026, 9, expectedLastDay, 0, 0, 0, DateTimeKind.Utc).AddDays(1).AddTicks(-1),
            testValue.EndOfWeek()
        );
    }



    public void Dispose()
    {
        CultureInfo.CurrentCulture = _originalCulture;
    }



    private static CultureInfo CultureWithFirstDay(DayOfWeek firstDayOfWeek)
    {
        return new CultureInfo("en-US")
        {
            DateTimeFormat = { FirstDayOfWeek = firstDayOfWeek }
        };
    }
}
