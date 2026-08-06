using Xunit;
using FlowBridge;

namespace FlowBridge.Tests;

public class AppInfoTests
{
    [Fact]
    public void Name_IsNotEmpty()
    {
        Assert.False(string.IsNullOrWhiteSpace(AppInfo.Name));
    }

    [Fact]
    public void Tooltip_IsNotEmptyAndWithinTrayLimit()
    {
        Assert.False(string.IsNullOrWhiteSpace(AppInfo.Tooltip));
        Assert.True(AppInfo.Tooltip.Length <= 127, "Windows truncates tray tooltips longer than 127 chars");
    }

    [Fact]
    public void Version_ParsesAsAssemblyVersion()
    {
        Assert.True(Version.TryParse(AppInfo.Version, out var version), $"'{AppInfo.Version}' is not parseable");
        Assert.True(version.Build >= 0, "expected a three-part version like 0.1.0");
    }
}
