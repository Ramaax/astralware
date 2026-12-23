using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Planets;
using Xunit;

namespace Astralware.Core.Tests;

public class DayNightCycleTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 0, 0, 0, TimeSpan.Zero);
    private static readonly Vector3d Place = new(500, 0, 0);

    [Theory]
    [InlineData(10)]
    [InlineData(45)]
    public void La_duracion_es_configurable_y_el_ciclo_se_repite(int minutes)
    {
        var cycle = new DayNightCycle(Start, TimeSpan.FromMinutes(minutes));

        Assert.Equal(0, cycle.PhaseAt(Start));
        Assert.Equal(0.5, cycle.PhaseAt(Start.AddMinutes(minutes / 2.0)), 9);
        Assert.Equal(0.25, cycle.PhaseAt(Start.AddMinutes(minutes * 100.25)), 9);
    }

    [Fact]
    public void Medio_ciclo_es_de_dia_y_medio_de_noche()
    {
        var cycle = new DayNightCycle(Start, TimeSpan.FromMinutes(20));
        var day = 0;
        for (var i = 0; i < 1000; i++)
        {
            day += cycle.IsDayAt(Place, Start.AddSeconds(i * 1.2)) ? 1 : 0;
        }

        Assert.InRange(day, 498, 502);
    }

    [Fact]
    public void Cuando_un_lado_tiene_el_mediodia_el_opuesto_tiene_la_medianoche()
    {
        var cycle = new DayNightCycle(Start, TimeSpan.FromMinutes(20));

        Assert.Equal(1, cycle.SunHeightAt(Place, Start), 9);
        Assert.Equal(-1, cycle.SunHeightAt(-Place, Start), 9);
    }

    [Fact]
    public void Funciona_antes_del_inicio_y_rechaza_duraciones_no_positivas()
    {
        var cycle = new DayNightCycle(Start, TimeSpan.FromMinutes(20));

        Assert.Equal(0.75, cycle.PhaseAt(Start.AddMinutes(-5)), 9);
        Assert.Throws<ArgumentOutOfRangeException>(() => new DayNightCycle(Start, TimeSpan.Zero));
    }
}
