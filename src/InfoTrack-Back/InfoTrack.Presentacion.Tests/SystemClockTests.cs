using System;
using InfoTrack.Utilities;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

public class SystemClockTests
{
    [Fact]
    public void UtcNow_IsUtcKind()
    {
        Assert.Equal(DateTimeKind.Utc, SystemClock.UtcNow.Kind);
    }

    [Fact]
    public void UtcTodayDate_IsStartOfUtcDay()
    {
        var d = SystemClock.UtcTodayDate;
        Assert.Equal(DateTimeKind.Utc, SystemClock.UtcNow.Kind); // sanity
        Assert.Equal(0, d.Hour);
        Assert.Equal(0, d.Minute);
        Assert.Equal(0, d.Second);
    }
}

