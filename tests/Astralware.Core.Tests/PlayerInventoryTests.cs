#nullable enable

using Astralware.Core.Data;
using Astralware.Core.Inventory;
using Xunit;

namespace Astralware.Core.Tests;

public class PlayerInventoryTests
{
    private readonly BalanceData _data = TestData.Load();

    [Theory]
    [InlineData("iron", 1, 1, 1000)]
    [InlineData("ammo", 1, 1, 250)]
    [InlineData("plate", 1, 1, 10)]
    [InlineData("medkit", 1, 1, 10)]
    [InlineData("pistol", 2, 1, 1)]
    [InlineData("smg", 3, 2, 1)]
    [InlineData("rifle", 4, 2, 1)]
    [InlineData("miner", 3, 3, 1)]
    public void Tamanos_y_pilas_del_GDD_8(string id, int columns, int rows, int stack)
    {
        var item = new ItemCatalog(_data).Get(id);
        Assert.Equal((columns, rows, stack), (item.Columns, item.Rows, item.MaxStack));
    }

    [Fact]
    public void Un_item_con_pila_y_tier_se_rechaza()
    {
        _data.Items.Items[0].MaxStack = 5;
        Assert.Throws<BalanceDataException>(() => new ItemCatalog(_data));
    }

    [Fact]
    public void Cada_item_tiene_un_solo_acceso_rapido()
    {
        var bar = new PlayerInventory(_data.Storage).Quickbar;
        Assert.Equal(8, bar.Slots.Count);
        bar.Assign(0, "pistol");
        bar.Assign(3, "pistol");
        Assert.Null(bar.Slots[0]);
        Assert.Equal("pistol", bar.Slots[3]);
        bar.Clear(3);
        Assert.All(bar.Slots, Assert.Null);
        Assert.Throws<ArgumentOutOfRangeException>(() => bar.Assign(8, "pistol"));
    }

    [Fact]
    public void Lo_tirado_se_levanta_en_partes_y_vence_a_los_20_minutos()
    {
        var now = DateTimeOffset.UnixEpoch;
        var iron = new ItemCatalog(_data).Get("iron");
        var bag = new GridInventory(8, 3);
        bag.Add(iron, 900);
        var dropped = DroppedStack.From(bag, bag.Stacks[0].Id, _data.Storage, now)!;
        Assert.Empty(bag.Stacks);
        Assert.Null(DroppedStack.From(bag, 1, _data.Storage, now));

        var full = new GridInventory(1, 1);
        full.Add(iron, 400);
        Assert.Equal(600, dropped.PickUp(full, now.AddMinutes(19.9)));
        Assert.Equal(300, dropped.Units);
        Assert.False(dropped.IsGone(now.AddMinutes(19.9)));
        Assert.True(dropped.IsGone(now.AddMinutes(20)));
        Assert.Equal(0, dropped.PickUp(bag, now.AddMinutes(20)));
    }
}
