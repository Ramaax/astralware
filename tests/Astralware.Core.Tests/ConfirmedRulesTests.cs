using Astralware.Core.Data;
using Xunit;

namespace Astralware.Core.Tests;

/// <summary>
/// Bloquea los valores que el GDD da como confirmados. Si uno de estos tests falla,
/// alguien cambió una regla confirmada en data/: eso requiere aprobación del diseñador
/// y una entrada en docs/DECISIONS.md antes de actualizar el test.
/// </summary>
public class ConfirmedRulesTests
{
    private readonly BalanceData _data = TestData.Load();

    [Fact]
    public void Universo_GDD_3()
    {
        var u = _data.Universe;
        Assert.Equal(336, u.StarLifetimeHours);
        Assert.Equal(new[] { 24, 1 }, u.DeathWarningHours);
        Assert.Equal(50, u.MaxSystemsPerGalaxy);
        Assert.Equal(15, u.PlanetsPerSystem);
        Assert.Equal(10, u.BaseSlotsPerSystem);
    }

    [Theory]
    [InlineData(1, 1000, null, true)]
    [InlineData(2, 100, 168, true)]
    [InlineData(3, 50, 72, false)]
    [InlineData(4, 10, 12, false)]
    public void Tiers_de_recurso_GDD_4(int tier, int stack, int? appearsAt, bool manual)
    {
        var t = _data.Resources.Tiers[tier - 1];
        Assert.Equal(stack, t.StackSize);
        Assert.Equal(appearsAt, t.AppearsAtRemainingHours);
        Assert.Equal(manual, t.ManualExtraction);
    }

    [Fact]
    public void Trajes_GDD_7()
    {
        var s = _data.Suits;
        Assert.Equal(10, s.PlateHp);
        Assert.Equal(100, s.Tiers[0].Hp);
        Assert.Equal(150, s.Tiers[9].Hp);
        Assert.All(s.Tiers, t => Assert.Equal(t.Tier, t.Plates));
    }

    [Fact]
    public void El_estado_herido_dura_60_segundos_GDD_6()
    {
        Assert.Equal(60, _data.Character.DownedSeconds);
    }

    [Fact]
    public void Una_nave_lleva_hasta_cuatro_ocupantes()
    {
        Assert.Equal(4, _data.Ships.MaxOccupants);
    }

    [Theory]
    [InlineData(1, 1, 4, 1, 1, 1)]
    [InlineData(2, 2, 6, 2, 2, 2)]
    [InlineData(3, 3, 8, 2, 3, 2)]
    [InlineData(4, 4, 12, 3, 4, 3)]
    [InlineData(5, 5, 16, 4, 5, 3)]
    [InlineData(6, 6, 20, 5, 6, 3)]
    [InlineData(7, 7, 24, 6, 7, 4)]
    [InlineData(8, 8, 32, 8, 8, 4)]
    [InlineData(9, 9, 40, 10, 9, 4)]
    [InlineData(10, 10, 50, 12, 10, 4)]
    public void Bases_GDD_9(int tier, int doors, int boxes, int parking, int turrets, int processor)
    {
        var t = _data.Bases.Tiers[tier - 1];
        Assert.Equal((doors, boxes, parking, turrets, processor), (t.Doors, t.Boxes, t.ParkingSlots, t.Turrets, t.MaxProcessorTier));
        Assert.Equal(4, _data.Bases.Tanks);
    }

    [Fact]
    public void Objetos_tirados_desaparecen_a_los_20_minutos_GDD_8()
    {
        Assert.Equal(20, _data.Storage.DroppedItemLifetimeMinutes);
    }

    [Theory]
    [InlineData(1, 96000)]
    [InlineData(2, 9600)]
    [InlineData(3, 4800)]
    [InlineData(4, 960)]
    public void Capacidad_de_caja_llena_con_los_stacks_del_GDD_8(int tier, int expected)
    {
        // Caja de 8x12 decidida por rama (DECISIONS #022); reemplaza a la de 6x5 del GDD.
        var cells = _data.Storage.BaseBoxColumns * _data.Storage.BaseBoxRows;
        Assert.Equal(expected, cells * _data.Resources.Tiers[tier - 1].StackSize);
    }
}
