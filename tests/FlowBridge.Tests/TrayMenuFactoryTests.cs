using System.Windows.Forms;
using FlowBridge.UI;
using Xunit;

namespace FlowBridge.Tests;

public class TrayMenuFactoryTests
{
    [Fact]
    public void Create_OffersStartWithWindowsAndExitItems()
    {
        using var menu = TrayMenuFactory.Create(() => { }, _ => { }, autoStartEnabled: false);

        var items = menu.Items.Cast<ToolStripItem>().ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal(TrayMenuFactory.StartWithWindowsItemText, items[0].Text);
        Assert.Equal(TrayMenuFactory.ExitItemText, items[1].Text);
    }

    [Fact]
    public void Create_StartWithWindowsItem_ReflectsInitialState()
    {
        using var menu = TrayMenuFactory.Create(() => { }, _ => { }, autoStartEnabled: true);

        var item = menu.Items[0] as ToolStripMenuItem;
        Assert.True(item!.Checked);
    }

    [Fact]
    public void Create_StartWithWindowsClick_InvokesToggleWithNewStateAndFlipsCheck()
    {
        var toggled = false;
        bool? requested = null;
        using var menu = TrayMenuFactory.Create(() => { }, enabled => { toggled = true; requested = enabled; }, autoStartEnabled: false);

        var item = menu.Items[0] as ToolStripMenuItem;
        item!.PerformClick();

        Assert.True(toggled);
        Assert.True(requested); // requested to enable (was unchecked)
        Assert.True(item.Checked);
    }

    [Fact]
    public void Create_ExitItemInvokesCallback()
    {
        var invoked = false;
        using var menu = TrayMenuFactory.Create(() => invoked = true, _ => { }, autoStartEnabled: false);

        (menu.Items[1] as ToolStripMenuItem)!.PerformClick();

        Assert.True(invoked);
    }

    [Fact]
    public void Create_RejectsNullCallbacks()
    {
        Assert.Throws<ArgumentNullException>(() => TrayMenuFactory.Create(null!, _ => { }, autoStartEnabled: false));
        Assert.Throws<ArgumentNullException>(() => TrayMenuFactory.Create(() => { }, null!, autoStartEnabled: false));
    }
}
