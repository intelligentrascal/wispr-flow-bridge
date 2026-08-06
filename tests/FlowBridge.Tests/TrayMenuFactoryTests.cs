using System.Windows.Forms;
using FlowBridge.UI;
using Xunit;

namespace FlowBridge.Tests;

public class TrayMenuFactoryTests
{
    [Fact]
    public void Create_OffersSingleExitItem()
    {
        using var menu = TrayMenuFactory.Create(() => { });

        var item = Assert.Single(menu.Items.Cast<ToolStripItem>());
        Assert.Equal(TrayMenuFactory.ExitItemText, item.Text);
    }

    [Fact]
    public void Create_ExitItemInvokesCallback()
    {
        var invoked = false;
        using var menu = TrayMenuFactory.Create(() => invoked = true);

        var item = Assert.Single(menu.Items.Cast<ToolStripItem>());
        item.PerformClick();

        Assert.True(invoked);
    }

    [Fact]
    public void Create_RejectsNullCallback()
    {
        Assert.Throws<ArgumentNullException>(() => TrayMenuFactory.Create(null!));
    }
}
