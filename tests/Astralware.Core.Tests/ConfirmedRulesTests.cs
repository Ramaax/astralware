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

    [Fact]
    public void Objetos_tirados_desaparecen_a_los_20_minutos_GDD_8()
    {
        Assert.Equal(20, _data.Storage.DroppedItemLifetimeMinutes);
    }

    [Theory]
    [InlineData(1, 30000)]
    [InlineData(2, 3000)]
    [InlineData(3, 1500)]
    [InlineData(4, 300)]
    public void Capacidad_de_caja_llena_coincide_con_el_GDD_8(int tier, int expected)
    {
        // Cifras derivadas que el GDD da para la caja [B] de 6x5.
        var cells = _data.Storage.BaseBoxColumns * _data.Storage.BaseBoxRows;
        Assert.Equal(expected, cells * _data.Resources.Tiers[tier - 1].StackSize);
    }
}
